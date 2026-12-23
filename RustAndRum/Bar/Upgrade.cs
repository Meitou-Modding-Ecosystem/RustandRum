namespace RustAndRum.Bar;

/// <summary>
/// Something the ledger sells: its price in cats, the game hours the crew needs, and what it adds.
/// </summary>
/// <param name="Id">Kept in saves: never changed once players have the mod.</param>
/// <param name="Name">The ledger's name for it.</param>
/// <param name="Line">The ledger's line under the name.</param>
/// <param name="Price">Its price in cats.</param>
/// <param name="After">The id of the upgrade that has to be done first, or "".</param>
/// <param name="TillPercent">What it adds to a day's takings, in percent of the stage's own.</param>
/// <param name="Hours">The game hours the crew needs.</param>
/// <param name="Renown">The renown it adds once done; a choice adds it only the first time its slot is filled.</param>
/// <param name="Slot">The slot it is a choice for, or "": a slot holds one, and a new one takes the old one's place.</param>
public sealed record Upgrade(string Id, string Name, string Line, int Price, string After = "", int TillPercent = 0, double Hours = 12, int Renown = 1,
    string Slot = "");

/// <summary>
/// The upgrades there are.
/// </summary>
public static class Upgrades
{
    public const string Junk = "junk", Lamps = "lamps", Table = "table", Sign = "sign", Barrels = "barrels";

    public const string Counter = "counter", Seating = "seating", Outside = "outside";

    public const string Scrap = "counter-scrap", Polished = "counter-polished", Benches = "seating-benches", Booths = "seating-booths",
        LampPosts = "outside-lamps", Canopy = "outside-canopy";

    /// <summary>
    /// The first page of the ledger, open from the day the Dive is.
    /// </summary>
    public static IReadOnlyList<Upgrade> First { get; } =
    [
        new(Junk, "Clear out the junk", "Nobody drinks next to a dead drum", 500),
        new(Lamps, "Gas lamps", "So they can see what they are drinking", 1000),
        new(Table, "A table and more stools", "Room for one more guest", 800, After: Junk),
        new(Sign, "A sign over the door", "Guests come more often", 1200),
        new(Barrels, "Barrels behind the bar", "A little more in the till each day", 1500, TillPercent: 5),
    ];

    /// <summary>
    /// The slots, in the order of their pages.
    /// </summary>
    public static IReadOnlyList<string> Slots { get; } = [Counter, Seating, Outside];

    /// <summary>
    /// The choices, two to a slot. They open with <see cref="BarState.PagesRenown"/> renown.
    /// </summary>
    public static IReadOnlyList<Upgrade> Choices { get; } =
    [
        new(Scrap, "Scrap", "Hull plate and rivets. Suits the place, and nobody minds a spill.", 4000, Renown: 2, Slot: Counter),
        new(Polished, "Polished", "Proper joinery. Takes a little more in the till each day.", 7000, TillPercent: 10, Renown: 2, Slot: Counter),
        new(Benches, "Benches", "Everyone budges up. Room for a couple more.", 3000, After: Table, Renown: 2, Slot: Seating),
        new(Booths, "Booths", "Fewer seats, but a better class of drinker.", 6000, After: Table, Renown: 2, Slot: Seating),
        new(LampPosts, "Lamp posts", "They can find the door in the dark. Finding it again is up to them.", 3000, Renown: 2, Slot: Outside),
        new(Canopy, "Canopy", "Shade, and somewhere to sit when it is full inside.", 8000, Renown: 2, Slot: Outside),
    ];

    /// <summary>
    /// The choices for <paramref name="slot"/>.
    /// </summary>
    public static IEnumerable<Upgrade> For(string slot) => Choices.Where(u => u.Slot == slot);

    /// <summary>
    /// The upgrade of that id, or null.
    /// </summary>
    public static Upgrade? Find(string id) => First.Concat(Choices).FirstOrDefault(u => u.Id == id);
}
