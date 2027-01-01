using System.Globalization;
using ThreeLeggedBonedog.Bar;

namespace ThreeLeggedBonedog.Ledger;

/// <summary>
/// One line of the ledger's list.
/// </summary>
public sealed record LedgerRow(Upgrade Upgrade, BarAnswer Answer);

/// <summary>
/// What the ledger shows: a copy of the books made by the simulation, so that the interface never reads them while a tick runs.
/// </summary>
public sealed record LedgerView(BarStage Stage, long Cats, int Till, int Renown, int Day, IReadOnlyList<LedgerRow> Rows, IReadOnlyList<LedgerRow> Choices,
    string Work, double HoursLeft, int RushPrice, bool Tidy, BarAnswer House, bool Pouring, BarAnswer Hire, BarAnswer Bouncer = BarAnswer.NotNow)
{
    /// <summary>
    /// The books as they stand at game hour <paramref name="now"/>, with <paramref name="cats"/> in the player's purse.
    /// The arm wrestling table is only listed while there is somebody to run the matches (<paramref name="wrestles"/>), or once it is bought.
    /// </summary>
    public static LedgerView Of(BarState bar, long cats, double now, bool wrestles = false) => new(bar.Stage, cats, bar.Till, bar.Renown, bar.Day(now),
        Of(bar, wrestles || bar.Done.Contains(Upgrades.Wrestling) || bar.Work == Upgrades.Wrestling ? Upgrades.Listed : Unwrestled, cats), Of(bar, Upgrades.Choices, cats), bar.Work, Math.Max(0, bar.WorkUntil - now), bar.RushPrice, bar.Tidy, bar.CanStartHouse(cats),
        bar.Pouring, bar.CanHire(cats), bar.CanHireBouncer(cats)) { Prices = bar.Prices, Favours = bar.Favours };

    public required BarPrices Prices { get; init; }

    /// <summary>
    /// The favours done for the gangs; null where none ask.
    /// </summary>
    public int? Favours { get; init; }

    public string BouncerName { get; init; } = BarPlace.Hub.Bouncer.Name;

    /// <summary>
    /// The gangs' pages, none where no gang calls; the favour under way; and whether everybody drinks for nothing today.
    /// </summary>
    public IReadOnlyList<GangPage> Gangs { get; init; } = [];
    public string Under { get; init; } = "";
    public bool Free { get; init; }

    static readonly IReadOnlyList<Upgrade> Unwrestled = [.. Upgrades.Listed.Where(u => u.Id != Upgrades.Wrestling)];

    static IReadOnlyList<LedgerRow> Of(BarState bar, IReadOnlyList<Upgrade> upgrades, long cats) => [.. upgrades.Where(u => bar.Sells(u.Id)).Select(u => new LedgerRow(bar.PriceOf(u) == u.Price ? u : u with { Price = bar.PriceOf(u) }, bar.CanStart(u.Id, cats)))];

    /// <summary>
    /// Whether it says the same as <paramref name="other"/>.
    /// </summary>
    public bool Same(LedgerView other) => this with { Rows = other.Rows, Choices = other.Choices, Gangs = other.Gangs } == other && Gangs.SequenceEqual(other.Gangs) && Rows.SequenceEqual(other.Rows) && Choices.SequenceEqual(other.Choices);

    /// <summary>
    /// Whether the four pages of choices are open.
    /// </summary>
    public bool PagesOpen => Renown >= BarState.PagesRenown && !(Favours < BarState.PagesFavours);

    /// <summary>
    /// Whether the House could be built, cats aside.
    /// </summary>
    public bool HouseOpen => Renown >= BarState.HouseRenown && !(Favours < BarState.HouseFavours);

    /// <summary>
    /// What a page that is shut takes.
    /// </summary>
    public string Takes(bool house) => $"Needs {(house ? BarState.HouseRenown : BarState.PagesRenown)} renown"
        + (Favours is null ? "" : house ? $" and {Counted(BarState.HouseFavours)} for the gangs" : $" and {Counted(BarState.PagesFavours)} for the gangs");

    /// <summary>
    /// What the bunkhouse's page takes while it is shut.
    /// </summary>
    public string BunkTakes => Stage != BarStage.House ? "Needs the House" : $"Needs {Counted(Bunkhouse.Favours)} for the gangs";

    static string Counted(int favours) => favours switch { 1 => "one favour", 2 => "two favours", 3 => "three favours", 4 => "four favours", _ => $"{favours} favours" };

    /// <summary>
    /// Whether <paramref name="page"/> can be turned to.
    /// </summary>
    public bool CanTurnTo(string page) => page switch
    {
        Upgrades.FirstPage => true,
        LedgerWindow.GangsPage => Gangs.Count > 0,
        Upgrades.HousePage => Stage == BarStage.House || Raising || HouseOpen,
        Upgrades.RoomPage or Upgrades.RoofPage => Stage == BarStage.House,
        Upgrades.BunkPage => Stage == BarStage.House && !(Favours < Bunkhouse.Favours),
        _ => PagesOpen,
    };

    /// <summary>
    /// Whether the House is going up: the bar is shut until it stands.
    /// </summary>
    public bool Raising => Work == BarState.RaiseHouse;

    /// <summary>
    /// The book it is written in, by its folder of pictures: better kept as the bar grows.
    /// </summary>
    public string Book => Stage == BarStage.House ? "leather" : Tidy ? "tidy" : "stained";

    /// <summary>
    /// The upgrades listed on <paramref name="page"/>.
    /// </summary>
    public IEnumerable<LedgerRow> On(string page) => Rows.Where(r => r.Upgrade.Page == page);

    /// <summary>
    /// The id of what stands in <paramref name="slot"/>, or "".
    /// </summary>
    public string Chosen(string slot) => Choices.FirstOrDefault(r => r.Upgrade.Slot == slot && r.Answer == BarAnswer.AlreadyDone)?.Upgrade.Id ?? "";

    /// <summary>
    /// The layers of the bar's drawing, back to front, with <paramref name="next"/>, what is bought or looked at, in red in its place.
    /// </summary>
    public IEnumerable<string> Layers(string next)
    {
        if (Upgrades.Find(next)?.Page == Upgrades.BunkPage)
        {
            foreach (string id in On(Upgrades.BunkPage).Select(r => r.Upgrade.Id))
                if (Has(id)) yield return $"bar-{id}";
                else if (id == next) yield return $"bar-{id}-next";
            yield break;
        }

        string slot = Upgrades.Find(next)?.Slot ?? "";
        // The two floors lie over the shack's ground floor: only what hangs from its ceiling or front is drawn anew.
        bool house = Stage == BarStage.House || next == BarState.RaiseHouse;
        string In(string id) => house && (id is Upgrades.Lamps or Upgrades.Sign) ? $"house-{id}" : $"bar-{id}";
        yield return !house ? "bar-shack" : Stage == BarStage.House ? "house" : "house-next";
        if (Pouring) yield return "bar-keeper";
        else if (Hire == BarAnswer.Busy) yield return "bar-keeper-next";
        // With its lookout dead the post is no longer for sale, and still there.
        if (Has(Upgrades.Watch) && Rows.All(r => r.Upgrade.Id != Upgrades.Watch)) yield return In(Upgrades.Watch);
        foreach (string id in Rows.Where(r => r.Upgrade.Page != Upgrades.BunkPage).Select(r => r.Upgrade.Id))
        {
            // The junk is there until it is cleared; everything else once it is bought. Benches or booths stand where the table did.
            if (id == next) yield return $"{In(id)}-next";
            else if (id == Upgrades.Table && (slot == Upgrades.Seating || Chosen(Upgrades.Seating).Length > 0)) continue;
            else if (Has(id) != (id == Upgrades.Junk)) yield return In(id);
        }

        foreach (string s in Upgrades.Slots)
        {
            string stands = Chosen(s);
            if (s == Upgrades.Outside)
            {
                foreach (string id in Upgrades.For(s).Select(u => u.Id))
                    if (id == next || Choices.Any(r => r.Upgrade.Id == id && r.Answer == BarAnswer.AlreadyDone)) yield return id == next ? $"bar-{id}-next" : $"bar-{id}";
            }
            else if (s == slot) yield return $"bar-{next}-next";
            else if (stands.Length > 0) yield return $"bar-{stands}";
            else if (s is Upgrades.Counter or Upgrades.Portrait) yield return $"bar-{s}";
        }
    }

    /// <summary>
    /// Whether <paramref name="id"/> is done.
    /// </summary>
    public bool Has(string id) => Rows.Any(r => r.Upgrade.Id == id && r.Answer == BarAnswer.AlreadyDone);

    /// <summary>
    /// The row of <paramref name="page"/> shown as picked: the player's pick while it isn't done, else the first that isn't; null with all done.
    /// </summary>
    public LedgerRow? Picked(string pick, string page = Upgrades.FirstPage) =>
        On(page).FirstOrDefault(r => r.Upgrade.Id == pick && r.Answer != BarAnswer.AlreadyDone) ??
        On(page).FirstOrDefault(r => r.Upgrade.Id == Work) ??
        On(page).FirstOrDefault(r => r.Answer != BarAnswer.AlreadyDone);

    /// <summary>
    /// How long the work still takes, in words.
    /// </summary>
    public string Wait => Math.Ceiling(HoursLeft) is var hours and > 1 ? $"{hours:0} hours" : "an hour";

    /// <summary>
    /// The line under the list: how the work goes, or what the picked upgrade takes or lacks.
    /// </summary>
    public string Note(LedgerRow? picked)
    {
        if (Work.Length > 0)
            return $"The work is under way. {(HoursLeft <= 1 ? "Nearly done" : $"{Wait} to go")}.";

        return picked switch
        {
            null => "That is everything on this page.",
            { Answer: BarAnswer.AlreadyDone } => "This is the one you have.",
            { Answer: BarAnswer.NeedsAnother } => $"{Upgrades.Find(picked.Upgrade.After)!.Name} first.",
            { Answer: BarAnswer.TooDear } => Short(picked.Upgrade.Price),
            { Upgrade: { Swaps: true } u } when Chosen(u.Slot).Length > 0 => $"Ready in {u.Hours:0} hours. The old one goes.",
            { Upgrade: var u } => $"Ready in {u.Hours:0} hours.{(u.Renown > 0 ? $" Adds {u.Renown} renown." : "")}",
        };
    }

    string Short(long price) => price - Cats == 1 ? "You are 1 cat short." : $"You are {Number(price - Cats)} cats short.";

    /// <summary>
    /// <see cref="Note"/> for the House itself.
    /// </summary>
    public string HouseNote => Work.Length > 0 ? Note(null) : House == BarAnswer.TooDear ? Short(Prices.House) : "Ready in two days.";

    /// <summary>
    /// The line over the drawing while nobody pours or the bouncer is on the way; "" otherwise.
    /// </summary>
    public string KeeperNote => Pouring ? Bouncer == BarAnswer.Busy ? $"{BouncerName} is on the way" : Free ? "On the house today: nothing goes in the till" : "" : Hire == BarAnswer.Busy ? "In red: the new barkeep, who is on the way" : "Nobody behind the counter: the till takes half";

    /// <summary>
    /// A number as the ledger writes it, whatever the machine's language: its letters are only those of the picture.
    /// </summary>
    public static string Number(long number) => number.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>
    /// The page's last line: how far the next pages are.
    /// </summary>
    public string Ahead => this switch
    {
        { Raising: true } => "The bar is shut until the House is done.",
        { Stage: BarStage.House } => "The bar has made a name for itself.",
        { HouseOpen: true } => "The House is yours to build.",
        { PagesOpen: true, Tidy: true } => Short(BarState.HouseRenown, BarState.HouseFavours, "the House"),
        { PagesOpen: true } => "The next four pages are yours to do up.",
        _ => Short(BarState.PagesRenown, BarState.PagesFavours, "the next four pages"),
    };

    string Short(int renown, int favours, string opens)
    {
        (int more, int owed) = (Math.Max(0, renown - Renown), Favours is { } done ? Math.Max(0, favours - done) : 0);
        string first = more == 0 ? "" : more == 1 ? "One more renown" : $"{more} more renown", second = owed == 0 ? "" : $"{Counted(owed)} for the gangs";
        if (more == 0) second = char.ToUpperInvariant(second[0]) + second[1..];
        return $"{first}{(more > 0 && owed > 0 ? " and " : "")}{second} {(owed > 1 || more > 0 && owed > 0 ? "open" : "opens")} {opens}.";
    }
}
