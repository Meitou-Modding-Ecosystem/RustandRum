using System.Numerics;
using Meitou.Data.Fcs;
using Meitou.Modding;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// The mod's records, made while the game's data loads. The ids are kept in saves: never changed once players have the mod.
/// Everything the bar places is a record of its own, so that a save without the mod keeps none of it.
/// </summary>
static class BarRecords
{
    public const string Dive = "1-ThreeLeggedBonedog.mod", House = "2-ThreeLeggedBonedog.mod", CanopyRoof = "3-ThreeLeggedBonedog.mod", Bunkhouse = "4-ThreeLeggedBonedog.mod", SleepSign = "5-ThreeLeggedBonedog.mod";
    public const string Halen = "10-ThreeLeggedBonedog.mod", HalenSquad = "11-ThreeLeggedBonedog.mod", StandAbout = "12-ThreeLeggedBonedog.mod";
    public const string Mercenaries = "5462-gamedata.base", MercenaryGuild = "1214-gamedata.base", GoHome = "2668-gamedata.base", HangOut = "14499-gamedata.base", Dealer = "49317-Dialogue.mod", DealerSquad = "19-ThreeLeggedBonedog.mod", Wrestler = "24-ThreeLeggedBonedog.mod", WrestlerSquad = "25-ThreeLeggedBonedog.mod", Guest = "13-ThreeLeggedBonedog.mod", GuestSquad = "14-ThreeLeggedBonedog.mod";
    public const string Keeper = "15-ThreeLeggedBonedog.mod", KeeperSquad = "16-ThreeLeggedBonedog.mod", Bottles = "17-ThreeLeggedBonedog.mod", Sitting = "18-ThreeLeggedBonedog.mod", MountedCrossbow = "150-ThreeLeggedBonedog.mod";
    public const string DriedMeat = "42334-changes_otto.mod";
    public const string Bouncer = "26-ThreeLeggedBonedog.mod", BouncerSquad = "27-ThreeLeggedBonedog.mod", BouncerTalk = "28-ThreeLeggedBonedog.mod", BouncerStats = "29-ThreeLeggedBonedog.mod";
    public const string Katana = "151-ThreeLeggedBonedog.mod", Chopper = "152-ThreeLeggedBonedog.mod", Sabre = "153-ThreeLeggedBonedog.mod", Cleaver = "154-ThreeLeggedBonedog.mod";

    // The swamp bar's, 300 to 399.
    public const string SwampBar = "300-ThreeLeggedBonedog.mod", SwampInn = "301-ThreeLeggedBonedog.mod";
    const string Boards = "302-ThreeLeggedBonedog.mod", Plaster = "303-ThreeLeggedBonedog.mod", SwampDoors = "304-ThreeLeggedBonedog.mod", RatSheet = "305-ThreeLeggedBonedog.mod", SedgeTalk = "308-ThreeLeggedBonedog.mod";
    public const string Plank = "320-ThreeLeggedBonedog.mod", PlankSquad = "321-ThreeLeggedBonedog.mod";
    public const string Squint = "372-ThreeLeggedBonedog.mod", SquintSquad = "373-ThreeLeggedBonedog.mod";
    const string SquintTalk = "374-ThreeLeggedBonedog.mod", SquintStats = "375-ThreeLeggedBonedog.mod";
    /// <summary>
    /// The boards the game lays over the mud in the swamp's towns, as large as they were modelled: what draws them gives them their size.
    /// </summary>
    public const string Walkboard = "398-ThreeLeggedBonedog.mod";

    public const string WatchPost = "309-ThreeLeggedBonedog.mod", BetterCrossbow = "378-ThreeLeggedBonedog.mod", SwampBunkhouse = "379-ThreeLeggedBonedog.mod";
    // What the swamp's bar keeps behind the counter, and whoever pours it after Sedge.
    public const string SwampShelf = "376-ThreeLeggedBonedog.mod", SwampKeeperSquad = "377-ThreeLeggedBonedog.mod";
    const string PlankTalk = "322-ThreeLeggedBonedog.mod", PlankStats = "323-ThreeLeggedBonedog.mod";
    public const string Sedge = "306-ThreeLeggedBonedog.mod", SedgeSquad = "307-ThreeLeggedBonedog.mod";
    public const string Grayflayer = "324-ThreeLeggedBonedog.mod", GrayflayerSquad = "325-ThreeLeggedBonedog.mod", Hound = "327-ThreeLeggedBonedog.mod", HoundSquad = "328-ThreeLeggedBonedog.mod",
        ThirstyHound = "344-ThreeLeggedBonedog.mod", HoundTable = "345-ThreeLeggedBonedog.mod", Parcel = "348-ThreeLeggedBonedog.mod";
    public const string Blackshifter = "358-ThreeLeggedBonedog.mod", BlackshifterSquad = "359-ThreeLeggedBonedog.mod", Loser = "346-ThreeLeggedBonedog.mod", LoserSquad = "347-ThreeLeggedBonedog.mod";
    public const string Runaway = "361-ThreeLeggedBonedog.mod", RunawaySquad = "362-ThreeLeggedBonedog.mod", Twinblade = "364-ThreeLeggedBonedog.mod", TwinbladeTwo = "365-ThreeLeggedBonedog.mod", TwinbladeSquad = "366-ThreeLeggedBonedog.mod";
    public const string StoneRat = "368-ThreeLeggedBonedog.mod", StoneRatTwo = "369-ThreeLeggedBonedog.mod", StoneRatSquad = "370-ThreeLeggedBonedog.mod";
    public const string Sleeper = "389-ThreeLeggedBonedog.mod", SleeperSquad = "390-ThreeLeggedBonedog.mod";
    const string SleeperTalk = "391-ThreeLeggedBonedog.mod";
    public const string Dozer = "392-ThreeLeggedBonedog.mod", DozerSquad = "393-ThreeLeggedBonedog.mod";
    const string DozerTalk = "394-ThreeLeggedBonedog.mod";
    const string RunawayTalk = "363-ThreeLeggedBonedog.mod", TwinbladeTalk = "367-ThreeLeggedBonedog.mod", StoneRatTalk = "371-ThreeLeggedBonedog.mod";
    const string BlackshifterTalk = "360-ThreeLeggedBonedog.mod", LoserTalk = "349-ThreeLeggedBonedog.mod";
    const string GrayflayerTalk = "326-ThreeLeggedBonedog.mod", HoundTalk = "329-ThreeLeggedBonedog.mod";
    public const string Rum = "1015-gamedata.base", Grog = "42311-changes_otto.mod", Sake = "42310-changes_otto.mod", Hashish = "1230-gamedata.base";
    public const string RatSketch = "350-ThreeLeggedBonedog.mod", RatPlain = "351-ThreeLeggedBonedog.mod", RatFramed = "352-ThreeLeggedBonedog.mod", RatBoard = "353-ThreeLeggedBonedog.mod";

    // The furniture: copies of the game's own, 100 to 199.
    public const string PlankCounter = "100-ThreeLeggedBonedog.mod", ScrapCounter = "101-ThreeLeggedBonedog.mod", PolishedCounter = "102-ThreeLeggedBonedog.mod",
        Shelf = "103-ThreeLeggedBonedog.mod", Stool = "104-ThreeLeggedBonedog.mod", RoundTable = "105-ThreeLeggedBonedog.mod", SmallTable = "106-ThreeLeggedBonedog.mod",
        LongTable = "107-ThreeLeggedBonedog.mod", Bench = "108-ThreeLeggedBonedog.mod", Box = "109-ThreeLeggedBonedog.mod", Partition = "110-ThreeLeggedBonedog.mod",
        Barrel = "111-ThreeLeggedBonedog.mod", SmallBarrel = "112-ThreeLeggedBonedog.mod", BarrelRack = "113-ThreeLeggedBonedog.mod", BrokenBarrel = "114-ThreeLeggedBonedog.mod",
        BrokenChest = "115-ThreeLeggedBonedog.mod", BrokenCrate = "116-ThreeLeggedBonedog.mod", CeilingLamp = "117-ThreeLeggedBonedog.mod", GasLamp = "118-ThreeLeggedBonedog.mod",
        Fan = "119-ThreeLeggedBonedog.mod", LampPost = "120-ThreeLeggedBonedog.mod", Sign = "121-ThreeLeggedBonedog.mod", Stove = "122-ThreeLeggedBonedog.mod",
        WeaponBoard = "123-ThreeLeggedBonedog.mod", TopShelf = "124-ThreeLeggedBonedog.mod", Bed = "125-ThreeLeggedBonedog.mod", Chest = "126-ThreeLeggedBonedog.mod",
        Safe = "127-ThreeLeggedBonedog.mod", Cabinet = "128-ThreeLeggedBonedog.mod", Rug = "129-ThreeLeggedBonedog.mod";

    // Made of the mod's own pictures and the game's book.
    public const string Sketch = "140-ThreeLeggedBonedog.mod", PlainPortrait = "141-ThreeLeggedBonedog.mod", FramedPortrait = "142-ThreeLeggedBonedog.mod",
        Board = "143-ThreeLeggedBonedog.mod", Ledger = "144-ThreeLeggedBonedog.mod";

    /// <summary>
    /// The faction the barkeeps and the guests are of: nobody is at war with it.
    /// </summary>
    public const string Drifters = "51707-rebirth.mod";

    /// <summary>
    /// The dialogue codes (README "Numbers"): what the talk asks about the bar, and selling it.
    /// </summary>
    public const int ForSale = 5800, Pouring = 5801, Wrestles = 5802, HouseUp = 5803, Guarded = 5804, Unguarded = 5805, Replaced = 5806, Sold = 5800, Errand = 5807, Known = 5808, Minded = 5809, Told = 5801;

    const string Metal = "20-ThreeLeggedBonedog.mod", DogSheet = "21-ThreeLeggedBonedog.mod", BookCover = "22-ThreeLeggedBonedog.mod", Steel = "23-ThreeLeggedBonedog.mod", Talk = "200-ThreeLeggedBonedog.mod", KeeperTalk = "190-ThreeLeggedBonedog.mod", WrestlerTalk = "191-ThreeLeggedBonedog.mod";
    const string Models = @".\mods\ThreeLeggedBonedog\items\buildings\rr_", Texture = @".\data\buildings\Metal_Buildings\Metal_Wall-House_";

    public static void Edit(ModDataContext data)
    {
        // The game's own texture, from the player's copy of the game.
        var metal = data.Add(Metal, FcsRecordType.MaterialSpec, "The Three-Legged Bonedog metal");
        metal.Ints["material type"] = 0;
        (metal.Floats["specular mult"], metal.Floats["tile X"], metal.Floats["tile Y"], metal.Floats["scaffolding tex scale"]) = (1, 1, 1, 4);
        (metal.Filenames["texture map"], metal.Filenames["normal map"]) = (Texture + "DIF_HI.dds", Texture + "NML_HI.dds");

        Buildings(data);
        Furniture(data);
        Pictures(data);
        People(data);
        Dialogue(data);
        if (BarPlace.All.Contains(BarPlace.Rot)) Rot(data);
    }

    /// <summary>
    /// The bar outside Rot: its buildings, its owner and her words.
    /// </summary>
    internal static void Rot(ModDataContext data)
    {
        Swamp(data);

        // Older than she looks, as her silver hair is any Scorchlander's. A smuggler's coat and blade, and the game's level 50: Red Sabres pass close by.
        var sedge = Barkeep(data, Sedge, "Sedge", SedgeTalk, 100, ("18019-gamedata.base", 100, 0, 0));
        sedge.Bools["unique"] = true;
        foreach (string own in (string[])["stats", "weapons", "clothing"]) sedge.References.Remove(own);
        Ref(sedge, "stats", ("468-gamedata.base", 0, 100, 0));
        Ref(sedge, "weapons", ("475-gamedata.base", 1, 100, 0));
        Ref(sedge, "clothing", ("2165-gamedata.base", 1, 100, 0), ("1168-gamedata.base", 1, 100, 0), ("550-gamedata.base", 1, 100, 0), ("2306-clothes_v1.mod", 1, 100, 0), ("2185-gamedata.base", 1, 100, 0));
        Ref(sedge, "inventory", ("209-gamedata.base", 1, 100, 0));
        // As the game's own swamp bars: sake, fish, dried meat and a little hashish. The swamp's people don't deal in rum or grog.
        var shelf = data.Add(SwampShelf, FcsRecordType.VendorList, "The Drowned Rat's shelf");
        shelf.Ints["items count"] = Stock;
        Ref(shelf, "items", (Sake, 58, 0, 0), ("50518-Newwworld.mod", 14, 0, 0), ("42334-changes_otto.mod", 14, 0, 0), (Hashish, 14, 0, 0));
        Pours(Squad(data, SedgeSquad, "Sedge", Sedge, 0), SwampShelf);
        Pours(Squad(data, SwampKeeperSquad, "The Drowned Rat barkeep", Keeper, 0), SwampShelf);
        SedgeSays(data);

        // A Shek who walked out on the Stone Rats, armed like their Big Al. Red Sabres and Swamp Ninjas pass close by: better than the Hub's man.
        var plank = Barkeep(data, Plank, "Plank", PlankTalk, 0, ("5276-chareditor.mod", 100, 0, 0));
        Burly(data, plank, PlankStats, "The Drowned Rat's bouncer", 80, 62);
        Squad(data, PlankSquad, "The Drowned Rat bouncer", Plank, 0);
        PlankSays(data);

        // The lookout tower the game has in its swamps, not as large: it stands between the path and the deck's end.
        if (Copy(data, "50625-Newwworld.mod", WatchPost, "Watch post") is { } tower) tower.Floats["scale"] = 0.62f;
        if (Copy(data, "50627-Newwworld.mod", Walkboard, "Walkboard") is { } board) board.Floats["scale"] = 1;

        // One of the game's gunners for hire, who wait for work in Shark's bars: their clothes, and their aim with somewhat more of a body to it.
        var squint = Barkeep(data, Squint, "Squint", SquintTalk, 50, ("17-gamedata.quack", 100, 0, 0), ("18019-gamedata.base", 50, 0, 0));
        var aim = data.Add(SquintStats, FcsRecordType.Stats, "The Drowned Rat's lookout");
        foreach (var (stat, level) in data.Data.Find("53483-Dialogue.mod")?.ToFcsRecord().Floats ?? []) aim.Floats[stat] = level;
        foreach (string stat in (string[])["strength", "toughness2", "attack", "defence", "dexterity"]) aim.Floats[stat] = 30;
        // And a far better shot than those: the turret is all this one does.
        (aim.Floats["turrets"], aim.Floats["perception"], aim.Floats["dexterity"]) = (75, 65, 60);
        squint.References.Remove("stats");
        Ref(squint, "stats", (SquintStats, 0, 100, 0));
        Ref(squint, "inventory", ("209-gamedata.base", 1, 100, 0));
        if (data.Data.Find("53600-Dialogue.mod")?.ToFcsRecord().References.GetValueOrDefault("clothing") is { } worn) squint.References["clothing"] = worn;
        Squad(data, SquintSquad, "The Drowned Rat lookout", Squint, 0);
        SquintSays(data);
        Gangs(data);
    }

    /// <summary>
    /// The gangs' visitors, dressed and armed as the game's own but of the drifters' faction, so that nothing done to them starts a war; and the parcel.
    /// </summary>
    static void Gangs(ModDataContext data)
    {
        Copy(data, "5463-new_furniture_otto.mod", Parcel, "Parcel");

        FcsRecord Member(string id, string name, string like, string talk, params (string, int, int, int)[] races)
        {
            var r = Barkeep(data, id, name, talk, id is Loser or Dozer or StoneRat or StoneRatTwo ? 0 : 35, races);
            // As good as the gangs' own: the swamp is no walk.
            r.References.Remove("stats");
            Ref(r, "stats", ("468-gamedata.base", 0, 100, 0));
            foreach (string own in (string[])["weapons", "clothing"])
                if (data.Data.Find(like)?.ToFcsRecord().References.GetValueOrDefault(own) is { } theirs) r.References[own] = theirs;
            if (talk.Length == 0) r.References.Remove("dialogue");
            return r;
        }

        Member(Grayflayer, "Grayflayer", "48709-Dialogue.mod", GrayflayerTalk, ("17-gamedata.quack", 100, 0, 0), ("18019-gamedata.base", 100, 0, 0), ("5276-chareditor.mod", 100, 0, 0));
        Squad(data, GrayflayerSquad, "A Grayflayer", Grayflayer, 0);
        Member(Hound, "Hound", "48669-Dialogue.mod", HoundTalk, ("17-gamedata.quack", 100, 0, 0), ("18019-gamedata.base", 100, 0, 0));
        Squad(data, HoundSquad, "A Hound", Hound, 0);
        Member(ThirstyHound, "Hound", "48669-Dialogue.mod", "", ("17-gamedata.quack", 100, 0, 0), ("18019-gamedata.base", 100, 0, 0));
        var table = Squad(data, HoundTable, "A table of Hounds", Hound, 0);
        Ref(table, "squad", (ThirstyHound, 4, 0, 0));
        // Five, as they say, whatever the player's squad size setting is.
        table.Bools["dont multiply"] = true;
        // A Hive Prince, as the casinos' own dealers are.
        Member(Blackshifter, "Blackshifter", "48711-Dialogue.mod", BlackshifterTalk, ("5346-stick_people.mod", 100, 0, 0));
        Squad(data, BlackshifterSquad, "A Blackshifter", Blackshifter, 0);
        Member(Loser, "Grayflayer", "48709-Dialogue.mod", LoserTalk, ("17-gamedata.quack", 100, 0, 0), ("18019-gamedata.base", 100, 0, 0), ("5276-chareditor.mod", 100, 0, 0));
        Squad(data, LoserSquad, "A Grayflayer who likes cards", Loser, 0);
        var (gray, hound) = GangsSay(data);
        var shifter = CardsSay(data);
        Member(Runaway, "Drifter", "2205-gamedata.base", RunawayTalk, ("17-gamedata.quack", 100, 0, 0));
        Squad(data, RunawaySquad, "A drifter who is being looked for", Runaway, 0);
        Member(Twinblade, "Twinblade", "48715-Dialogue.mod", TwinbladeTalk, ("18019-gamedata.base", 100, 0, 0));
        Member(TwinbladeTwo, "Twinblade", "48715-Dialogue.mod", "", ("18019-gamedata.base", 100, 0, 0));
        Pack(TwinbladeSquad, "Twinblades", Twinblade, TwinbladeTwo, 2);
        (string, int, int, int)[] rats = [("17-gamedata.quack", 100, 0, 0), ("18019-gamedata.base", 100, 0, 0), ("5276-chareditor.mod", 100, 0, 0)];
        Member(StoneRat, "Stone Rat", "48710-Dialogue.mod", StoneRatTalk, rats);
        Member(StoneRatTwo, "Stone Rat", "48710-Dialogue.mod", "", rats);
        Pack(StoneRatSquad, "Stone Rats", StoneRat, StoneRatTwo, 1);
        var rat = TroubleSays(data);
        // Anybody: the two favours with a guest of the bunkhouse in them.
        Member(Sleeper, "Drifter", "2205-gamedata.base", SleeperTalk, ("17-gamedata.quack", 100, 0, 0), ("18019-gamedata.base", 100, 0, 0));
        Squad(data, SleeperSquad, "A drifter who wants a bed", Sleeper, 0);
        Member(Dozer, "Stone Rat", "48710-Dialogue.mod", DozerTalk, rats);
        Squad(data, DozerSquad, "A Stone Rat who is asleep", Dozer, 0);
        BedsSay(data, gray, shifter, rat, hound);

        void Pack(string id, string name, string leads, string follows, int many)
        {
            var pack = Squad(data, id, name, leads, 0);
            Ref(pack, "squad", (follows, many, 0, 0));
            pack.Bools["dont multiply"] = true;
        }
    }

    #region Buildings

    static void Buildings(ModDataContext data)
    {
        var dive = Building(data, Dive, "The Three-Legged Bonedog", 5, 92, 3, 45);
        Ref(dive, "parts", (Part(data, 30, "dive_base", below: -35), 0, 100, 0), (Part(data, 31, "dive_upper", floor: 1, above: true, flat: false), 0, 100, 0));
        Ref(dive, "interior", (Part(data, 32, "dive_int_floor"), 0, 0, 0), (Part(data, 33, "dive_int_walls", solid: false), 0, 0, 0));
        Ref(dive, "interior mask", (Part(data, 34, "dive_mask", mask: true), 0, 0, 0));
        Ref(dive, "doors", (Door(data, 35, 36, "dive_door"), 0, 0, 0));

        // The same shack again, for beds.
        var bunk = Building(data, Bunkhouse, "The Bunkhouse", 10, 92, 3, 45);
        foreach (var (list, parts) in dive.References) bunk.References[list] = [.. parts];

        var house = Building(data, House, "The Three-Legged Bonedog", 15, 150, 3, 45);
        Ref(house, "parts", (Part(data, 40, "house_base", below: -35), 0, 100, 0), (Part(data, 41, "house_mid", floor: 1, above: true), 0, 100, 0),
            (Part(data, 42, "house_roof", floor: 2, above: true), 0, 100, 0));
        Ref(house, "interior", (Part(data, 43, "house_int_f0_floor"), 0, 0, 0), (Part(data, 44, "house_int_f0_walls", solid: false), 0, 0, 0),
            (Part(data, 45, "house_stairs_0", stairs: true), 0, 0, 0), (Part(data, 46, "house_int_f1_floor", floor: 1), 0, 0, 0),
            (Part(data, 47, "house_int_f1_walls", floor: 1), 0, 0, 0), (Part(data, 48, "house_stairs_1", floor: 1, stairs: true), 0, 0, 0));
        Ref(house, "interior mask", (Part(data, 49, "house_mask", mask: true), 0, 0, 0));
        Ref(house, "doors", (Door(data, 50, 51, "house_door"), 0, 0, 0));

        var canopy = Building(data, CanopyRoof, "Canopy", 6, 110, 2, 35);
        Ref(canopy, "parts", (Part(data, 60, "canopy_base", below: -20, solid: false), 0, 100, 0), (Part(data, 61, "canopy_frame", above: true), 0, 100, 0),
            (Part(data, 62, "canopy_roof", above: true, flat: false), 0, 100, 0));
    }

    /// <summary>
    /// Building Variety's Swamp Bar and Swamp Inn, with the game's own camp textures.
    /// </summary>
    static void Swamp(ModDataContext data)
    {
        const string camps = @".\data\newland\Assets\Textures\Camps";
        Cloth(data, Boards, "The Drowned Rat boards", camps + "02_Diff.dds", camps + "02_NM.dds");
        Cloth(data, Plaster, "The Drowned Rat plaster", camps + "01_Diff.dds", camps + "01_NM.dds", 1);
        Cloth(data, SwampDoors, "The Drowned Rat doors", camps + " Doors_Diff.dds", camps + " Doors_NM.dds");

        var bar = Building(data, SwampBar, "The Drowned Rat", 15, 190, 3, 55);
        Ref(bar, "parts", (Part(data, 310, "swamp_bar_platform", below: -50, of: Boards), 0, 100, 0), (Part(data, 311, "swamp_bar_band", above: true, solid: false, of: Plaster), 0, 100, 0),
            (Part(data, 312, "swamp_bar_door_fixed", below: -10, foot: false, of: SwampDoors), 0, 100, 0), (Part(data, 313, "swamp_bar_walls", floor: 1, above: true, of: Plaster), 0, 100, 0),
            (Part(data, 314, "swamp_bar_roof", floor: 1, above: true, solid: false, of: Boards), 0, 100, 0));
        Ref(bar, "interior", (Part(data, 315, "swamp_bar_interior", solid: false, of: Plaster), 0, 0, 0), (Part(data, 316, "swamp_bar_interior_timber", solid: false, of: Boards), 0, 0, 0));
        Ref(bar, "interior mask", (Part(data, 317, "swamp_bar_mask", above: true, mask: true), 0, 0, 0));
        Ref(bar, "doors", (Door(data, 318, 319, "swamp_bar_door", SwampDoors), 0, 0, 0));

        var inn = Building(data, SwampInn, "The Drowned Rat", 25, 190, 3, 55);
        Ref(inn, "parts", (Part(data, 330, "swamp_inn_platform", below: -50, of: Boards), 0, 100, 0), (Part(data, 331, "swamp_inn_band", above: true, solid: false, of: Plaster), 0, 100, 0),
            (Part(data, 332, "swamp_inn_door_fixed", below: -10, foot: false, of: SwampDoors), 0, 100, 0), (Part(data, 333, "swamp_inn_walls", floor: 1, above: true, of: Plaster), 0, 100, 0),
            (Part(data, 334, "swamp_inn_upper_band", floor: 1, above: true, solid: false, of: Boards), 0, 100, 0), (Part(data, 335, "swamp_inn_upper", floor: 2, above: true, of: Boards), 0, 100, 0),
            (Part(data, 336, "swamp_inn_roof", floor: 2, above: true, solid: false, of: Boards), 0, 100, 0));
        Ref(inn, "interior", (Part(data, 337, "swamp_inn_int_ground", solid: false, of: Plaster), 0, 0, 0), (Part(data, 338, "swamp_inn_int_ground_timber", solid: false, of: Boards), 0, 0, 0),
            (Part(data, 339, "swamp_inn_stairs", stairs: true, of: Boards), 0, 0, 0), (Part(data, 340, "swamp_inn_int_upper", floor: 1, solid: false, of: Boards), 0, 0, 0));
        Ref(inn, "interior mask", (Part(data, 341, "swamp_inn_mask", above: true, mask: true), 0, 0, 0));
        Ref(inn, "doors", (Door(data, 342, 343, "swamp_inn_door", SwampDoors), 0, 0, 0));

        var bunk = Building(data, SwampBunkhouse, "The Bunkhouse", 15, 190, 3, 55);
        Ref(bunk, "parts", (Part(data, 380, "bunkhouse_platform", below: -50, of: Boards), 0, 100, 0), (Part(data, 381, "bunkhouse_band", above: true, solid: false, of: Plaster), 0, 100, 0),
            (Part(data, 382, "bunkhouse_walls", floor: 1, above: true, of: Boards), 0, 100, 0), (Part(data, 383, "bunkhouse_roof", floor: 1, above: true, solid: false, of: Boards), 0, 100, 0));
        Ref(bunk, "interior", (Part(data, 384, "bunkhouse_interior", solid: false, of: Plaster), 0, 0, 0), (Part(data, 385, "bunkhouse_interior_timber", solid: false, of: Boards), 0, 0, 0));
        Ref(bunk, "interior mask", (Part(data, 386, "bunkhouse_mask", above: true, mask: true), 0, 0, 0));
        Ref(bunk, "doors", (Door(data, 387, 388, "bunkhouse_door", SwampDoors), 0, 0, 0));
    }

    /// <summary>
    /// The bonedog's pictures, all on one sheet of the mod's own (tools/PortraitArt), and the ledger, which is the game's own book.
    /// </summary>
    static void Pictures(ModDataContext data)
    {
        Cloth(data, DogSheet, "Bonedog pictures", Models + "dog_d.dds", Models + "dog_n.dds");
        Cloth(data, BookCover, "Ledger cover", @".\data\items\materials\book01.dds", "");
        foreach (var (id, part, name, model) in new[] { (Sketch, 70, "Charcoal sketch", "sketch"), (PlainPortrait, 71, "The dog's portrait", "portrait"),
            (FramedPortrait, 72, "The dog's portrait", "framed"), (Board, 73, "Bar sign", "board") })
            Made(data, id, name, part, Models + "dog_" + model + ".mesh", DogSheet);
        Cloth(data, RatSheet, "Drowned rat pictures", Models + "rat_d.dds", Models + "rat_n.dds");
        foreach (var (id, part, name, model) in new[] { (RatSketch, 354, "Charcoal sketch", "sketch"), (RatPlain, 355, "The rat's portrait", "portrait"),
            (RatFramed, 356, "The rat's portrait", "framed"), (RatBoard, 357, "Bar sign", "board") })
            Made(data, id, name, part, Models + "dog_" + model + ".mesh", RatSheet);
        Cloth(data, Steel, "Old steel", @".\data\items\weapons\tex\04_HI.dds", @".\data\items\weapons\tex\04_n_HI.dds");
        foreach (var (id, part, name, model) in new[] { (Katana, 75, "A katana, wired to its board", "katana05"), (Chopper, 76, "A horse chopper, wired to its board", "sabre05"),
            (Sabre, 77, "A desert sabre, wired to its board", "sabre01"), (Cleaver, 78, "A flesh cleaver, wired to its board", "hacker07") })
            Made(data, id, name, part, $@".\data\items\weapons\mesh\{model}.mesh", Steel);
        Made(data, Ledger, "The ledger", 74, @".\data\items\meshes\Item_Book.mesh", BookCover);
    }

    static void Cloth(ModDataContext data, string id, string name, string picture, string normal, int kind = 0)
    {
        var r = data.Add(id, FcsRecordType.MaterialSpec, name);
        r.Ints["material type"] = kind;
        (r.Floats["specular mult"], r.Floats["tile X"], r.Floats["tile Y"], r.Floats["scaffolding tex scale"]) = (0.4f, 1, 1, 4);
        (r.Filenames["texture map"], r.Filenames["normal map"]) = (picture, normal);
    }

    /// <summary>
    /// A small thing with a model of its own, in the manner of the game's rug: nothing to use, and nobody bumps into it.
    /// </summary>
    static void Made(ModDataContext data, string id, string name, int part, string model, string material)
    {
        if (Copy(data, "50606-Newwworld.mod", id, name) is not { } r) return;

        r.Floats["scale"] = id == Ledger ? 1.4f : 1;
        string shape = $"{part}-ThreeLeggedBonedog.mod";
        var p = data.Add(shape, FcsRecordType.BuildingPart, name);
        (p.Ints["material match chance"], p.Ints["rotation axis"], p.Floats["density"]) = (100, 1, 1);
        (p.Filenames["phs or mesh"], p.Filenames["xml collision"]) = (model, "");
        Ref(p, "material", (material, 0, 0, 0));
        r.References.Remove("parts");
        Ref(r, "parts", (shape, 0, 100, 0));
    }

    /// <summary>
    /// One of Building Variety's buildings. It costs no materials (the ledger takes cats) and founds no town, so it may stand near The Hub.
    /// </summary>
    static FcsRecord Building(ModDataContext data, string id, string name, int work, float height, int pathMode, float tolerance)
    {
        var r = data.Add(id, FcsRecordType.Building, name);
        r.Bools["creates player town"] = false;
        (r.Ints["build materials"], r.Ints["path mode"], r.Ints["desirability"]) = (work, pathMode, 40);
        (r.Ints["exterior material"], r.Ints["interior material"], r.Ints["interior ambience"], r.Ints["select sound"]) = (4, 4, 1, 6);
        (r.Ints["door type"], r.Ints["door axis"], r.Ints["node type"], r.Ints["max operators"]) = (1, 2, 1, -1);
        (r.Floats["building height"], r.Floats["vertical position tolerance"], r.Floats["max slope"]) = (height, tolerance, 25);
        (r.Floats["scale"], r.Floats["build speed mult"], r.Floats["output rate"], r.Floats["stackable bonus mult"]) = (1, 1, 1, 1);
        (r.Floats["hardness"], r.Floats["interior integrity"], r.Floats["door move dist"], r.Floats["door move speed"]) = (30, 70, 40, 1);
        r.Strings["building category"] = "BUILDINGS";
        return r;
    }

    static string Part(ModDataContext data, int number, string model, int floor = 0, float? below = null, bool above = false, bool flat = true,
        bool solid = true, bool stairs = false, bool door = false, bool mask = false, bool foot = true, string of = Metal)
    {
        string id = $"{number}-ThreeLeggedBonedog.mod";
        var r = data.Add(id, FcsRecordType.BuildingPart, "The Three-Legged Bonedog " + model);
        (r.Bools["affects footprint"], r.Bools["above ground"], r.Bools["is unwalkable roof"]) = (foot && below is not null, above, !flat);
        (r.Bools["is stairs"], r.Bools["is door"]) = (stairs, door);
        (r.Ints["building floor"], r.Ints["ground type"], r.Ints["material match chance"], r.Ints["rotation axis"]) = (floor, 0, 100, 1);
        (r.Floats["density"], r.Floats["footprint vertical"]) = (1, below ?? 0);
        (r.Filenames["phs or mesh"], r.Filenames["xml collision"]) = (Models + model + ".mesh", mask ? Models + model + "_trigger.xml" : solid ? Models + model + "_col.xml" : "");
        if (!mask) Ref(r, "material", (of, 0, 0, 0));
        return id;
    }

    static string Door(ModDataContext data, int number, int part, string model, string of = Metal)
    {
        string id = $"{number}-ThreeLeggedBonedog.mod";
        var r = Building(data, id, "The Three-Legged Bonedog door", 10, 100, 2, 20);
        (r.Ints["door axis"], r.Ints["power output"], r.Ints["interior ambience"], r.Ints["desirability"]) = (0, -1, 0, 0);
        (r.Floats["door move dist"], r.Floats["interior integrity"], r.Floats["max slope"]) = (26, 100, 45);
        r.Strings["building category"] = "DOORS";
        Ref(r, "parts", (Part(data, part, model, above: true, door: true, of: of), 0, 100, 0));
        return id;
    }

    #endregion

    #region Furniture

    static void Furniture(ModDataContext data)
    {
        if (data.Data.Find("14497-gamedata.base")?.ToFcsRecord() is { } sitting)
        {
            (sitting.StringId, sitting.Name, sitting.Flags) = (Sitting, "The Three-Legged Bonedog: a seat", 0);
            sitting.Ints["flags"] = 0;
            data.Apply(sitting);
        }

        Copy(data, "892-gamedata.base", PlankCounter, "Plank counter");
        Copy(data, "668-gamedata.base", ScrapCounter, "Scrap counter");
        Copy(data, "3469-otto.mod", PolishedCounter, "Bar counter");
        Copy(data, "3470-otto.mod", Shelf, "Bar shelf");
        Copy(data, "3468-otto.mod", Stool, "Stool");
        Copy(data, "52213-Newwworld.mod", RoundTable, "Table");
        Copy(data, "3471-otto.mod", SmallTable, "Small table");
        Copy(data, "3472-otto.mod", LongTable, "Table");
        Copy(data, "3461-otto.mod", Bench, "Bench");
        Copy(data, "16858-nodes_otto1.mod", Box, "Seat");
        Copy(data, "5431-new_furniture_otto.mod", Partition, "Booth wall");
        Copy(data, "5351-furniture_otto.mod", Barrel, "Barrel");
        Copy(data, "5355-furniture_otto.mod", SmallBarrel, "Small barrel");
        Copy(data, "5353-furniture_otto.mod", BarrelRack, "Barrels");
        Copy(data, "56056-Newwworld.mod", BrokenBarrel, "Broken barrel");
        Copy(data, "56064-Newwworld.mod", BrokenChest, "Broken chest");
        Copy(data, "56040-Newwworld.mod", BrokenCrate, "Broken crate");
        Copy(data, "5418-lights_otto.mod", CeilingLamp, "Lamp");
        Copy(data, "46979-Newwworld.mod", GasLamp, "Gas lamp");
        Copy(data, "45551-changes_otto.mod", Fan, "Ceiling fan");
        Copy(data, "5348-lights_otto.mod", LampPost, "Lamp post");
        Copy(data, "46996-Newwworld.mod", Sign, "Bar sign");
        Copy(data, "3441-otto.mod", SleepSign, "Bunkhouse sign");
        Copy(data, "1944-gamedata.base", Stove, "Stove");
        Copy(data, "5356-furniture_otto.mod", WeaponBoard, "Weapon board", holds: true);
        Copy(data, "5360-furniture_otto.mod", TopShelf, "Top shelf");
        Copy(data, "3460-otto.mod", Bed, "Bed");
        Copy(data, "3466-otto.mod", Chest, "Chest", holds: true);
        Copy(data, "3464-otto.mod", Safe, "Safe", holds: true);
        Copy(data, "50606-Newwworld.mod", Rug, "Rug");
        Copy(data, "2881-gamedata.base", MountedCrossbow, "Mounted crossbow");
        Copy(data, "2887-gamedata.base", BetterCrossbow, "Better mounted crossbow");

        // The game has no cabinet for just anything: the weapon cabinet's shape with the chest's insides.
        if (Copy(data, "3466-otto.mod", Cabinet, "Cabinet", holds: true) is { } cabinet && data.Data.Find("3462-otto.mod")?.ToFcsRecord() is { } shape)
        {
            cabinet.References["parts"] = shape.References["parts"];
            (cabinet.Ints["storage size width"], cabinet.Ints["storage size height"]) = (14, 20);
        }
    }

    /// <summary>
    /// The game's record <paramref name="from"/> as one of the bar's: it founds no town, costs no materials and needs no generator. Only what
    /// <paramref name="holds"/> things for the player has an inventory, so nothing is lost when the ledger swaps the rest. Null when the game's record is gone.
    /// </summary>
    static FcsRecord? Copy(ModDataContext data, string from, string id, string name, bool holds = false)
    {
        if (data.Data.Find(from)?.ToFcsRecord() is not { } copy)
        {
            data.LogError($"the game has no {from}: the bar does without its {name}");
            return null;
        }

        (copy.StringId, copy.Name, copy.Flags) = (id, name, 0);
        copy.Bools["creates player town"] = false;
        copy.Ints["power output"] = 0;
        copy.References.Remove("construction");
        copy.References.Remove("upgrades to");
        if (!holds)
        {
            copy.Bools["has inventory"] = false;
            // A counter or a barrel is there to be looked at: as a shop's or a store's it would ask for a keeper or goods.
            if (id is PolishedCounter or BarrelRack) copy.References.Remove("functionality");
            // The game turns a guest to the nearest table; ours look the way the seat stands, so that a stool at the counter faces the counter.
            if (id is Stool or Bench or Box)
            {
                copy.References.Remove("functionality");
                Ref(copy, "functionality", (Sitting, 0, 0, 0));
            }
        }

        data.Apply(copy);
        return copy;
    }

    #endregion

    #region People

    static void People(ModDataContext data)
    {
        // Nothing to do but look after each other: the mod says where they stand and sit.
        var stand = data.Add(StandAbout, FcsRecordType.AiPackage, "The Three-Legged Bonedog: stand about");
        (stand.Ints["signal func"], stand.Ints["unloaded func"]) = (0, 4);
        foreach (string goals in (string[])["Leader AI Goals", "Squad AI Goals"])
            Ref(stand, goals, ("2825-gamedata.base", 0, 24, 0), ("62008-rebirth.mod", 0, 24, 0));

        // Behind the counter: rum, grog and dried meat, restocked daily. A third of what the game's own bars keep; the House doubles it and adds to it.
        var bottles = data.Add(Bottles, FcsRecordType.VendorList, "The Three-Legged Bonedog's bottles");
        bottles.Ints["items count"] = Stock;
        Ref(bottles, "items", ("1015-gamedata.base", 25, 0, 0), ("42311-changes_otto.mod", 35, 0, 0), ("42334-changes_otto.mod", 40, 0, 0));

        var halen = Barkeep(data, Halen, "Halen", Talk, 0, ("17-gamedata.quack", 100, 0, 0));
        // Not "named": that has the game pick a name of its own.
        halen.Bools["unique"] = true;
        Pours(Squad(data, HalenSquad, "Halen", Halen, 0));
        // Whoever is hired after him: a Greenlander or a Scorchlander, named by the mod.
        Barkeep(data, Keeper, "Barkeep", KeeperTalk, 50, ("17-gamedata.quack", 60, 0, 0), ("18019-gamedata.base", 40, 0, 0));
        Pours(Squad(data, KeeperSquad, "The Three-Legged Bonedog barkeep", Keeper, 0));

        // The game's own drifter, voice and all.
        if (data.Data.Find("2205-gamedata.base")?.ToFcsRecord() is { } guest)
        {
            (guest.StringId, guest.Name, guest.Flags) = (Guest, "Drifter", 0);
            guest.Ints["bounty chance"] = 0;
            foreach (string kept in (string[])["shopping", "backpack", "crossbows"]) guest.References.Remove(kept);
            guest.References.Remove("faction");
            Ref(guest, "faction", (Drifters, 0, 0, 0));
            data.Apply(guest);
        }
        else data.LogError("the game has no 2205-gamedata.base: the bar gets no guests");
        // The game's own card dealer, with his own talk and game: PZA's Minigames knows them by this record and opens its table for it.
        Squad(data, DealerSquad, "The Three-Legged Bonedog card dealer", Dealer, 0);

        // A Shek of our own, a man as the matches' own words have him, whom PZA's Minigames plays arm wrestling with once told to (Minigames.Host). Dressed like the game's own Shek warriors, arms bare.
        var wrestler = data.Add(Wrestler, FcsRecordType.Character, "Arm Wrestler");
        (wrestler.Ints["NPC class"], wrestler.Ints["armour grade"], wrestler.Ints["money max"], wrestler.Ints["stats randomise"], wrestler.Ints["female chance"]) = (9, 1, 200, 5, 0);
        wrestler.Floats["faction importance"] = 0.05f;
        Ref(wrestler, "stats", ("467-gamedata.base", 0, 100, 0));
        Ref(wrestler, "weapons", ("52295-rebirth.mod", 1, 100, 0));
        Ref(wrestler, "weapon level", ("1057-gamedata.base", 0, 100, 0));
        Ref(wrestler, "faction", (Drifters, 0, 0, 0));
        Ref(wrestler, "race", ("5276-chareditor.mod", 100, 0, 0));
        Ref(wrestler, "clothing", ("2326-gamedata.base", 1, 100, 0), ("2150-gamedata.base", 1, 100, 0), ("556-gamedata.base", 1, 100, 0));
        Ref(wrestler, "dialogue", (WrestlerTalk, 0, 0, 0));
        Squad(data, WrestlerSquad, "The Three-Legged Bonedog arm wrestler", Wrestler, 0);
        Squad(data, GuestSquad, "The Three-Legged Bonedog guests", Guest, 2);

        // The bouncer, a man as he is spoken of. Not "unique": the game never makes one of those again once dead, and the next is Big Gristle too.
        var bouncer = Barkeep(data, Bouncer, "Big Gristle", BouncerTalk, 0, ("17-gamedata.quack", 100, 0, 0));
        // A match for a garru or a few hungry bandits, not for a raid.
        Burly(data, bouncer, BouncerStats, "The Three-Legged Bonedog's bouncer", 75, 56);
        // Our own body for him, large and unlovely. "race" above still has the last word on what he is.
        bouncer.Filenames["body"] = @".\mods\ThreeLeggedBonedog\items\bodies\gristle.bod2";
        Squad(data, BouncerSquad, "The Three-Legged Bonedog bouncer", Bouncer, 0);
    }

    /// <summary>
    /// Makes a bouncer of <paramref name="who"/>: the game's level 50, but stronger and harder to put down.
    /// </summary>
    static void Burly(ModDataContext data, FcsRecord who, string id, string name, float body, float fight)
    {
        var burly = data.Add(id, FcsRecordType.Stats, name);
        foreach (var (stat, level) in data.Data.Find("468-gamedata.base")?.ToFcsRecord().Floats ?? []) burly.Floats[stat] = level;
        (burly.Floats["strength"], burly.Floats["toughness2"], burly.Floats["attack"], burly.Floats["defence"]) = (body, body, fight, fight);
        who.References.Remove("stats");
        who.References.Remove("weapons");
        Ref(who, "stats", (id, 0, 100, 0));
        // A plank, for swinging at several at once, and a first aid kit for afterwards.
        Ref(who, "weapons", ("902-gamedata.base", 1, 100, 0));
        Ref(who, "inventory", ("209-gamedata.base", 1, 100, 0));
    }

    static FcsRecord Barkeep(ModDataContext data, string id, string name, string talk, int women, params (string, int, int, int)[] races)
    {
        var r = data.Add(id, FcsRecordType.Character, name);
        (r.Ints["NPC class"], r.Ints["armour grade"], r.Ints["money max"], r.Ints["stats randomise"], r.Ints["female chance"]) = (9, 1, 200, 5, women);
        r.Floats["faction importance"] = 0.05f;
        // Alone outside the Hub's walls he has to see a few hungry bandits off: the game's level 30 and the waystation barman's kind of gear, with a club.
        Ref(r, "stats", ("467-gamedata.base", 0, 100, 0));
        Ref(r, "weapons", ("52295-rebirth.mod", 1, 100, 0));
        Ref(r, "weapon level", ("1057-gamedata.base", 0, 100, 0));
        Ref(r, "faction", (Drifters, 0, 0, 0));
        Ref(r, "race", races);
        Ref(r, "clothing", ("2283-gamedata.base", 1, 100, 0), ("2305-clothes_v1.mod", 1, 100, 0), ("2306-clothes_v1.mod", 1, 100, 0));
        Ref(r, "dialogue", (talk, 0, 0, 0));
        return r;
    }

    const int Stock = 24;

    /// <summary>
    /// What the House sells each day besides: sake and ration packs, or gohan and thinfish in the swamp.
    /// </summary>
    public static readonly (string Item, int Count)[] HouseGoods = [("42310-changes_otto.mod", 10), ("42337-changes_otto.mod", 4)], InnGoods = [("43957-rebirth.mod", 8), ("50517-Newwworld.mod", 4)];

    /// <summary>
    /// Makes the squad a trader's, on the terms of the game's own bars.
    /// </summary>
    static void Pours(FcsRecord squad, string shelf = Bottles)
    {
        squad.Bools["is trader"] = true;
        squad.Ints["vendors fill total amount"] = Stock;
        (squad.Floats["vendors refresh time"], squad.Floats["buy mult"]) = (24, 1);
        Ref(squad, "vendors", (shelf, 100, 0, 0));
    }

    static FcsRecord Squad(ModDataContext data, string id, string name, string who, int more)
    {
        var r = data.Add(id, FcsRecordType.SquadTemplate, name);
        r.Ints["force speed"] = 3;
        Ref(r, "leader", (who, 1, 0, 0));
        if (more > 0) Ref(r, "squad", (who, more, 0, 0));
        Ref(r, "AI packages", (StandAbout, 0, 0, 0));
        Ref(r, "faction", (Drifters, 0, 100, 0));
        return r;
    }

    #endregion

    #region The barkeeps' words

    /// <summary>
    /// The game's own money condition, and how it compares.
    /// </summary>
    const int Money = 2, Less = 1, AtLeast = 2;

    /// <summary>
    /// The game's own effect that opens the trade window.
    /// </summary>
    const int Trade = 1;

    /// <summary>
    /// The effect of PZA's Minigames that opens the arm wrestling table of whoever is talked to (its BarGamesApi, version 4).
    /// </summary>
    const int LockArms = 1002;

    /// <summary>
    /// Writes lines, numbering them from <paramref name="next"/> on. The numbers are in players' saves: new lines go after the rest.
    /// </summary>
    sealed class Script(ModDataContext data, int next)
    {
        string Id() => $"{next++}-ThreeLeggedBonedog.mod";

        // Conditions: code, value, compare by.
        public string Line(bool player, string text, (int Code, int Value, int By)[] conditions, int does, float chance = 100, params string[] then) =>
            Line(player, text, conditions, (does, does == Sold ? 1 : 0), chance, then);

        public string Line(bool player, string text, (int Code, int Value, int By)[] conditions, (int Code, int Value) does, float chance = 100, params string[] then)
        {
            var r = data.Add(Id(), FcsRecordType.DialogueLine, "DIALOGUE_LINE");
            Always(r);
            r.Floats["chance temporary"] = chance;
            r.Ints["speaker"] = player ? 1 : 0;
            r.Strings["text0"] = text;
            foreach (var (code, value, by) in conditions)
            {
                var a = data.Add(Id(), FcsRecordType.DialogAction, "DIALOG_ACTION");
                (a.Ints["condition name"], a.Ints["compare by"], a.Ints["who"], a.Ints["tag"]) = (code, by, 1, -1);
                Ref(r, "conditions", (a.StringId, value, 0, 0));
            }
            if (does.Code != 0)
            {
                var a = data.Add(Id(), FcsRecordType.DialogAction, "DIALOG_ACTION");
                a.Ints["action name"] = does.Code;
                Ref(r, "effects", (a.StringId, does.Value, 0, 0));
            }
            Ref(r, "lines", [.. then.Select(t => (t, 100, 0, 0))]);
            return r.StringId;
        }
    }

    /// <summary>
    /// The Hub's barkeeps, the arm wrestler and the bouncer: numbers 200 to 299.
    /// </summary>
    static void Dialogue(ModDataContext data)
    {
        var script = new Script(data, 201);
        string Line(bool player, string text, (int Code, int Value, int By)[] conditions, int does, float chance = 100, params string[] then) =>
            script.Line(player, text, conditions, does, chance, then);

        var talk = data.Add(Talk, FcsRecordType.Dialogue, "Halen talk");
        talk.Bools["monologue"] = true;
        Always(talk);

        // Only while the bar is open.
        string wares = Line(true, "What have you got?", [(Pouring, 1, 0)], Trade);
        string nothing = Line(true, "Nothing for me.", [(Pouring, 1, 0)], 0);

        string yes = Line(true, "Twenty-five hundred. Done.", [(Money, BarState.WreckPrice, AtLeast)], 0, 100,
            Line(false, "Then she's yours, God help you. Mind the third step. There isn't one.", [], Sold));
        string poor = Line(true, "I haven't got that kind of money.", [(Money, BarState.WreckPrice, Less)], 0, 100,
            Line(false, "No. Well. I'll be here. So will she.", [], 0));
        string no = Line(true, "Not today.", [], 0);
        string offer = Line(false, "Built it myself, back when the Hub had folk enough for two bars. Knees are gone, roof's gone, and I'm not far behind. " +
            "Give me twenty-five hundred and it's yours. I'll even pour, if you'll have me.", [(ForSale, 1, 0)], 0, 100, yes, poor, no);
        string after = Line(false, "She's yours now. I only pour.", [(ForSale, 0, 0)], 0, 100, wares, nothing);
        string dog = Line(false, "The dog? Had all four when I opened. Don't ask what was on the menu that week.", [(ForSale, 0, 0)], 0, 100, wares, nothing);
        Ref(talk, "lines", (offer, 100, 0, 0), (dog, 100, 0, 0), (after, 100, 0, 0));

        // The game says one of the lines that pass, all as likely; one with more conditions than the rest goes before them.
        var hired = data.Add(KeeperTalk, FcsRecordType.Dialogue, "Barkeep talk");
        hired.Bools["monologue"] = true;
        Always(hired);
        Ref(hired, "lines",
            (Line(false, "I heard what happened to the last one. No, don't tell me. I'd rather not know.", [], 0, 100, wares, nothing), 100, 0, 0),
            (Line(false, "There's drink, and there's what's left of the drink. What'll it be?", [], 0, 100, wares, nothing), 100, 0, 0),
            (Line(false, "I pour, they drink, nobody asks. Suits me.", [], 0, 100, wares, nothing), 100, 0, 0));

        // Without PZA's Minigames there is nobody to run the match.
        var strong = data.Add(WrestlerTalk, FcsRecordType.Dialogue, "Arm wrestler talk");
        strong.Bools["monologue"] = true;
        Always(strong);
        string arm = Line(true, "Lock arms.", [], LockArms);
        string keep = Line(true, "I need this arm.", [], 0, 100, Line(false, "Then drink with it.", [], 0));
        Ref(strong, "lines",
            (Line(false, "My people settle things with steel. This is cheaper, and you can come back tomorrow.", [(Wrestles, 1, 0)], 0, 100, arm, keep), 100, 0, 0),
            (Line(false, "The last one said it was the table's fault. We changed the table. Sit.", [(Wrestles, 1, 0)], 0, 100, arm, keep), 100, 0, 0),
            (Line(false, "Elbow down, hand up, cats on the table.", [(Wrestles, 1, 0)], 0, 100, arm, keep), 100, 0, 0),
            (Line(false, "No matches today. Today I drink.", [(Wrestles, 0, 0)], 0), 100, 0, 0));

        // New lines go last: the ids above are in players' saves.
        var rude = data.Add(BouncerTalk, FcsRecordType.Dialogue, "Bouncer talk");
        rude.Bools["monologue"] = true;
        Always(rude);
        Ref(rude, "lines",
            (Line(false, "Big Gristle. No, there isn't a small one.", [], 0), 100, 0, 0),
            (Line(false, "I ate something out the back. Hope it wasn't yours.", [], 0), 100, 0, 0),
            (Line(false, "You own this place? Thought you were the cleaner.", [], 0), 100, 0, 0),
            (Line(false, "No fighting inside. Outside, ask me first.", [], 0), 100, 0, 0),
            (Line(false, "Halen says I'm good for business. Halen says it from over there.", [], 0), 100, 0, 0),
            (Line(false, "A garru looked at me funny once. Once.", [], 0), 100, 0, 0),
            (Line(false, "You're standing in my shade.", [], 0), 100, 0, 0),
            // More conditions than the rest: always said when its chance comes up.
            (Line(false, "Never met the last one. Heard he was handsome.", [(Replaced, 1, 0)], 0, 15), 100, 0, 0));

        // Halen's, one condition each like his older two, so that all are as likely.
        Ref(talk, "lines",
            (Line(false, "Quiet today. I like it quiet. You won't, it's your money.", [(ForSale, 0, 0)], 0, 100, wares, nothing), 100, 0, 0),
            (Line(false, "I had a stool once that lasted nine years. Buried it out back.", [(ForSale, 0, 0)], 0, 100, wares, nothing), 100, 0, 0),
            (Line(false, "Somebody asked for water yesterday. We had a good laugh.", [(ForSale, 0, 0)], 0, 100, wares, nothing), 100, 0, 0),
            (Line(false, "Stairs. In my day you fell off the roof the honest way.", [(HouseUp, 1, 0)], 0, 100, wares, nothing), 100, 0, 0),
            (Line(false, "He's eaten the dried meat again. I've stopped counting. He hasn't.", [(Guarded, 1, 0)], 0, 100, wares, nothing), 100, 0, 0),
            (Line(false, "Shame about the big lad. There's meat on the shelf again, though.", [(Unguarded, 1, 0)], 0, 100, wares, nothing), 100, 0, 0));
    }

    /// <summary>
    /// Sedge's words: numbers 400 on. A Scorchlander speaks her mind.
    /// </summary>
    static void SedgeSays(ModDataContext data)
    {
        var script = new Script(data, 400);
        var talk = data.Add(SedgeTalk, FcsRecordType.Dialogue, "Sedge talk");
        talk.Bools["monologue"] = true;
        Always(talk);

        string wares = script.Line(true, "What have you got?", [(Pouring, 1, 0)], Trade), nothing = script.Line(true, "Nothing for me.", [(Pouring, 1, 0)], 0);
        int price = BarPlace.Rot.Prices.Wreck;
        string yes = script.Line(true, "Four thousand. Done.", [(Money, price, AtLeast)], 0, 100,
            script.Line(false, "Then it's yours, and so are they. Don't lean on the rail.", [], Sold));
        string poor = script.Line(true, "I haven't got that kind of money.", [(Money, price, Less)], 0, 100, script.Line(false, "Nor have I. That's rather why I'm selling.", [], 0));
        string no = script.Line(true, "Not today.", [], 0, 100, script.Line(false, "Suit yourself. It'll only sink a little.", [], 0));
        string gangs = script.Line(true, "Which gangs?", [], 0, 100,
            script.Line(false, "Hounds, Blackshifters, Grayflayers, Stone Rats, Twinblades. Rot is the Hounds', so mind your manners up that way. The rest you'll meet.", [], 0, 100, yes, poor, no));
        Ref(talk, "lines", (script.Line(false, "Five gangs in this swamp, and every one wants a slice of my bar. I can pour or I can do the sums, not both. " +
            "Four thousand and the sums are yours. I'll stay on and pour.", [(ForSale, 1, 0)], 0, 100, yes, poor, gangs, no), 100, 0, 0));

        // One condition each, so that all are as likely.
        void Says(string line, int when = ForSale, int value = 0) => Ref(talk, "lines", (script.Line(false, line, [(when, value, 0)], 0, 100, wares, nothing), 100, 0, 0));
        Says("Your bar, your problem. What'll it be?");
        Says("I ran hashish into the Empire for years. Got out with most of my fingers and none of the money.");
        Says("I can't tell a lie to save my life. Dreadful thing, in a smuggler.");
        Says("The Stone Rats think the name's about them. It wasn't. It is now.");
        Says("A raptor came up the steps last night. Better manners than most.");
        Says("Red coats on the path? Shut the door. They never pay.");
        Says("A whole floor on top, and it still hasn't sunk. That's a hundred cats I owe somebody.", HouseUp, 1);
        Says("I told him to watch the door. He's watched it all day. I don't think he's blinked.", Guarded, 1);
        Says("Shame about the lad. He'd have made somebody a lovely shelf.", Unguarded, 1);
        Says("There's hashish behind the counter. Nobody minds, down here. Take it into the Empire and you'll be counting your fingers as well.");
        Says("It's sake. Ask for rum and they'll all know you're not from here.");
    }

    /// <summary>
    /// Plank's words: numbers 500 on. Every Stone Rat in the game is dim, and a Shek is ashamed of having run.
    /// </summary>
    static void PlankSays(ModDataContext data)
    {
        var script = new Script(data, 500);
        var talk = data.Add(PlankTalk, FcsRecordType.Dialogue, "Plank talk");
        talk.Bools["monologue"] = true;
        Always(talk);
        foreach (string line in (string[])[
            "Plank. No, that's me. This is also a plank.",
            "I'm not scared of the Hounds. I just like it where they aren't.",
            "Boss said stand here. So I'm standing here. It's going well.",
            "I was a Stone Rat. Then I went for a walk. Still on it, really.",
            "Shek don't run. I walked. Quickly.",
            "The Rats won't come here. Too near the Hounds. Hang on. I'm here.",
            "Cats are all right. Hashish is better. You can't smoke cats. I tried.",
            "Big Al's got a plank as well. He says mine's the stupid one."])
            Ref(talk, "lines", (script.Line(false, line, [], 0), 100, 0, 0));
        // More conditions than the rest: always said when its chance comes up.
        Ref(talk, "lines", (script.Line(false, "The last one was called Plank and all. Small swamp.", [(Replaced, 1, 0)], 0, 15), 100, 0, 0));
    }

    /// <summary>
    /// The lookout's words: numbers 900 on.
    /// </summary>
    static void SquintSays(ModDataContext data)
    {
        var script = new Script(data, 900);
        var talk = data.Add(SquintTalk, FcsRecordType.Dialogue, "Squint talk");
        talk.Bools["monologue"] = true;
        Always(talk);
        foreach (string line in (string[])[
            "Squint. Both eyes work. I only need the one.",
            "Sat in a bar in Shark for a month, waiting on work. Now I stand outside one. Moving up.",
            "Spiders are easy. They come straight at you. It's the ones who stop and think I don't like.",
            "If I shout, get down. If I don't shout, get down faster."])
            Ref(talk, "lines", (script.Line(false, line, [], 0), 100, 0, 0));
    }

    /// <summary>
    /// The Blackshifter who wants the card table, and the Grayflayer who loses at it: numbers 700 on.
    /// </summary>
    static FcsRecord CardsSay(ModDataContext data)
    {
        var script = new Script(data, 700);
        string Them(string text, params string[] then) => script.Line(false, text, [], 0, 100, then);
        string You(string text, Reply does, string answer, params (int, int, int)[] when) => script.Line(true, text, when, (Told, (int)does), 100, Them(answer));
        void Opens(FcsRecord talk, Errand when, string text, params string[] then) => Ref(talk, "lines", (script.Line(false, text, [(Errand, (int)when, 0)], 0, 100, then), 100, 0, 0));

        var shifter = data.Add(BlackshifterTalk, FcsRecordType.Dialogue, "Blackshifter talk");
        shifter.Bools["monologue"] = true;
        Always(shifter);
        string yes = You("Scratch away.", Reply.Yes, "You won't notice a thing. Neither will they.");
        string no = You("Not in my bar.", Reply.No, "An honest game, then. I've seen one of those. Nobody enjoyed it.");
        string honest = script.Line(true, "Is that honest?", [], 0, 100, Them("The cards are very honest. They say whatever we tell them.", yes, no));
        Opens(shifter, Bar.Errand.Cards, "Your dealer's one of ours. Did he say? Tonight I'd like to stand behind your guests and scratch my nose. He'll know what it means. The house gets a cut.", yes, no, honest);
        Opens(shifter, Bar.Errand.Game, "Not now. He's about to have a good idea.");
        Opens(shifter, Bar.Errand.Sore, "He lost. It happens. It's been happening all night.");
        Opens(shifter, Bar.Errand.Going, "Big Darkbrow sends his regards. He keeps count of them.");

        var loser = data.Add(LoserTalk, FcsRecordType.Dialogue, "Grayflayer at cards talk");
        loser.Bools["monologue"] = true;
        Always(loser);
        Opens(loser, Bar.Errand.Game, "Not now. I'm about to win.");
        Opens(loser, Bar.Errand.Sore, $"I've been robbed. I know what it looks like, I do it for a living. {FavourBook.Loss} cats, and that hiver's been scratching his nose all night.",
            You($"Here's your {FavourBook.Loss} cats.", Reply.Refund, "Fair enough. I'll say it's a fair house. I'll leave out the table.", (Money, FavourBook.Loss, AtLeast)),
            You("A game's a game.", Reply.Shrug, "So it is. We've a few of our own."),
            You("The hiver goes. Now.", Reply.Expel, "You heard. Out. And mind your nose on the door."));
        Opens(loser, Bar.Errand.Going, "I'm off. I've nothing left to stay with.");
        return shifter;
    }

    /// <summary>
    /// The drifter who is being looked for, the Twinblades who look, and the Stone Rats: numbers 800 on.
    /// </summary>
    static FcsRecord TroubleSays(ModDataContext data)
    {
        var script = new Script(data, 800);
        string Them(string text, params string[] then) => script.Line(false, text, [], 0, 100, then);
        string You(string text, Reply does, string answer, params (int, int, int)[] when) => script.Line(true, text, when, (Told, (int)does), 100, Them(answer));
        void Opens(FcsRecord talk, Errand when, string text, params string[] then) => Ref(talk, "lines", (script.Line(false, text, [(Errand, (int)when, 0)], 0, 100, then), 100, 0, 0));
        FcsRecord Talk(string id, string name)
        {
            var talk = data.Add(id, FcsRecordType.Dialogue, name);
            talk.Bools["monologue"] = true;
            Always(talk);
            return talk;
        }

        var drifter = Talk(RunawayTalk, "Runaway talk");
        string sit = You("Sit down. Look poor.", Reply.Yes, "I'll sit with the others. Nobody looks twice at a drifter. Most nights that's the trouble with being one.");
        string no = You("Not here.", Reply.No, "I'll try Rot, then. Nobody looks for anyone in Rot. They just find them.");
        string why = script.Line(true, "What do they want with you?", [], 0, 100, Them("Ransom, first. It turns out nobody's paying. I'd have thought somebody would. So now it's the kidneys.", sit, no));
        Opens(drifter, Bar.Errand.Hide, "I need somewhere to sit tonight. The Twinblades want my kidneys, and I'm using both.", sit, no, why);
        Opens(drifter, Bar.Errand.Hidden, "Don't look at me. Look at your drink.");
        Opens(drifter, Bar.Errand.Hunt, "I'm not here. Please go and talk to somebody who is.");
        Opens(drifter, Bar.Errand.Dawn, $"Both still in. I checked. I've got {FavourBook.Thanks} cats, and that's everything but the hat.",
            You("That'll do.", Reply.Take, "It'll have to. You don't want the hat."),
            You("Keep it.", Reply.Keep, "Then I'll tell everyone about this place. Quietly."));
        Opens(drifter, Bar.Errand.Going, "All here. I keep checking.");

        var blade = Talk(TwinbladeTalk, "Twinblade talk");
        Opens(blade, Bar.Errand.Hunt, $"Evening. We've lost somebody. About so tall, two arms, two kidneys. {FavourBook.Bounty:N0} cats if you've seen them.",
            You("That one, over there.", Reply.Give, "There you are! We've been so worried."),
            You("Never seen them.", Reply.Deny, "Nor have we, much. It was dark. You won't mind if we count heads."),
            You("Nobody gets taken from here.", Reply.Defy, "Taken? Nobody's ever taken. They're invited. Big Fang will want to know how you said that."));
        Opens(blade, Bar.Errand.Going, "Look after yourself. All of it.");

        var rat = Talk(StoneRatTalk, "Stone Rat talk");
        string[] ways =
        [
            You($"Here's your {FavourBook.Dues:N0}.", Reply.Pay, "Pleasure. You're protected now. From us, mostly.", (Money, FavourBook.Dues, AtLeast)),
            You("Does Big Grim know you're here?", Reply.Grim, "This is the Hounds'? Nobody said! We were never here. We're not even here now.", (Known, 1, 0)),
            You("Ask the big one on the door.", Reply.Him, "Plank? That's Plank! Al thought you'd drowned!", (Minded, 1, 0)),
        ];
        string refuse = You("No.", Reply.Refuse, "No? Al said they'd say no. He didn't say what's after that. We'll stand here, then.");
        string bluff = script.Line(true, "Does Big Grim know you're here?", [(Known, 0, 0)], (Told, (int)Reply.Bluff), 100, Them("Does she know you're here? See, we asked. She'd never heard of you. We'll stand here while you think of somebody else."));
        string what = script.Line(true, "Protection from what?", [], 0, 100, Them("From us. It made more sense when Al said it. There was a drawing.", [.. ways, bluff, refuse]));
        Opens(rat, Bar.Errand.Dues, $"Protection money. {FavourBook.Dues:N0} cats. It's a dangerous swamp, and we're a lot of it.", [.. ways, bluff, refuse, what]);
        Opens(rat, Bar.Errand.Lean, $"Still here. Still dangerous. Still {FavourBook.Dues:N0}.", [.. ways, script.Line(true, "Mind the furniture.", [], 0)]);
        Opens(rat, Bar.Errand.Going, "We're off. You don't know who we are. We're the Stone Rats.");
        return rat;
    }

    /// <summary>
    /// What the gangs' visitors say to whoever speaks to them: numbers 600 on. The Hounds have their manner of speech from the game.
    /// </summary>
    static (FcsRecord Gray, FcsRecord Hound) GangsSay(ModDataContext data)
    {
        var script = new Script(data, 600);
        string Them(string text, params string[] then) => script.Line(false, text, [], 0, 100, then);
        string You(string text, Reply does, string answer) => script.Line(true, text, [], (Told, (int)does), 100, Them(answer));
        void Opens(FcsRecord talk, Errand when, string text, params string[] then) => Ref(talk, "lines", (script.Line(false, text, [(Errand, (int)when, 0)], 0, 100, then), 100, 0, 0));

        var gray = data.Add(GrayflayerTalk, FcsRecordType.Dialogue, "Grayflayer talk");
        gray.Bools["monologue"] = true;
        Always(gray);
        string[] places =
        [
            You("It can go behind the counter.", Reply.First, "Good. Two days. If a Hound asks, you've never seen a crate in your life."),
            You("It can go in the far corner.", Reply.Second, "Nobody looks in corners. Two days. If a Hound asks, you've never seen a crate in your life."),
            You("It can go by the door.", Reply.Third, "By the door. Bold. Two days. If a Hound asks, you've never seen a crate in your life."),
        ];
        string no = You("Not in my bar.", Reply.No, "Then I was never here. I'll remember that I wasn't.");
        string whose = script.Line(true, "Who did it fall off?", [], 0, 100, Them("Somebody who had it coming. We only take from the bad. We're very particular about who's bad.", [.. places, no]));
        Opens(gray, Bar.Errand.Parcel, $"This fell off somebody. I'd like it to stay fallen for two days. There's {FavourBook.ParcelPay:N0} cats in it, and nobody's told you anything.", [.. places, whose, no]);
        Opens(gray, Bar.Errand.Collect, "Two days, near enough. Where's our parcel?", You("Where you left it.", Reply.Take, "Still nailed shut. You'd be amazed how rare that is. Your cats."));
        Opens(gray, Bar.Errand.Empty, "It's gone, isn't it? I can see it on your face. We'll remember the face.");
        Opens(gray, Bar.Errand.Going, "I was never here.");

        var hound = data.Add(HoundTalk, FcsRecordType.Dialogue, "Hound talk");
        hound.Bools["monologue"] = true;
        Always(hound);
        string give = You("It's here. Take it.", Reply.HandOver, "There it is. You scratch my back, I scratch yours, eh. We'll remember who had it, and we'll remember who gave it back.");
        string deny = You("Never seen it.", Reply.Deny, "Then you won't mind me having a look round, eh.");
        string what = script.Line(true, "What's in it?", [], 0, 100, Them("What's in it is ours. That's what's in it.", give, deny));
        Opens(hound, Bar.Errand.Seek, "A parcel of ours went missing on the road from Shark. Small crate, nailed shut, and nobody's business in it. You'd tell the Hounds if you'd seen it, yah?", give, deny, what);
        string free = You("Drinks are on me.", Reply.Yes, "Hoy, Hounds! Sit down! It's all free!");
        string pay = You("You pay like everyone else.", Reply.No, "Like everyone else. I'll pass that on in Shark, eh.");
        string gain = script.Line(true, "What do I get?", [], 0, 100, Them("Friends, eh. You want friends in this swamp. Ask anyone who hasn't got any. Bring a shovel.", free, pay));
        Opens(hound, Bar.Errand.Table, "Five of us, all the way from Shark, and not a drop. Rot's just there, and Rot is ours. A friend of the Hounds would say it's on the house, yah?", free, pay, gain);
        Opens(hound, Bar.Errand.Feast, "Good bar, this. Shame about your till, eh.");
        Opens(hound, Bar.Errand.Going, "Later, eh.");
        return (gray, hound);
    }

/// <summary>
    /// The three favours with the bunkhouse in them: the Grayflayer with a crate, who sleeps on it or leaves without paying, the Blackshifter who is owed,
    /// and the Stone Rat who smoked the Hounds' bale: numbers 1000 on. That the Blackshifters lend at twenty percent and break legs over it is the game's own, and so is what the Hounds think
    /// of the Stone Rats, and that Big Grim would rather laugh at one.
    /// </summary>
    static void BedsSay(ModDataContext data, FcsRecord gray, FcsRecord shifter, FcsRecord rat, FcsRecord hound)
    {
        var script = new Script(data, 1000);
        string Them(string text, params string[] then) => script.Line(false, text, [], 0, 100, then);
        string You(string text, Reply does, string answer, params (int, int, int)[] when) => script.Line(true, text, when, (Told, (int)does), 100, Them(answer));
        string Ask(string text, string answer, params string[] then) => script.Line(true, text, [], 0, 100, Them(answer, then));
        void Opens(FcsRecord talk, Errand when, string text, params string[] then) => Ref(talk, "lines", (script.Line(false, text, [(Errand, (int)when, 0)], 0, 100, then), 100, 0, 0));

        string under = You("Bed one.", Reply.Yes, "Under the mattress. Well, under the bed. It's a big crate. I'll be back when somebody's slept on it.");
        string never = You("My guests sleep in those.", Reply.No, "That's what makes it clever. Never mind. I was never here.");
        string find = Ask("What if somebody finds it?", "Then you'll say something clever. I'd start thinking now.", under, never);
        Opens(gray, Bar.Errand.Mattress, $"Nice beds. I hear nobody looks under them. I've a crate that needs a night off the road. There's {FavourBook.CratePay:N0} cats in it.", under, never, find);
        Opens(gray, Bar.Errand.Fetch, "Morning. How did our friend sleep?", You("Like a crate.", Reply.Take, "Still nailed shut. Somebody's dribbled on it. I don't want to know. Your cats."));

        var guest = data.Add(SleeperTalk, FcsRecordType.Dialogue, "Sleeper talk");
        guest.Bools["monologue"] = true;
        Always(guest);
        Opens(guest, Bar.Errand.Stuffed, "I only came for the bed.");
        Opens(guest, Bar.Errand.Found, "There's a crate in my bed. I thought it was the bed.",
            You("That's the pillow.", Reply.Pillow, "It's got nails in. I've had worse. I'll be telling people, though."),
            You($"What crate? Breakfast's on me. ({FavourBook.Breakfast} cats)", Reply.Hush, "What crate? I never said crate. I said breakfast.", (Money, FavourBook.Breakfast, AtLeast)),
            You("Keep it. It's yours.", Reply.Perk, "Mine? I've never had a crate. I'll need somewhere to put it."));
        string bed = You("Bed one. Pay in the morning.", Reply.Yes, "You won't regret it. People generally tell me if they do.");
        string first = You("Cats first.", Reply.No, "They're in my other coat. It's a long way off, my other coat.");
        string why = Ask("Why not now?", "The Blackshifters have my cats. I let them have some, one card at a time. Then they lent me some, and now they want those back, and twenty percent.", bed, first);
        Opens(guest, Bar.Errand.Credit, "A bed for the night, please. I'll pay in the morning. I'm always there in the morning.", bed, first, why);
        Opens(guest, Bar.Errand.Abed, "Can't talk. Asleep.");
        string charge = You("You owe me for a bed.", Reply.Charge, $"There's {FavourBook.Boot} in this boot. Take it. It was making me limp.");
        string go = You("Go on. I never saw you.", Reply.LetGo, "You're a good sort. I'd put that in writing, but I'd have to leave an address.");
        string legs = Ask("What about the Blackshifters?", "They break legs. I've only the two, and I'm about to need them.", charge, go);
        Opens(guest, Bar.Errand.Slips, "Ah. I was just coming to look for you. Out here. In the dark.", charge, go, legs);
        Opens(guest, Bar.Errand.Away, "Nothing to see. Boots on the wrong feet, that's all.");
        Opens(guest, Bar.Errand.Going, "I'm off. Somewhere with fewer people who know me.");

        Opens(shifter, Bar.Errand.Debt, $"A drifter had a bed here. They also had a loan, at our tables, and went for a walk with it. {FavourBook.Debt} cats, with interest. Which way?",
            You("Up the road. Boots on the wrong feet.", Reply.Tell, "Then we'll know the footprints. Something for your trouble."),
            You("Never seen them.", Reply.Never, "Somebody in your bed, and you never saw them. Very private, your beds. I'll tell Big Darkbrow."),
            You($"I'll pay it. ({FavourBook.Debt} cats)", Reply.Cover, "You'll pay it. For a stranger. Do you play cards at all?", (Money, FavourBook.Debt, AtLeast)));

        string lie = You("Bed one. Two nights.", Reply.Yes, "He's on his way. He's doing it slowly. If anybody looks in, he's a lump. Get some other lumps in with him.");
        string home = You("Take him home.", Reply.No, "Al's at home. Al's the one we're not telling.");
        string done = Ask("What's he done?", "The Hounds gave him a bale to mind. Hash. He minded it. Then he minded it a bit more. Now there isn't one.", lie, home);
        Opens(rat, Bar.Errand.Bale, $"One of ours needs a lie-down. Two nights, {FavourBook.LieDown} cats. If anybody asks, you haven't got him. You haven't got beds.", lie, home, done);
        Opens(hound, Bar.Errand.Who, $"Somebody's had a bale of ours. Stone Rat. Went up this road and never came down it, yah? There's {FavourBook.Pointed} cats in it.",
            You("He's in bed one.", Reply.Point, "Don't you fret. Grim only wants a look at him. She's not had a good laugh in weeks."),
            You("There's only guests in there.", Reply.Deny, "Then you won't mind me looking, eh. Nobody snores like a Stone Rat."),
            You($"I'll pay for the bale. ({FavourBook.Bale:N0} cats)", Reply.Square, "He smokes it and you pay for it? And it's him we call stupid, eh.", (Money, FavourBook.Bale, AtLeast)));

        var dozer = data.Add(DozerTalk, FcsRecordType.Dialogue, "Dozer talk");
        dozer.Bools["monologue"] = true;
        Always(dozer);
        Opens(dozer, Bar.Errand.Dozing, "I'm minding it. I am.");
        Opens(dozer, Bar.Errand.Who, "Tell them I'm a lump.");
        string nice = You("That'll do nicely.", Reply.Take, "Is it a lot? It felt like a lot, carrying it.");
        string buy = You("Keep it. Buy them a bale.", Reply.Keep, "What bale? Oh. Oh no.");
        string real = Ask("That wasn't a dream.", "Was it a big bale?", nice, buy);
        Opens(dozer, Bar.Errand.Up, $"I dreamt I did something stupid. There was a bale in it. Anyway, I've {FavourBook.LieDown} cats here, and it says they're yours.", nice, buy, real);
        Opens(dozer, Bar.Errand.Going, "Al's going to be so cross.");
    }

        static void Always(FcsRecord r) => (r.Floats["chance permanent"], r.Floats["chance temporary"]) = (100, 100);

    #endregion

    static void Ref(FcsRecord r, string list, params (string Target, int A, int B, int C)[] refs)
    {
        if (refs.Length == 0) return;
        if (!r.References.TryGetValue(list, out var to)) r.References[list] = to = [];
        foreach (var (target, a, b, c) in refs) to.Add(new FcsReference(target, a, b, c));
    }
}
