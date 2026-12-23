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
/// <param name="Renown">The renown it adds once done.</param>
public sealed record Upgrade(string Id, string Name, string Line, int Price, string After = "", int TillPercent = 0, double Hours = 12, int Renown = 1);

/// <summary>
/// The upgrades there are.
/// </summary>
public static class Upgrades
{
    public const string Junk = "junk", Lamps = "lamps", Table = "table", Sign = "sign", Barrels = "barrels";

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
    /// The upgrade of that id, or null.
    /// </summary>
    public static Upgrade? Find(string id) => First.FirstOrDefault(u => u.Id == id);
}
