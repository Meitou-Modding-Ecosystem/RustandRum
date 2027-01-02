using System.Numerics;
using Meitou.Modding;
using System.Text;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;
using ThreeLeggedBonedog.Ledger;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// What the player asks of a bar, by its <see cref="BarPlace.Key"/>, on its way to the simulation. The last five orders are the F10 menu's, for testing.
/// </summary>
sealed record BarCommand(BarOrder Order, string Upgrade = "", string Bar = "hub") : SimCommand;

enum BarOrder
{
    /// <summary>
    /// The wreck, by the note on its door: only once the owner is dead or gone.
    /// </summary>
    Wreck,
    Dive,
    Buy,
    House,
    Rush,
    Hire,
    HireBouncer,
    EmptyTill,
    Cats,
    OpenDive,
    Renown,
    Finish,
    BouncerNow,

    /// <summary>
    /// The next gang's visitor comes now: for the F10 menu.
    /// </summary>
    Favour,
}

/// <summary>
/// What the building's panel and the placement rule need of the bar: a copy, so that the interface never reads the bar while a tick runs.
/// </summary>
/// <param name="Counter">The counter's id, or "" while there is none.</param>
/// <param name="Ledger">The ledger's id on it, likewise.</param>
/// <param name="Bunk">The bunkhouse's, likewise.</param>
/// <param name="Tower">The watch post's, likewise.</param>
sealed record BarSign(string Site, Vector3 At, bool NoteUp, string Counter = "", string Ledger = "", string Bunk = "", string Tower = "")
{
    /// <summary>
    /// Whether <paramref name="site"/> is what the ledger is read at: the bar itself, its counter or the book.
    /// </summary>
    public bool Has(string? site) => site is { Length: > 0 } && (site == Site || site == Counter || site == Ledger);
}

/// <summary>
/// One bar in the running game: keeps its books by the game's clock, takes the player's orders, saves with the game, and has
/// <see cref="BarSite"/> and <see cref="BarPeople"/> follow the books. Without a population to belong to (a test's bare world) there are only books.
/// </summary>
sealed class BarSystem(LedgerWindow ledger, Action<string> log, PopulationData? data = null, ConstructionSystem? construction = null,
    PopulationSystem? population = null, ProductionSystem? production = null, Action<SimCommand>? enqueue = null, BarPlace? place = null, ModMaps? maps = null)
    : ITickSystem, IModSaveData, IWorldReady, IRemovalVeto, ICombatEngageFilter
{
    readonly BarPlace _place = place ?? BarPlace.Hub;
    readonly LedgerBook _book = ledger.BookOf((place ?? BarPlace.Hub).Key);

    /// <summary>
    /// Whether PZA's Minigames runs the arm wrestling, so that the ledger sells the table for it.
    /// </summary>
    public bool Wrestles { get; init; }

    /// <summary>
    /// How many times its usual takings the bar makes: the player's setting, which may change at any time.
    /// </summary>
    public Func<int> Times { get; init; } = () => 1;

    /// <summary>
    /// 2 added the barkeeps after Halen, 3 the mercenaries and the dealer, 4 the restock last seen, 5 the arm wrestler, 6 the bouncer, 7 the favours, 10 the favours of all five gangs (8 and 9 were never out), 12 the lookout.
    /// </summary>
    const int PlaceFormat = 13;

    readonly BarSite? _site = data is null || construction is null || population is null || enqueue is null ? null : new(place ?? BarPlace.Hub, data, construction, enqueue, log) { Maps = maps };
    readonly BarPeople? _people = data is null || construction is null || population is null || enqueue is null ? null : new(place ?? BarPlace.Hub, data, population, production, log);
    BarState _bar = new() { Prices = (place ?? BarPlace.Hub).Prices, Favours = (place ?? BarPlace.Hub).Asks ? 0 : null };
    volatile BarSign? _sign;
    readonly LedgerReader _reader = new((place ?? BarPlace.Hub).Shape, () => ledger.Open((place ?? BarPlace.Hub).Key), log);

    public string Name => _place == BarPlace.Hub ? "three-legged-bonedog" : "three-legged-bonedog-" + _place.Key;

    public BarPlace Place => _place;

    /// <summary>
    /// The bar's books as the ledger shows them; null before the first.
    /// </summary>
    public LedgerView? View => _book.View;

    internal BarState Books => _bar;

    internal BarSite? Site => _site;

    internal BarPeople? People => _people;

    /// <summary>
    /// The bar a speaker belongs to: the nearest, as they stand far apart. Null in a world without any.
    /// </summary>
    public static BarSystem? Of(World world, CharacterId speaker)
    {
        var bars = world.SystemsOf<BarSystem>();
        if (bars.Length < 2 || !world.Characters.TryResolveNext(speaker, out int slot)) return bars.FirstOrDefault();

        var at = world.Characters.Next[slot].Position;
        return bars.MinBy(b => b.Sign is { } sign ? Vector3.DistanceSquared(sign.At, at) : float.MaxValue);
    }

    /// <summary>
    /// The bar as the interface may read it; null while it doesn't stand.
    /// </summary>
    public BarSign? Sign => _sign;

    /// <summary>
    /// Whether the owner still has the bar to sell.
    /// </summary>
    public bool ForSale => _bar.Stage == BarStage.ForSale;

    /// <summary>
    /// Whether the bar is open, and its barkeep sells.
    /// </summary>
    public bool Pouring => _bar.Open;

    /// <summary>
    /// Whether the House stands, whether there is a bouncer, whether there was one and is none now, and whether the one there is isn't the first.
    /// </summary>
    public bool HouseUp => _bar.Stage == BarStage.House;
    public bool Guarded => _bar.Guarded;
    public bool Unguarded => !_bar.Guarded && _bar.Bouncers > 0;
    public bool Replaced => _bar.Guarded && _bar.Bouncers > 1;

    /// <summary>
    /// What the gang's visitor here wants, and what they are told.
    /// </summary>
    internal FavourBook? Favours => _people?.Favours;
    public int ErrandNow => _people?.ErrandNow ?? 0;
    public bool Known => _people?.Known == true;
    public bool Minded(World world) => _people?.Minded(world) == true;
    public void Tell(World world, int reply)
    {
        _people?.Answer(world, _bar, (Reply)reply);
        Publish(world);
    }

    /// <summary>
    /// The sale, agreed with the owner.
    /// </summary>
    public void Sell(World world) => Take(world, new BarCommand(BarOrder.Wreck, "", _place.Key) { Tick = world.Tick });

    public void Ready(World world, bool fromSave)
    {
        log(Guestbook.Announce(_place.GuestTag) ? "The Wasteland Remembers knows the guests" : "no other mod to tell of the guests");
        // They have something of their own to say, and no rumours to pass on.
        if (_place.Shape.Hides(false).Count > 0) Guestbook.Announce(_place.FavourTag, talks: false);
        if (world.Start is { Kind: WorldStartKind.Import, SaveFolder: { } folder }) Recover(world, folder);
        if (fromSave && _bar.Stage == BarStage.ForSale && _site?.TakeBack(world) is var (stage, upgrades))
        {
            _bar.TakeBack(stage, upgrades, world.GameHours);
            if (_place.Asks && _people is { } known && stage != BarStage.Wreck)
            {
                known.Favours.Give(stage == BarStage.House ? BarState.HouseFavours : BarState.PagesFavours);
                _bar.Favours = known.Favours.Done;
            }

            world.Post(stage == BarStage.Wreck ? $"{_place.Begins} is still yours." : $"{_place.Begins} is yours again, as you left it. Its ledger was lost, so the till, its renown and the bouncer start over.");
        }

        if (fromSave && _site?.FreeLeftovers(world) == true)
            world.Post($"An old bar still stands near {_place.TownName}. Nobody runs it, so you can dismantle it: first any chests and cabinets inside, then the building.");
        Follow(world);
    }

    /// <summary>
    /// An imported game has the bar's building but not its books: they are read from the save it came from, unless the building was left behind.
    /// </summary>
    void Recover(World world, string folder)
    {
        using var fresh = new MemoryStream();
        Write(fresh);
        string why = "its building was not imported";
        try
        {
            if (ImportedSave.Entry(folder, ThreeLeggedBonedogEntry.Id, _place.System) is not { } saved) return;

            Read(new MemoryStream(saved, writable: false));
            if (_site?.Find(world) is not null) { log($"{_place.Called} came over with the imported game, {_bar.Stage}"); return; }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or FormatException)
        {
            why = e.Message;
        }

        fresh.Position = 0;
        Read(fresh);
        log($"{_place.Called} starts anew in the imported game: {why}");
    }

    bool IRemovalVeto.Keep(World world, in RemovalAsk ask) => _people?.Keeps(world, ask) == true;

    bool ICombatEngageFilter.Allows(World world, in EngageAsk ask) => _people?.Allows(world, ask) != false;

    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        foreach (var command in commands)
            if (command is BarCommand order && order.Bar == _place.Key && (order.Order != BarOrder.Wreck || _people?.NoteUp != false)) Take(world, order);
            else if (command is ReadLedger read && read.Bar == _place.Key && _bar.Stage is BarStage.Dive or BarStage.House && _site?.Find(world) is { } there) _reader.Send(world, there, _bar, read.Who);

        if (_reader.Walking) _reader.Step(world, _site?.Find(world), _bar, commands);
    }

    void Take(World world, BarCommand command)
    {
        long cats = world.Player.Money;
        double now = world.GameHours;
        _bar.Times = Times();
        BarAnswer answer;
        switch (command.Order)
        {
            case BarOrder.Wreck:
                answer = _bar.Buy(ref cats);
                if (answer == BarAnswer.Done) world.Post($"{_place.Begins} is yours. Select it to start the repairs.");
                break;
            case BarOrder.Dive:
                answer = _bar.StartDive(ref cats, now);
                if (answer == BarAnswer.Done) world.Post($"The repairs are under way. {_place.Begins} opens this time tomorrow.");
                break;
            case BarOrder.Buy:
                if (command.Upgrade == Upgrades.Bunk && _site?.Find(world) is { } beside && _site.InTheWayOfBunk(world, beside))
                {
                    answer = BarAnswer.InTheWay;
                    world.Post("Something you built stands where the bunkhouse goes. Take it down first.");
                    break;
                }

                answer = _bar.Start(command.Upgrade, ref cats, now);
                break;
            case BarOrder.House:
                answer = _bar.StartHouse(ref cats, now);
                break;
            case BarOrder.Rush:
                string work = _bar.Work;
                answer = _bar.Rush(ref cats, now);
                if (answer == BarAnswer.Done) Finished(world, work);
                break;
            case BarOrder.Hire:
                answer = _bar.Hire(ref cats, now);
                if (answer == BarAnswer.Done) world.Post("Word is out. A new barkeep starts tomorrow.");
                break;
            case BarOrder.HireBouncer:
                answer = _bar.HireBouncer(ref cats, now);
                if (answer == BarAnswer.Done) world.Post("Word is out. Somebody large starts tomorrow.");
                break;
            case BarOrder.EmptyTill:
                int taken = _bar.EmptyTill();
                if (taken > 0) world.Post($"{taken:N0} cats from the till.");
                cats += taken;
                answer = BarAnswer.Done;
                break;
            case BarOrder.Cats:
                cats += 100_000;
                answer = BarAnswer.Done;
                break;
            case BarOrder.Renown:
                _bar.Give(BarState.HouseRenown);
                if (_place.Asks && _people is { } known)
                {
                    known.Favours.Give(BarState.HouseFavours);
                    _bar.Favours = known.Favours.Done;
                }

                answer = BarAnswer.Done;
                break;
            case BarOrder.OpenDive:
                answer = OpenDive(now);
                break;
            case BarOrder.BouncerNow:
                long free = BarState.BouncerPrice;
                answer = _bar.HireBouncer(ref free, now - BarState.HireHours);
                break;
            case BarOrder.Favour:
                _people?.Favours.Hurry(now);
                answer = BarAnswer.Done;
                break;
            case BarOrder.Finish:
                string running = _bar.Work;
                answer = _bar.FinishNow(now);
                if (answer == BarAnswer.Done) Finished(world, running);
                break;
            default:
                return;
        }

        if (answer == BarAnswer.TooDear) world.Post("You can't afford that.");

        long spent = world.Player.Money - cats;
        world.Player.Money = cats;
        log($"{(_place == BarPlace.Hub ? "" : _place.Key + ": ")}{command.Order} {command.Upgrade}: {answer}, {spent} cats spent, {cats} left");
        Follow(world, people: false);
        Publish(world);
    }

    /// <summary>
    /// The F10 row: the whole way to an open Dive at once, without paying.
    /// </summary>
    BarAnswer OpenDive(double now)
    {
        long free = _bar.Prices.Wreck + _bar.Prices.Dive;
        if (_bar.Buy(ref free) is var bought && bought != BarAnswer.Done) return bought;

        _bar.StartDive(ref free, now - BarState.DiveHours);
        _bar.Advance(now);
        return BarAnswer.Done;
    }

    public void SlowWorld(World world)
    {
        if (_people is not null && _sign is not null && _site!.Find(world) is { } here) _people.Guard(world, here, enqueue!);
        if (world.Tick % 30 != 0) return;

        _bar.Times = Times();
        foreach (string work in _bar.Advance(world.GameHours)) Finished(world, work);
        Follow(world);
        Publish(world);
    }

    /// <summary>
    /// Has the building and its people follow the books. The people wait for the slow tick when it is an order's: guests may be due to leave the
    /// world, and the game has nobody removed while it takes orders.
    /// </summary>
    void Follow(World world, bool people = true)
    {
        if (_site is not null) _site.Extra = _people!.Parcel(_bar.Stage == BarStage.House, _bar.Done);
        if (_site?.Step(world, _bar) is { } site)
        {
            if (people) _people!.Step(world, _site, site, _bar);
            var sign = new BarSign(site.Id, site.Position, _people!.NoteUp, _site.Pieces.GetValueOrDefault("counter", ""), _site.Pieces.GetValueOrDefault("ledger", ""), _site.Pieces.GetValueOrDefault(Bunkhouse.Key, ""),
                _place.Shape.Watch is { } post ? _site.Pieces.GetValueOrDefault(post.Tower.Key, "") : "");
            if (sign != _sign) _sign = sign;
        }
        else _sign = null;
    }

    void Finished(World world, string work)
    {
        world.Post(work switch
        {
            BarState.RaiseDive => $"{_place.Begins} is open.",
            BarState.RaiseHouse => $"The {_place.Larger} is open.",
            BarState.NewKeeper => "The new barkeep starts today.",
            Upgrades.Lookout => $"{_place.Lookout?.Name} starts today.",
            BarState.NewBouncer => $"{_place.Bouncer.Name} starts today.",
            _ => $"{_place.Say(Upgrades.Find(work)?.Name ?? work)}: done.",
        });
        if (work == BarState.RaiseHouse) _people?.Restock(world);
        log($"finished {work}; renown {_bar.Renown}, till {_bar.Till}");
    }

    /// <summary>
    /// Hands the ledger a new copy of the books when something in them changed.
    /// </summary>
    void Publish(World world)
    {
        var view = LedgerView.Of(_bar, world.Player.Money, world.GameHours, Wrestles);
        view = view with { HoursLeft = Math.Ceiling(view.HoursLeft), BouncerName = _place.Bouncer.Name };
        if (_people is { } people && _place.Asks)
            view = view with { Gangs = Ledger.GangPages.Of(people.Favours), Under = Ledger.GangPages.Under(people.Favours), Free = world.GameHours < _bar.DryUntil && people.Favours.Now != Errand.Lean };
        if (_book.View?.Same(view) == true) return;

        _book.View = view;
    }

    public void Write(Stream stream)
    {
        _bar.Write(stream);
        if (_site is null) return;

        using var w = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        w.Write(PlaceFormat);
        _site.Write(w);
        _people!.Write(w);
        // Last, where a version before 0.5.1 stops reading.
        _site.WriteWay(w);
    }

    public void Read(Stream stream)
    {
        _bar = BarState.Read(stream);
        (_bar.Prices, _bar.Favours) = (_place.Prices, _place.Asks ? 0 : null);
        _book.View = null;
        _sign = null;
        _reader.Forget();
        // A test version's save ends with the books: the bar is then found a spot as in a new game.
        using var r = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        if (_site is null || r.PeekChar() < 0) return;

        int format = r.ReadInt32();
        if (format is < 1 or > PlaceFormat) throw new InvalidDataException($"The bar was saved by another version of the mod (place format {format}).");
        _site.Read(r);
        _people!.Read(r, format);
        if (r.PeekChar() >= 0) _site.ReadWay(r);
        (_bar.DryFrom, _bar.DryUntil) = (_people.Favours.DryFrom, _people.Favours.DryUntil);
        if (_place.Asks) _bar.Favours = _people.Favours.Done;
    }
}
