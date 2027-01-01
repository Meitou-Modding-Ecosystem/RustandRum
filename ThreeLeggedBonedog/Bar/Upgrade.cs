namespace ThreeLeggedBonedog.Bar;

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
/// <param name="Slot">The slot it is a choice for, or "".</param>
/// <param name="Page">The page of the ledger it is listed on, for one that is no choice.</param>
public sealed record Upgrade(string Id, string Name, string Line, int Price, string After = "", int TillPercent = 0, double Hours = 9, int Renown = 1,
    string Slot = "", string Page = Upgrades.FirstPage)
{
    /// <summary>
    /// Whether it needs the House's two floors.
    /// </summary>
    public bool NeedsHouse => Page != Upgrades.FirstPage;

    /// <summary>
    /// Its price where gangs ask favours, when it is another there; else 0.
    /// </summary>
    public int SwampPrice { get; init; }

    /// <summary>
    /// Whether it takes the place of the other one in its slot. Outside there is room for both.
    /// </summary>
    public bool Swaps => Slot is not ("" or Upgrades.Outside);
}

/// <summary>
/// The upgrades there are.
/// </summary>
public static class Upgrades
{
    public const string FirstPage = "first", HousePage = "house", RoomPage = "room", RoofPage = "roof", BunkPage = "bunk";

    public const string Junk = "junk", Lamps = "lamps", Table = "table", Sign = "sign", Barrels = "barrels", Cards = "cards", Watch = "watch", Lookout = "watch-lookout", WatchCrossbow = "watch-crossbow";

    public const string Counter = "counter", Seating = "seating", Outside = "outside", Portrait = "portrait";

    public const string Scrap = "counter-scrap", Polished = "counter-polished", Benches = "seating-benches", Booths = "seating-booths",
        LampPosts = "outside-lamps", Canopy = "outside-canopy", Plain = "portrait-plain", Framed = "portrait-framed";

    public const string Fans = "fans", Stove = "stove", Boards = "boards", Wrestling = "wrestling", TopShelf = "top-shelf", Upstairs = "upstairs";

    public const string Room = "room", Beds = "room-beds", Safe = "room-safe", Storage = "room-storage", Furnishings = "room-furnishings";

    public const string Crossbow = "roof-crossbow", SecondCrossbow = "roof-crossbow-2", Chairs = "roof-chairs";

    public const string Bunk = "bunk", BunkBeds = "bunk-beds", BunkStove = "bunk-stove", BunkSeats = "bunk-seats", BunkFurnishings = "bunk-furnishings";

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
        new(Cards, "A card table", "A dealer comes with it, and a game of Cat Crawlers", 3000, After: Table),
        new(Watch, "A watch post", "A tower by the path, with a crossbow and Squint", 2500),
        new(Lookout, "Another lookout", "The crossbow is fine. Squint is not", 1000, After: Watch, Hours: 12, Renown: 0),
    ];

    /// <summary>
    /// Everything the ledger sells.
    /// </summary>
    public static IEnumerable<Upgrade> All => [.. First, .. Choices, .. House, .. OwnRoom, .. Roof, .. Bunks];

    /// <summary>
    /// The slots, in the order of their pages.
    /// </summary>
    public static IReadOnlyList<string> Slots { get; } = [Counter, Seating, Outside, Portrait];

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
        new(Canopy, "Canopy", "Shade, and more seats. Once the House stands, mercenaries like to drink here.", 8000, Renown: 2, Slot: Outside),
        new(Plain, "Plain", "She sat for it. She could hardly do much else.", 2500, Renown: 2, Slot: Portrait),
        new(Framed, "Framed", "Proper oils, in a noble's frame. Nobody asks which noble.", 7000, Renown: 2, Slot: Portrait),
    ];

    /// <summary>
    /// The House's page, once it stands.
    /// </summary>
    public static IReadOnlyList<Upgrade> House { get; } =
    [
        new(Fans, "Ceiling fans", "They move the smoke about", 4000, Renown: 2, Page: HousePage),
        new(Stove, "A stove", "Something hot, if you are not fussy", 5000, Renown: 2, Page: HousePage),
        new(Boards, "Weapon boards", "Hang up a blade and let them ask about it", 6000, Renown: 2, Page: HousePage),
        new(TopShelf, "A top shelf", "The good bottles. More in the till each day", 9000, TillPercent: 10, Renown: 2, Page: HousePage),
        new(Upstairs, "Seats upstairs", "For those who like to look down on people", 15000, Hours: 18, Renown: 2, Page: HousePage),
        new(Wrestling, "An arm wrestling table", "Upstairs. A Shek comes with it, and wants your arm", 8000, Renown: 2, Page: HousePage),
        new(WatchCrossbow, "A better crossbow", "For the watch post. Squint has been asking", 8000, After: Watch, Renown: 0, Page: HousePage),
    ];

    /// <summary>
    /// The player's own room, upstairs in the House. Nobody else sees it, so it adds no renown.
    /// </summary>
    public static IReadOnlyList<Upgrade> OwnRoom { get; } =
    [
        new(Room, "A room of your own", "A bed, a chest and a wall to keep them behind", 5000, Hours: 18, Renown: 0, Page: RoomPage),
        new(Beds, "Another bed", "So the squad can stop drawing lots", 4000, After: Room, Renown: 0, Page: RoomPage),
        new(Storage, "Cabinets", "Somewhere to put it all", 4000, After: Room, Renown: 0, Page: RoomPage),
        new(Safe, "A safe", "For what you would rather not lose", 8000, After: Room, Renown: 0, Page: RoomPage),
        new(Furnishings, "Furnishings", "A rug, a lamp and something for the wall", 10000, After: Room, Renown: 0, Page: RoomPage),
    ];

    /// <summary>
    /// The House's roof: the squad's own, like the room, so it adds no renown.
    /// </summary>
    public static IReadOnlyList<Upgrade> Roof { get; } =
    [
        new(Crossbow, "A crossbow over the door", "Somebody has to stand behind it", 8000, Renown: 0, Page: RoofPage),
        new(SecondCrossbow, "Another crossbow", "For the ones who come round the other side", 8000, After: Crossbow, Renown: 0, Page: RoofPage),
        new(Chairs, "Chairs with a view", "Two of them, and all that rock to look at", 2500, Renown: 0, Page: RoofPage),
    ];

    /// <summary>
    /// The bunkhouse beside the bar. By the time it can be built no more renown is needed, so it adds none.
    /// </summary>
    public static IReadOnlyList<Upgrade> Bunks { get; } =
    [
        new(Bunk, "A bunkhouse", "Four beds next door, for those who can't find the road", 20000, Hours: 24, Renown: 0, Page: BunkPage) { SwampPrice = 25000 },
        new(BunkBeds, "More beds", "They will sleep anywhere. This way they pay for it", 8000, After: Bunk, Renown: 0, Page: BunkPage) { SwampPrice = 12000 },
        new(BunkStove, "A stove by the beds", "Something hot, and they stay for one more in the morning", 5000, After: Bunk, Renown: 0, Page: BunkPage),
        new(BunkSeats, "Somewhere to sit", "To take their boots off. Somebody has to ask them to", 3000, After: Bunk, Renown: 0, Page: BunkPage),
        new(BunkFurnishings, "A rug and a shelf", "It looks less like a cell", 6000, After: Bunk, Renown: 0, Page: BunkPage),
    ];

    /// <summary>
    /// Everything that is listed and no choice, page by page.
    /// </summary>
    public static IReadOnlyList<Upgrade> Listed { get; } = [.. First, .. House, .. OwnRoom, .. Roof, .. Bunks];

    /// <summary>
    /// The choices for <paramref name="slot"/>.
    /// </summary>
    public static IEnumerable<Upgrade> For(string slot) => Choices.Where(u => u.Slot == slot);

    /// <summary>
    /// The upgrade of that id, or null.
    /// </summary>
    public static Upgrade? Find(string id) => Listed.Concat(Choices).FirstOrDefault(u => u.Id == id);
}
