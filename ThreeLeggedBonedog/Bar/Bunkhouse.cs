using System.Numerics;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// The second building beside the bar, where guests rent a bed for the night (docs/bunkhouse.md).
/// </summary>
/// <param name="House">The building as a piece of the bar.</param>
/// <param name="Floor">The height of its floor in its own measure.</param>
/// <param name="Door">Just inside its door, in its own measure.</param>
/// <param name="Step">Outside, at the foot of its steps, in its own measure.</param>
/// <param name="Reach">Half of what it covers, to the sides and to the front, for the ground under it.</param>
sealed record Bunkhouse(Piece House, float Floor, Vector2 Door, Vector2 Step, Vector2 Reach)
{
    /// <summary>
    /// What the keys of its beds start with, and the building's own key.
    /// </summary>
    public const string Bed = "bunk-bed-", Key = "bunk";

    /// <summary>
    /// What a guest pays for a night, in cats, before the player's setting.
    /// </summary>
    public const int Night = 15;

    /// <summary>
    /// The favours the swamp's takes: one more than its larger building.
    /// </summary>
    public const int Favours = 4;

    /// <summary>
    /// The hour the first guests turn in at, the hour nobody new does from, and the hour they get up at.
    /// </summary>
    public const double Dusk = 22, Late = 3, Dawn = 6;

    /// <summary>
    /// How near a foe may come before everybody in it is up and off to the bar.
    /// </summary>
    public const float Alarm = 300;

    /// <summary>
    /// Whether the ledger sells it. It isn't ready: only with THREELEGGEDBONEDOG_BUNK=1 in the environment, or in a build made with -p:Bunk=1.
    /// </summary>
    public static readonly bool Ready =
#if BUNK
        true;
#else
        Environment.GetEnvironmentVariable("THREELEGGEDBONEDOG_BUNK") == "1";
#endif

    /// <summary>
    /// The next hour of the clock <paramref name="hour"/> after <paramref name="now"/>.
    /// </summary>
    public static double Next(double now, double hour) => Math.Floor((now - hour) / 24) * 24 + 24 + hour;

    /// <summary>
    /// Whether it is time to turn in.
    /// </summary>
    public static bool Bedtime(double now) => now % 24 is >= Dusk or < Late;

    static Piece In(string key, string record, float x, float z, float yaw = 0, float lift = 0) => new(key, record, x, z, yaw, Lift: lift, On: Rests.Bunk);

    /// <summary>
    /// In front of the Hub's, on the left by the door, turned to it: the same shack as the Dive was. Inside 112 x 94, its door in the front wall at x -24.
    /// </summary>
    public static readonly Bunkhouse Hub = new(new(Key, BarRecords.Bunkhouse, -165, 195, 90, On: Rests.Legs), 6, new(-24, 34), new(-24, 132), new(66, 60));

    public static void AtHub(List<Piece> to, IReadOnlySet<string> done)
    {
        if (!done.Contains(Upgrades.Bunk)) return;

        to.AddRange([
            Hub.House, new("bunk-sign", BarRecords.SleepSign, 2, 51, 270, Lift: 44, On: Rests.BunkWall), In(Bed + "1", BarRecords.Bed, -44, -31, 90), In(Bed + "2", BarRecords.Bed, -18, -31, 90), In(Bed + "3", BarRecords.Bed, 8, -31, 90), In(Bed + "4", BarRecords.Bed, 34, -31, 90),
            In("bunk-lamp", BarRecords.CeilingLamp, 0, 2, lift: 42),
        ]);
        if (done.Contains(Upgrades.BunkBeds)) to.AddRange([In(Bed + "5", BarRecords.Bed, 18, 31, 90), In(Bed + "6", BarRecords.Bed, 44, 31, 90)]);
        if (done.Contains(Upgrades.BunkStove)) to.Add(In("bunk-stove", BarRecords.Stove, -49, 2, 90));
        if (done.Contains(Upgrades.BunkSeats)) to.Add(In("bunk-seat-1", BarRecords.Bench, -51, 30, 90));
        if (done.Contains(Upgrades.BunkFurnishings)) to.AddRange([In("bunk-rug", BarRecords.Rug, -20, 10), In("bunk-shelf", BarRecords.TopShelf, 52.5f, 2, 180)]);
    }

    /// <summary>
    /// Along the right-hand wall of the swamp's, clear of the watch post. One long room with a bend in it: the left part runs from x -122 to 2 and is
    /// 64 deep, the right part turns 25 degrees to the front. Its door is in the front wall at x -55.
    /// </summary>
    public static readonly Bunkhouse Swamp = new(new(Key, BarRecords.SwampBunkhouse, 285, 0, On: Rests.Legs), 25, new(-55, 20), new(-55, 118), new(125, 60));

    public static void AtSwamp(List<Piece> to, IReadOnlySet<string> done)
    {
        if (!done.Contains(Upgrades.Bunk)) return;

        to.AddRange([
            Swamp.House, new("bunk-sign", BarRecords.SleepSign, -36, 36, 270, Lift: 38, On: Rests.BunkWall), In(Bed + "1", BarRecords.Bed, -110, -16, 90), In(Bed + "2", BarRecords.Bed, -84, -16, 90), In(Bed + "3", BarRecords.Bed, -58, -16, 90), In(Bed + "4", BarRecords.Bed, -32, -16, 90),
            In("bunk-lamp", BarRecords.CeilingLamp, -60, 4, lift: 46), In("bunk-lamp-2", BarRecords.CeilingLamp, 50, 24, lift: 46),
        ]);
        if (done.Contains(Upgrades.BunkBeds))
            to.AddRange([.. Enumerable.Range(0, 4).Select(i => Bent(Bed + (i + 5), BarRecords.Bed, 27 + i * 24.5f, 17, 90))]);
        if (done.Contains(Upgrades.BunkStove)) to.Add(In("bunk-stove", BarRecords.Stove, -6, -24));
        if (done.Contains(Upgrades.BunkSeats))
            to.AddRange([In("bunk-seat-1", BarRecords.Bench, -98, 27, 180), Bent("bunk-seat-2", BarRecords.Bench, 60, 57, 180), Bent("bunk-seat-3", BarRecords.Bench, 88, 57, 180)]);
        if (done.Contains(Upgrades.BunkFurnishings)) to.AddRange([In("bunk-rug", BarRecords.Rug, -60, 10), Bent("bunk-shelf", BarRecords.TopShelf, 113, 34, 180)]);
    }

    /// <summary>
    /// A piece in the right part, by how far it is along it from the bend and how far from its back wall.
    /// </summary>
    static Piece Bent(string key, string record, float along, float off, float yaw)
    {
        (float sin, float cos) = MathF.SinCos(25.1f * MathF.PI / 180);
        return In(key, record, 2 + along * cos - off * sin, -32 + along * sin + off * cos, yaw - 25.1f);
    }
}
