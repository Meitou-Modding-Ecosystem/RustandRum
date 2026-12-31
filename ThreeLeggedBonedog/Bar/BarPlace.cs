namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// What one bar has of its own: the town it stands outside, its owner and what its people are tagged with. Each open place has a
/// <see cref="BarSystem"/>, with books, people and a save entry apart from the others'.
/// </summary>
/// <param name="Key">Names the bar in the player's orders.</param>
/// <param name="System">The system's name, which its save data is kept under: never changes once released.</param>
/// <param name="Tags">What every squad's tag of this bar starts with: saved with the squads, so it never changes either.</param>
/// <param name="Town">The record of the town it stands outside.</param>
/// <param name="TownName">The town as messages name it.</param>
/// <param name="Name">The bar's name once it is open.</param>
/// <param name="Called">What messages call it.</param>
sealed record BarPlace(string Key, string System, string Tags, string Town, string TownName, string Name, string Called)
{
    /// <summary>
    /// The first bar, outside The Hub. Its save entry and tags are those of the versions that had no other.
    /// </summary>
    public static readonly BarPlace Hub = new("hub", "bar", "threeleggedbonedog.", "18919-Newwworld.mod", "The Hub", "The Three-Legged Bonedog", "the bar")
    {
        Owner = "Halen", OwnerRecord = BarRecords.Halen, OwnerSquad = BarRecords.HalenSquad, OwnerTag = "halen",
        Shape = new HubShape(),
        Seen = "with an old man outside it", AfterFight = "I did say. I just pour the drinks.",
        Bouncer = new("Big Gristle", BarRecords.BouncerSquad, "Oi. Not by the door.", "Right. Who's first?", BarRecords.DriedMeat, "That one was going off anyway."),
    };

    /// <summary>
    /// The second, in the swamp outside Rot (docs/swamp-bar.md). Being built.
    /// </summary>
    public static readonly BarPlace Rot = new("rot", "bar-rot", "threeleggedbonedog.rot.", "66517-Dialogue.mod", "Rot", "The Drowned Rat", "the Drowned Rat")
    {
        Owner = "Sedge", OwnerRecord = BarRecords.Sedge, OwnerSquad = BarRecords.SedgeSquad, OwnerTag = "sedge", Prices = new(4_000, 15_000, 90_000), Shape = new SwampShape(),
        Seen = "with a woman in a long coat outside it", AfterFight = "Leave them there. Something will be along for them.", Nearest = 1500, Furthest = 5000,
        Bouncer = new("Plank", BarRecords.PlankSquad, "Not here. She said not here.", "Is this the bit where I hit them?"),
        KeeperSquad = BarRecords.SwampKeeperSquad, HouseGoods = BarRecords.InnGoods,
        Lookout = new("Squint", BarRecords.SquintSquad, ["Company. Not the drinking sort.", "Something's on the path. Heads down."], ["That's that. Mind the bolts, I want them back."]),
    };

    /// <summary>
    /// The bars the game has, the first being the one outside The Hub. The one in the swamp isn't ready: only with THREELEGGEDBONEDOG_ROT=1 in
    /// the environment, for working on it, or in a build made with -p:Rot=1, for trying it out.
    /// </summary>
    public static readonly IReadOnlyList<BarPlace> All =
#if ROT
        [Hub, Rot];
#else
        Environment.GetEnvironmentVariable("THREELEGGEDBONEDOG_ROT") == "1" ? [Hub, Rot] : [Hub];
#endif

    public required BarShape Shape { get; init; }

    /// <summary>
    /// Whether gangs ask favours here, and the bar needs some done to grow.
    /// </summary>
    public bool Asks => Shape.Hides(false).Count > 0;

    /// <summary>
    /// What it costs. The owner's words name the first.
    /// </summary>
    public BarPrices Prices { get; init; } = new(BarState.WreckPrice, BarState.DivePrice, BarState.HousePrice);

    public required string Owner { get; init; }
    public required string OwnerRecord { get; init; }
    public required string OwnerSquad { get; init; }

    /// <summary>
    /// Whoever pours after the owner, and what the bar sells besides once it is grown.
    /// </summary>
    public string KeeperSquad { get; init; } = BarRecords.KeeperSquad;
    public IReadOnlyList<(string Item, int Count)> HouseGoods { get; init; } = BarRecords.HouseGoods;

    /// <summary>
    /// The end of the owner's squad's tag.
    /// </summary>
    public required string OwnerTag { get; init; }

    /// <summary>
    /// Who stands at its door once hired.
    /// </summary>
    public required BarBouncer Bouncer { get; init; }

    /// <summary>
    /// Who is seen at the wreck, for the message that tells of it.
    /// </summary>
    public required string Seen { get; init; }

    /// <summary>
    /// What the larger building is called, and an upgrade's name here.
    /// </summary>
    public string Larger => Say("House");
    public string Say(string name) => Key == "rot" ? Ledger.SwampWords.Of(name) : name;

    /// <summary>
    /// Who mans the crossbow of the watch post; null where none is sold.
    /// </summary>
    public BarLookout? Lookout { get; init; }

    /// <summary>
    /// What the owner says once the bouncer's fight is over; "" for nothing.
    /// </summary>
    public string AfterFight { get; init; } = "";

    /// <summary>
    /// How near to and how far from the town's middle the bar may stand, and how far from every other place.
    /// </summary>
    public float Nearest { get; init; } = BarSite.Nearest;
    public float Furthest { get; init; } = BarSite.Furthest;
    public float Clear { get; init; } = BarSite.Clear;

    public string OwnersTag => Tags + OwnerTag;
    public string KeeperTag => Tags + "keeper.";
    public string GuestTag => Tags + "guests.";
    public string CrewTag => Tags + "mercenaries.";
    public string DealerTag => Tags + "dealer.";
    public string WrestlerTag => Tags + "wrestler.";
    public string BouncerTag => Tags + "bouncer.";
    public string LookoutTag => Tags + "lookout.";
    public string FavourTag => Tags + "favour.";

    /// <summary>
    /// Whether a squad's tag is one of this bar's.
    /// </summary>
    public bool Has(string tag)
    {
        if (tag == OwnersTag) return true;

        foreach (string start in (ReadOnlySpan<string>)[KeeperTag, GuestTag, CrewTag, DealerTag, WrestlerTag, BouncerTag, LookoutTag, FavourTag])
            if (tag.StartsWith(start, StringComparison.Ordinal)) return true;
        return false;
    }

    /// <summary>
    /// <see cref="Called"/> at the start of a sentence.
    /// </summary>
    public string Begins => char.ToUpperInvariant(Called[0]) + Called[1..];
}

/// <summary>
/// A bar's bouncer: his name, which every one hired after him goes by too, what he says stepping in, and what he takes off the barkeep's shelf and
/// says to that; "" for nothing.
/// </summary>
sealed record BarBouncer(string Name, string Squad, string Warning, string Challenge, string Eats = "", string Eaten = "");

/// <summary>
/// The one behind the watch post's crossbow: the name, which every one hired after goes by too, and what is said at the first shot of a fight and
/// once it is quiet again.
/// </summary>
sealed record BarLookout(string Name, string Squad, IReadOnlyList<string> Sights, IReadOnlyList<string> Quiet);
