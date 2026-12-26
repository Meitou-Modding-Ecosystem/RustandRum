using System.Numerics;
using Meitou.Modding;
using System.Text;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;
using RustAndRum.Ledger;

namespace RustAndRum.Bar;

/// <summary>
/// What the player asks of the bar, on its way to the simulation. The last four orders are the F10 menu's, for testing.
/// </summary>
sealed record BarCommand(BarOrder Order, string Upgrade = "") : SimCommand;

enum BarOrder
{
    /// <summary>
    /// The wreck, by the note on its door: only once Halen is dead or gone.
    /// </summary>
    Wreck,
    Dive,
    Buy,
    House,
    Rush,
    Hire,
    EmptyTill,
    Cats,
    OpenDive,
    Renown,
    Finish,
}

/// <summary>
/// What the building's panel and the placement rule need of the bar: a copy, so that the interface never reads the bar while a tick runs.
/// </summary>
sealed record BarSign(string Site, Vector3 At, bool NoteUp);

/// <summary>
/// The bar in the running game: keeps its books by the game's clock, takes the player's orders, saves with the game, and has
/// <see cref="BarSite"/> and <see cref="BarPeople"/> follow the books. Without a population to belong to (a test's bare world) there are only books.
/// </summary>
sealed class BarSystem(LedgerWindow ledger, Action<string> log, PopulationData? data = null, ConstructionSystem? construction = null,
    PopulationSystem? population = null, ProductionSystem? production = null, Action<SimCommand>? enqueue = null)
    : ITickSystem, IModSaveData, IWorldReady, IRemovalVeto
{
    /// <summary>
    /// 2 added the barkeeps after Halen.
    /// </summary>
    const int PlaceFormat = 2;

    readonly BarSite? _site = data is null || construction is null || population is null || enqueue is null ? null : new(data, construction, enqueue, log);
    readonly BarPeople? _people = data is null || construction is null || population is null || enqueue is null ? null : new(data, population, production, log);
    BarState _bar = new();
    volatile BarSign? _sign;

    public string Name => "rust-and-rum";

    internal BarState Books => _bar;

    internal BarSite? Site => _site;

    internal BarPeople? People => _people;

    /// <summary>
    /// The bar as the interface may read it; null while it doesn't stand.
    /// </summary>
    public BarSign? Sign => _sign;

    /// <summary>
    /// Whether Halen still has the bar to sell.
    /// </summary>
    public bool ForSale => _bar.Stage == BarStage.ForSale;

    /// <summary>
    /// The sale, agreed with Halen.
    /// </summary>
    public void Sell(World world) => Take(world, new BarCommand(BarOrder.Wreck) { Tick = world.Tick });

    public void Ready(World world, bool fromSave)
    {
        log(Guestbook.Announce(BarPeople.GuestTag) ? "The Wasteland Remembers knows the guests" : "no other mod to tell of the guests");
        Follow(world);
    }

    bool IRemovalVeto.Keep(World world, in RemovalAsk ask) => BarPeople.Keeps(world, ask);

    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        foreach (var command in commands)
            if (command is BarCommand order && (order.Order != BarOrder.Wreck || _people?.NoteUp != false)) Take(world, order);
    }

    void Take(World world, BarCommand command)
    {
        long cats = world.Player.Money;
        double now = world.GameHours;
        BarAnswer answer;
        switch (command.Order)
        {
            case BarOrder.Wreck:
                answer = _bar.Buy(ref cats);
                if (answer == BarAnswer.Done) world.Post("The bar is yours. Select it to start the repairs.");
                break;
            case BarOrder.Dive:
                answer = _bar.StartDive(ref cats, now);
                if (answer == BarAnswer.Done) world.Post("The crew has started on the bar. It takes them a day.");
                break;
            case BarOrder.Buy:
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
                answer = BarAnswer.Done;
                break;
            case BarOrder.OpenDive:
                answer = OpenDive(now);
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
        log($"{command.Order} {command.Upgrade}: {answer}, {spent} cats spent, {cats} left");
        Follow(world);
        Publish(world);
    }

    /// <summary>
    /// The F10 row: the whole way to an open Dive at once, without paying.
    /// </summary>
    BarAnswer OpenDive(double now)
    {
        long free = BarState.WreckPrice + BarState.DivePrice;
        if (_bar.Buy(ref free) is var bought && bought != BarAnswer.Done) return bought;

        _bar.StartDive(ref free, now - BarState.DiveHours);
        _bar.Advance(now);
        return BarAnswer.Done;
    }

    public void SlowWorld(World world)
    {
        if (world.Tick % 30 != 0) return;

        foreach (string work in _bar.Advance(world.GameHours)) Finished(world, work);
        Follow(world);
        Publish(world);
    }

    /// <summary>
    /// Has the building and its people follow the books.
    /// </summary>
    void Follow(World world)
    {
        if (_site?.Step(world, _bar) is { } site)
        {
            _people!.Step(world, _site, site, _bar);
            if (_sign is not { } sign || sign.Site != site.Id || sign.At != site.Position || sign.NoteUp != _people.NoteUp)
                _sign = new(site.Id, site.Position, _people.NoteUp);
        }
        else _sign = null;
    }

    void Finished(World world, string work)
    {
        world.Post(work switch
        {
            BarState.RaiseDive => "The bar is open.",
            BarState.RaiseHouse => "The House is open.",
            BarState.NewKeeper => "The new barkeep starts today.",
            _ => $"{Upgrades.Find(work)?.Name ?? work}: done.",
        });
        log($"finished {work}; renown {_bar.Renown}, till {_bar.Till}");
    }

    /// <summary>
    /// Hands the ledger a new copy of the books when something in them changed.
    /// </summary>
    void Publish(World world)
    {
        var view = LedgerView.Of(_bar, world.Player.Money, world.GameHours);
        view = view with { HoursLeft = Math.Ceiling(view.HoursLeft) };
        if (ledger.View?.Same(view) == true) return;

        ledger.View = view;
    }

    public void Write(Stream stream)
    {
        _bar.Write(stream);
        if (_site is null) return;

        using var w = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        w.Write(PlaceFormat);
        _site.Write(w);
        _people!.Write(w);
    }

    public void Read(Stream stream)
    {
        _bar = BarState.Read(stream);
        ledger.View = null;
        _sign = null;
        // A test version's save ends with the books: the bar is then found a spot as in a new game.
        using var r = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        if (_site is null || r.PeekChar() < 0) return;

        int format = r.ReadInt32();
        if (format is < 1 or > PlaceFormat) throw new InvalidDataException($"The bar was saved by another version of the mod (place format {format}).");
        _site.Read(r);
        _people!.Read(r, format);
    }
}
