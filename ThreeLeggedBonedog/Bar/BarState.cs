using System.Text;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// How far the building has come. The numbers are saved: add new stages at the end.
/// </summary>
public enum BarStage
{
    /// <summary>
    /// Its owner still has it.
    /// </summary>
    ForSale,

    /// <summary>
    /// The player's, and a wreck.
    /// </summary>
    Wreck,

    /// <summary>
    /// The metal shack, open.
    /// </summary>
    Dive,

    /// <summary>
    /// The two floors, open.
    /// </summary>
    House,
}

/// <summary>
/// The answer to something asked of the ledger.
/// </summary>
public enum BarAnswer
{
    Done,

    /// <summary>
    /// Not for sale at this stage, or not known.
    /// </summary>
    NotNow,

    AlreadyDone,

    /// <summary>
    /// The crew is on something else.
    /// </summary>
    Busy,

    /// <summary>
    /// Another upgrade has to be done first.
    /// </summary>
    NeedsAnother,

    NeedsRenown,

    /// <summary>
    /// The gangs have to be done a favour first, at a bar where they ask for any.
    /// </summary>
    NeedsFavours,

    TooDear,

    /// <summary>
    /// Something of the player's stands where it would go.
    /// </summary>
    InTheWay,
}

/// <summary>
/// What a bar costs to buy, to open and to make larger.
/// </summary>
public sealed record BarPrices(int Wreck, int Dive, int House);

/// <summary>
/// The bar's books: its stage, upgrades, renown, till and the work going on. No engine types, so that every rule can be tested by itself.
/// </summary>
public sealed class BarState
{
    // The Hub's.
    public const int WreckPrice = 2_500, DivePrice = 10_000, HousePrice = 75_000;
    public const double DiveHours = 24, HouseHours = 48;

    /// <summary>
    /// What a new barkeep asks to start, and how long it takes one to come.
    /// </summary>
    public const int HirePrice = 1_500;
    public const double HireHours = 24;

    /// <summary>
    /// What the bouncer asks to start; he comes in as long as a barkeep does.
    /// </summary>
    public const int BouncerPrice = 3_000;

    /// <summary>
    /// The renown the pages of choices open at, and the House: what everything open before them adds, so there is always something to buy.
    /// </summary>
    public const int PagesRenown = 5, HouseRenown = 13;

    /// <summary>
    /// The favours for the gangs they take as well, where gangs ask for any: upgrades alone don't make a name in the swamp.
    /// </summary>
    public const int PagesFavours = 1, HouseFavours = 3;

    /// <summary>
    /// The till stops filling at so many days of takings, and upgrades never add more than so many percent.
    /// </summary>
    public const int TillDays = 7, MostTillPercent = 25;

    /// <summary>
    /// The job of making the building itself, as <see cref="Work"/> names it.
    /// </summary>
    public const string RaiseDive = "stage:dive", RaiseHouse = "stage:house";

    /// <summary>
    /// What <see cref="Advance"/> calls a new barkeep's first day.
    /// </summary>
    public const string NewKeeper = "keeper";

    /// <summary>
    /// What <see cref="Advance"/> calls a bouncer's first day.
    /// </summary>
    public const string NewBouncer = "bouncer";

    /// <summary>
    /// 2 added the barkeep, 3 what the day's guests have paid, 4 the bouncer, 5 the lookout.
    /// </summary>
    const int Format = 5;

    readonly HashSet<string> _done = new(StringComparer.Ordinal);

    /// <summary>
    /// This bar's prices. Not saved: they are its place's.
    /// </summary>
    public BarPrices Prices { get; set; } = new(WreckPrice, DivePrice, HousePrice);

    public BarStage Stage { get; private set; }

    /// <summary>
    /// The upgrade or building work the crew is on, or "".
    /// </summary>
    public string Work { get; private set; } = "";

    /// <summary>
    /// The game hours the work began and ends at.
    /// </summary>
    public double WorkFrom { get; private set; }

    public double WorkUntil { get; private set; }

    public int Renown { get; private set; }

    public int Till { get; private set; }

    /// <summary>
    /// What guests have put in the till since the day began: part of the day's takings, never on top of them.
    /// </summary>
    public int Today { get; private set; }

    /// <summary>
    /// The game hour the bar first opened at; negative before.
    /// </summary>
    public double OpenedAt { get; private set; } = -1;

    /// <summary>
    /// The game hour the running day of business ends at.
    /// </summary>
    public double NextDay { get; private set; }

    /// <summary>
    /// Whether the bar has a barkeep: Halen, or the one hired after. Without one the till takes half.
    /// </summary>
    public bool Pouring { get; private set; } = true;

    /// <summary>
    /// How many were hired after Halen and came; the last of them is the barkeep.
    /// </summary>
    public int Keepers { get; private set; }

    /// <summary>
    /// The game hour the one hired comes at; negative with nobody on the way.
    /// </summary>
    public double KeeperAt { get; private set; } = -1;

    /// <summary>
    /// Whether the bar has a bouncer.
    /// </summary>
    public bool Guarded { get; private set; }

    /// <summary>
    /// How many bouncers were hired and came; the last of them is the bouncer.
    /// </summary>
    public int Bouncers { get; private set; }

    /// <summary>
    /// The game hour the one hired comes at; negative with none on the way.
    /// </summary>
    public double BouncerAt { get; private set; } = -1;

    /// <summary>
    /// Whether the lookout is dead or gone and nobody has been hired for the crossbow since.
    /// </summary>
    public bool Unwatched { get; private set; }

    /// <summary>
    /// Whether the ledger lists <paramref name="upgrade"/> here: the watch post is for a bar where trouble comes by every day, the same as gangs do,
    /// and another lookout takes its line when the last is lost. The better crossbow for it comes with the larger building.
    /// </summary>
    public bool Sells(string upgrade) => upgrade switch
    {
        Upgrades.Watch => Favours is not null && !Unwatched,
        Upgrades.Lookout => Unwatched,
        Upgrades.WatchCrossbow => Favours is not null,
        _ => true,
    };

    /// <summary>
    /// The lookout is dead or gone for good.
    /// </summary>
    public void LoseLookout() => Unwatched = true;

    /// <summary>
    /// The ids of the upgrades done.
    /// </summary>
    public IReadOnlySet<string> Done => _done;

    public bool Working => Work.Length > 0;

    /// <summary>
    /// Whether guests can come in: the Dive or the House, and not while the House goes up.
    /// </summary>
    public bool Open => Stage is BarStage.Dive or BarStage.House && Work != RaiseHouse;

    /// <summary>
    /// Whether every page of choices is done up: the ledger is then a tidy book.
    /// </summary>
    public bool Tidy => Upgrades.Slots.All(slot => Chosen(slot).Length > 0);

    /// <summary>
    /// The id of the choice made for <paramref name="slot"/>, or "".
    /// </summary>
    public string Chosen(string slot) => Upgrades.For(slot).FirstOrDefault(u => _done.Contains(u.Id))?.Id ?? "";

    /// <summary>
    /// The most <see cref="Times"/> can be.
    /// </summary>
    public const int MostTimes = 5;

    /// <summary>
    /// How many times the usual takings the bar makes, 1 to <see cref="MostTimes"/>. The player's setting, not the save's.
    /// </summary>
    public int Times { get => _times; set => _times = Math.Clamp(value, 1, MostTimes); }

    int _times = 1;

    /// <summary>
    /// A day's takings in cats.
    /// </summary>
    public int Takings
    {
        get
        {
            int stage = Stage switch { BarStage.Dive => 100, BarStage.House => 400, _ => 0 };
            int more = Math.Min(MostTillPercent, _done.Sum(id => Upgrades.Find(id)?.TillPercent ?? 0));
            return (stage + stage * more / 100) * Times / (Pouring ? 1 : 2);
        }
    }

    /// <summary>
    /// The days since the bar opened, the first being 1; 0 before.
    /// </summary>
    public int Day(double now) => OpenedAt < 0 ? 0 : 1 + (int)Math.Max(0, (now - OpenedAt) / 24);

    /// <summary>
    /// How much of the work is done, 0 to 1.
    /// </summary>
    public double WorkShare(double now) =>
        Working && WorkUntil > WorkFrom ? Math.Clamp((now - WorkFrom) / (WorkUntil - WorkFrom), 0, 1) : 0;

    /// <summary>
    /// The upgrades as they will be once the one under way is finished.
    /// </summary>
    public IReadOnlySet<string> Coming
    {
        get
        {
            if (Upgrades.Find(Work) is not { } next) return Done;

            var then = _done.Where(id => !next.Swaps || Upgrades.Find(id)?.Slot != next.Slot).ToHashSet(StringComparer.Ordinal);
            then.Add(next.Id);
            return then;
        }
    }

    #region What the player asks

    /// <summary>
    /// Whether the wreck can be bought with <paramref name="cats"/>, and buys it.
    /// </summary>
    public BarAnswer Buy(ref long cats)
    {
        if (Stage != BarStage.ForSale) return BarAnswer.NotNow;
        if (!Pay(ref cats, Prices.Wreck)) return BarAnswer.TooDear;

        Stage = BarStage.Wreck;
        return BarAnswer.Done;
    }

    /// <summary>
    /// Starts turning the wreck into the Dive.
    /// </summary>
    public BarAnswer StartDive(ref long cats, double now)
    {
        if (Stage != BarStage.Wreck) return BarAnswer.NotNow;
        if (Working) return BarAnswer.Busy;
        if (!Pay(ref cats, Prices.Dive)) return BarAnswer.TooDear;

        Begin(RaiseDive, now, DiveHours);
        return BarAnswer.Done;
    }

    /// <summary>
    /// Starts turning the Dive into the House.
    /// </summary>
    public BarAnswer StartHouse(ref long cats, double now)
    {
        if (CanStartHouse(cats) is var answer && answer != BarAnswer.Done) return answer;

        Pay(ref cats, Prices.House);
        Begin(RaiseHouse, now, HouseHours);
        return BarAnswer.Done;
    }

    /// <summary>
    /// Whether the House could be started now with <paramref name="cats"/>, and why not.
    /// </summary>
    public BarAnswer CanStartHouse(long cats)
    {
        if (Stage != BarStage.Dive) return BarAnswer.NotNow;
        if (Working) return BarAnswer.Busy;
        if (Renown < HouseRenown) return BarAnswer.NeedsRenown;
        if (Favours < HouseFavours) return BarAnswer.NeedsFavours;
        return cats < Prices.House ? BarAnswer.TooDear : BarAnswer.Done;
    }

    /// <summary>
    /// Adds renown nobody earned: for the F10 menu.
    /// </summary>
    internal void Give(int renown) => Renown += renown;

    /// <summary>
    /// Opens the books of a bar that stands already, as far along as it is: for one whose own are lost. The renown is what it can't have had less of.
    /// </summary>
    internal void TakeBack(BarStage stage, IEnumerable<string> done, double now)
    {
        Stage = stage;
        foreach (string id in done) _done.Add(id);
        if (stage is BarStage.Dive or BarStage.House) (OpenedAt, NextDay) = (now, now + 24);
        Renown = Math.Max(stage == BarStage.House ? HouseRenown : 0, _done.Sum(id => Upgrades.Find(id)?.Renown ?? 0));
    }

    /// <summary>
    /// Renown for a favour kept.
    /// </summary>
    public void Earn(int renown) => Renown += renown;

    /// <summary>
    /// Renown lost, but never below what the last upgrade needed.
    /// </summary>
    public void Lose(int renown)
    {
        int needed = Stage == BarStage.House || Work == RaiseHouse ? HouseRenown : Upgrades.Choices.Any(c => _done.Contains(c.Id) || Work == c.Id) ? PagesRenown : 0;
        Renown = Math.Min(Renown, Math.Max(needed, Renown - renown));
    }

    /// <summary>
    /// The house's cut of a game, on top of the day's takings. Returns what went in the till: nothing into a full one.
    /// </summary>
    public int Skim(int cats)
    {
        int paid = Open ? Math.Clamp(Takings * TillDays - Till, 0, cats) : 0;
        Till += paid;
        return paid;
    }

    /// <summary>
    /// The favours done for the gangs; null where none ask. Not saved here: the favours keep it.
    /// </summary>
    public int? Favours { get; set; }

    /// <summary>
    /// The game hour until which nobody pays for a drink. Not saved here: the favours keep it.
    /// </summary>
    public double DryUntil { get; set; } = double.MinValue;

    /// <summary>
    /// And since when.
    /// </summary>
    public double DryFrom { get; set; } = double.MinValue;

    /// <summary>
    /// What <paramref name="upgrade"/> costs here.
    /// </summary>
    public int PriceOf(Upgrade upgrade) => Favours is not null && upgrade.SwampPrice > 0 ? upgrade.SwampPrice : upgrade.Price;

    /// <summary>
    /// Whether <paramref name="id"/> could be started now with <paramref name="cats"/>, and why not.
    /// </summary>
    public BarAnswer CanStart(string id, long cats)
    {
        if (Upgrades.Find(id) is not { } upgrade || Stage is not (BarStage.Dive or BarStage.House)) return BarAnswer.NotNow;
        if (_done.Contains(id)) return BarAnswer.AlreadyDone;
        if (!Sells(id)) return BarAnswer.NotNow;
        if (upgrade.NeedsHouse && Stage != BarStage.House) return BarAnswer.NotNow;
        if (Working) return BarAnswer.Busy;
        if (upgrade.Slot.Length > 0 && Renown < PagesRenown) return BarAnswer.NeedsRenown;
        if (upgrade.Slot.Length > 0 && Favours < PagesFavours) return BarAnswer.NeedsFavours;
        if (upgrade.Page == Upgrades.BunkPage && Favours < Bunkhouse.Favours) return BarAnswer.NeedsFavours;
        if (upgrade.After.Length > 0 && !_done.Contains(upgrade.After)) return BarAnswer.NeedsAnother;

        return cats < PriceOf(upgrade) ? BarAnswer.TooDear : BarAnswer.Done;
    }

    /// <summary>
    /// Pays for upgrade <paramref name="id"/> and puts the crew on it.
    /// </summary>
    public BarAnswer Start(string id, ref long cats, double now)
    {
        if (CanStart(id, cats) is var answer && answer != BarAnswer.Done) return answer;

        var upgrade = Upgrades.Find(id)!;
        Pay(ref cats, PriceOf(upgrade));
        Begin(id, now, upgrade.Hours);
        return BarAnswer.Done;
    }

    /// <summary>
    /// Whether a new barkeep could be hired now with <paramref name="cats"/>, and why not; <see cref="BarAnswer.Busy"/> with one on the way.
    /// </summary>
    public BarAnswer CanHire(long cats)
    {
        if (Pouring || Stage is not (BarStage.Dive or BarStage.House)) return BarAnswer.NotNow;
        if (KeeperAt >= 0) return BarAnswer.Busy;
        return cats < HirePrice ? BarAnswer.TooDear : BarAnswer.Done;
    }

    /// <summary>
    /// Pays for a new barkeep, who comes in a day.
    /// </summary>
    public BarAnswer Hire(ref long cats, double now)
    {
        if (CanHire(cats) is var answer && answer != BarAnswer.Done) return answer;

        Pay(ref cats, HirePrice);
        KeeperAt = now + HireHours;
        return BarAnswer.Done;
    }

    /// <summary>
    /// The barkeep is dead or gone for good.
    /// </summary>
    public void LoseKeeper() => Pouring = false;

    /// <summary>
    /// Whether a bouncer could be hired now with <paramref name="cats"/>, and why not; <see cref="BarAnswer.Busy"/> with one on the way.
    /// </summary>
    public BarAnswer CanHireBouncer(long cats)
    {
        if (Guarded) return BarAnswer.AlreadyDone;
        if (Stage is not (BarStage.Dive or BarStage.House)) return BarAnswer.NotNow;
        if (BouncerAt >= 0) return BarAnswer.Busy;
        return cats < BouncerPrice ? BarAnswer.TooDear : BarAnswer.Done;
    }

    /// <summary>
    /// Pays for a bouncer, who comes in a day.
    /// </summary>
    public BarAnswer HireBouncer(ref long cats, double now)
    {
        if (CanHireBouncer(cats) is var answer && answer != BarAnswer.Done) return answer;

        Pay(ref cats, BouncerPrice);
        BouncerAt = now + HireHours;
        return BarAnswer.Done;
    }

    /// <summary>
    /// The bouncer is dead or gone for good.
    /// </summary>
    public void LoseBouncer() => Guarded = false;

    /// <summary>
    /// What finishing the work at once costs: its full price again; 0 with none going on.
    /// </summary>
    public int RushPrice => Work switch
    {
        "" => 0,
        RaiseDive => Prices.Dive,
        RaiseHouse => Prices.House,
        _ => Upgrades.Find(Work) is { } work ? PriceOf(work) : 0,
    };

    /// <summary>
    /// Pays the crew to finish at once.
    /// </summary>
    public BarAnswer Rush(ref long cats, double now)
    {
        if (!Working) return BarAnswer.NotNow;
        if (!Pay(ref cats, RushPrice)) return BarAnswer.TooDear;

        return FinishNow(now);
    }

    /// <summary>
    /// Finishes the work at once for nothing: for the F10 menu.
    /// </summary>
    internal BarAnswer FinishNow(double now)
    {
        if (!Working) return BarAnswer.NotNow;

        WorkUntil = Math.Min(WorkUntil, now);
        Advance(now);
        return BarAnswer.Done;
    }

    /// <summary>
    /// A guest pays for a drink. Returns what went in the till: no more than is left of the day's takings, and nothing into a full till.
    /// </summary>
    public int Drink(int price)
    {
        if (!Open) return 0;

        int paid = Math.Max(0, Math.Min(price, Math.Min(Takings - Today, Takings * TillDays - Till)));
        Till += paid;
        Today += paid;
        return paid;
    }

    /// <summary>
    /// Takes everything out of the till.
    /// </summary>
    public int EmptyTill()
    {
        int cats = Till;
        Till = 0;
        return cats;
    }

    static bool Pay(ref long cats, int price)
    {
        if (cats < price) return false;
        cats -= price;
        return true;
    }

    void Begin(string work, double now, double hours) => (Work, WorkFrom, WorkUntil) = (work, now, now + hours);

    #endregion

    #region Time

    /// <summary>
    /// Brings the books up to game hour <paramref name="now"/>, in the order things happened however long ago it last ran. Returns the work finished.
    /// </summary>
    public IReadOnlyList<string> Advance(double now)
    {
        List<string>? finished = null;
        while (true)
        {
            double work = Working ? WorkUntil : double.MaxValue, day = OpenedAt >= 0 ? NextDay : double.MaxValue;
            double keeper = KeeperAt >= 0 ? KeeperAt : double.MaxValue, bouncer = BouncerAt >= 0 ? BouncerAt : double.MaxValue;
            double next = Math.Min(Math.Min(work, day), Math.Min(keeper, bouncer));
            if (next > now) return finished ?? [];

            if (work == next)
            {
                (finished ??= []).Add(Work);
                Finish(WorkUntil);
            }
            else if (keeper == next)
            {
                (finished ??= []).Add(NewKeeper);
                (Pouring, KeeperAt) = (true, -1);
                Keepers++;
            }
            else if (bouncer == next)
            {
                (finished ??= []).Add(NewBouncer);
                (Guarded, BouncerAt) = (true, -1);
                Bouncers++;
            }
            else CloseDay();
        }
    }

    void Finish(double at)
    {
        string work = Work;
        Work = "";
        switch (work)
        {
            case RaiseDive:
                Stage = BarStage.Dive;
                (OpenedAt, NextDay) = (at, at + 24);
                break;
            case RaiseHouse:
                Stage = BarStage.House;
                break;
            case Upgrades.Lookout:
                Unwatched = false;
                break;
            default:
                var upgrade = Upgrades.Find(work);
                bool swap = upgrade is { Swaps: true } && _done.RemoveWhere(id => Upgrades.Find(id)?.Slot == upgrade.Slot) > 0;
                if (_done.Add(work) && !swap) Renown += upgrade?.Renown ?? 0;
                break;
        }
    }

    /// <summary>
    /// The day's end: renown and what guests haven't already paid of the takings, or nothing while the House goes up.
    /// </summary>
    void CloseDay()
    {
        NextDay += 24;
        // Hours of the day on which nobody paid bring nothing.
        double end = NextDay - 24, dry = Math.Clamp(Math.Min(DryUntil, end) - Math.Max(DryFrom, end - 24), 0, 24);
        int rest = (int)(Math.Max(0, Takings - Today) * (24 - dry) / 24);
        Today = 0;
        if (!Open) return;

        Renown++;
        // A till fuller than now allowed (fewer days' worth after a change of the numbers) keeps what it has.
        Till = Math.Max(Till, Math.Min(Till + rest, Takings * TillDays));
    }

    #endregion

    #region Saves

    public void Write(Stream stream)
    {
        using var w = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        w.Write(Format);
        w.Write((int)Stage);
        w.Write(Work);
        w.Write(WorkFrom);
        w.Write(WorkUntil);
        w.Write(Renown);
        w.Write(Till);
        w.Write(OpenedAt);
        w.Write(NextDay);
        w.Write(_done.Count);
        foreach (string id in _done.Order(StringComparer.Ordinal)) w.Write(id);
        w.Write(Pouring);
        w.Write(Keepers);
        w.Write(KeeperAt);
        w.Write(Today);
        w.Write(Guarded);
        w.Write(Bouncers);
        w.Write(BouncerAt);
        w.Write(Unwatched);
    }

    /// <summary>
    /// The books <see cref="Write"/> wrote. Throws <see cref="InvalidDataException"/> for a newer mod's.
    /// </summary>
    public static BarState Read(Stream stream)
    {
        using var r = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        int format = r.ReadInt32();
        if (format is < 1 or > Format) throw new InvalidDataException($"The bar was saved by another version of the mod (format {format}).");

        var state = new BarState
        {
            Stage = (BarStage)r.ReadInt32(),
            Work = r.ReadString(),
            WorkFrom = r.ReadDouble(),
            WorkUntil = r.ReadDouble(),
            Renown = r.ReadInt32(),
            Till = r.ReadInt32(),
            OpenedAt = r.ReadDouble(),
            NextDay = r.ReadDouble(),
        };
        // An id this version doesn't know is kept: it is one a later version sells, and the player paid for it.
        for (int n = r.ReadInt32(); n > 0; n--) state._done.Add(r.ReadString());
        if (format >= 2) (state.Pouring, state.Keepers, state.KeeperAt) = (r.ReadBoolean(), r.ReadInt32(), r.ReadDouble());
        if (format >= 3) state.Today = r.ReadInt32();
        if (format >= 4) (state.Guarded, state.Bouncers, state.BouncerAt) = (r.ReadBoolean(), r.ReadInt32(), r.ReadDouble());
        if (format >= 5) state.Unwatched = r.ReadBoolean();
        return state;
    }

    #endregion
}
