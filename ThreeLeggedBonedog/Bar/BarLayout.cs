using System.Numerics;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// What a piece's height is measured from.
/// </summary>
enum Rests
{
    /// <summary>
    /// The building's floor.
    /// </summary>
    Floor,

    /// <summary>
    /// The outside of the building's front wall.
    /// </summary>
    Wall,

    /// <summary>
    /// The building's roof, under the open sky.
    /// </summary>
    Roof,

    /// <summary>
    /// The ground outside.
    /// </summary>
    Ground,

    /// <summary>
    /// The highest ground outside under the canopy, whose feet reach down where it falls away.
    /// </summary>
    Highest,

    /// <summary>
    /// The canopy's own height, for what hangs from its roof.
    /// </summary>
    Canopy,
}

/// <summary>
/// A piece of the bar in its building's own measure: x to the right and z to the front as seen from inside facing out, 10 to the metre.
/// </summary>
/// <param name="Key">Its place in the bar, kept in saves: one piece stands at a key, and another record at the same key takes its place.</param>
/// <param name="Record">The record it is.</param>
/// <param name="X">Its place to the right.</param>
/// <param name="Z">Its place to the front.</param>
/// <param name="Yaw">Its turn in degrees; a seat is sat on facing that way.</param>
/// <param name="Floor">The floor it stands on.</param>
/// <param name="Lift">Its height over what it rests on.</param>
/// <param name="On">What it rests on.</param>
/// <param name="Seat">Whether a guest may sit on it.</param>
/// <param name="Hung">Whether it is a blade on a board: its point to the right, flat to the wall.</param>
sealed record Piece(string Key, string Record, float X, float Z, float Yaw = 0, int Floor = 0, float Lift = 0, Rests On = Rests.Floor, bool Seat = false, bool Hung = false);

/// <summary>
/// Where everything in the bar stands, for the Dive and for the House. Measured from the models: the floors stand at 6 and 56, the House's roof at 100. The Dive is 104 x 88
/// inside with the door in the front wall at x -24. The House is 108 x 96 below, its door at x -30 and its stairs along the back from x -36 to 22,
/// and 148 x 104 above, the roof's stairs along the front from x -1 to 50. The roof is flat, with a low wall front and back.
/// </summary>
static class BarLayout
{
    public static readonly float[] FloorAt = [6, 56, 100];

    /// <summary>
    /// Out in front of the door, clear of the steps: where Halen waits while the bar is shut.
    /// </summary>
    public static readonly Vector3 Post = new(-24, 0, 150);

    /// <summary>
    /// Beside the door, his back to the front wall: the bouncer's.
    /// </summary>
    public static readonly Vector3 Doorside = new(6, 0, 78);

    /// <summary>
    /// Behind the counter.
    /// </summary>
    public static Vector3 Barkeep(bool house) => house ? new(41, FloorAt[0], -10) : new(20, FloorAt[0], -29);

    /// <summary>
    /// The way the barkeep looks there: over the counter.
    /// </summary>
    public static float BarkeepYaw(bool house) => house ? 270 : 0;

    /// <summary>
    /// Open ground under the canopy, for mercenaries who find no seat.
    /// </summary>
    public static readonly Vector3[] Standing = [new(195, 0, 76), new(175, 0, 76), new(195, 0, 8), new(172, 0, 8), new(215, 0, 82), new(218, 0, 8)];

    /// <summary>
    /// Where somebody stands to read the ledger, by the end of the counter it lies on.
    /// </summary>
    public static Vector3 Reader(bool house) => house ? new(26, FloorAt[0], 16) : new(-8, FloorAt[0], -16);

    /// <summary>
    /// The ledger, on the end of the counter nearest to its reader; the counters are not all as high.
    /// </summary>
    static Piece LedgerAt(IReadOnlySet<string> done, float x, float z, float yaw)
    {
        string record = Counter(done);
        return new("ledger", BarRecords.Ledger, x, z, yaw, Lift: record == BarRecords.PlankCounter ? 13.3f : record == BarRecords.ScrapCounter ? 11.1f : 9.5f);
    }

    /// <summary>
    /// The dog's portrait, its foot <paramref name="lift"/> over the floor.
    /// </summary>
    static Piece PortraitAt(IReadOnlySet<string> done, float x, float z, float yaw, float lift) =>
        new("portrait", done.Contains(Upgrades.Framed) ? BarRecords.FramedPortrait : done.Contains(Upgrades.Plain) ? BarRecords.PlainPortrait : BarRecords.Sketch, x, z, yaw, Lift: lift);

    /// <summary>
    /// The pieces the bar should have now.
    /// </summary>
    public static IReadOnlyList<Piece> Of(bool house, IReadOnlySet<string> done)
    {
        var pieces = new List<Piece>();
        if (house) House(pieces, done);
        else Dive(pieces, done);
        Outside(pieces, done);
        return pieces;
    }

    /// <summary>
    /// The pieces while an upgrade is <paramref name="share"/> done, each with how much of it stands: the new ones rise, what goes for good sinks.
    /// The ledger is away while its counter is changed.
    /// </summary>
    public static IReadOnlyList<(Piece Piece, float Stands)> Between(bool house, IReadOnlySet<string> done, IReadOnlySet<string> coming, float share)
    {
        var now = Of(house, done).ToDictionary(p => p.Key, StringComparer.Ordinal);
        var then = Of(house, coming).ToDictionary(p => p.Key, StringComparer.Ordinal);
        bool counter = now["counter"].Record != then["counter"].Record;
        return
        [
            .. then.Values.Where(p => !counter || p.Key != "ledger").Select(p => (p, now.TryGetValue(p.Key, out var old) && old.Record == p.Record ? 1 : share)),
            .. now.Values.Where(p => !then.ContainsKey(p.Key)).Select(p => (p, 1 - share)),
        ];
    }

    static string Counter(IReadOnlySet<string> done) => done.Contains(Upgrades.Polished) ? BarRecords.PolishedCounter
        : done.Contains(Upgrades.Scrap) ? BarRecords.ScrapCounter : BarRecords.PlankCounter;

    /// <summary>
    /// The counter at <paramref name="x"/>, <paramref name="z"/>, each kind moved so that its middle is there.
    /// </summary>
    static Piece CounterAt(IReadOnlySet<string> done, float x, float z, float yaw)
    {
        string record = Counter(done);
        var (middle, lift) = record == BarRecords.PlankCounter ? (8.8f, 4.9f) : record == BarRecords.ScrapCounter ? (-1.3f, 0f) : (0f, 0f);
        float turn = yaw * MathF.PI / 180;
        return new("counter", record, x - middle * MathF.Cos(turn), z + middle * MathF.Sin(turn), yaw, Lift: lift);
    }

    /// <summary>
    /// The key of the card dealer's stool.
    /// </summary>
    public const string DealerSeat = "card-stool";

    /// <summary>
    /// The key of the arm wrestler's stool.
    /// </summary>
    public const string WrestlerSeat = "wrestling-stool";

    static void Dive(List<Piece> to, IReadOnlySet<string> done)
    {
        to.AddRange([CounterAt(done, 18, -18, 180), LedgerAt(done, 5, -18, 195), PortraitAt(done, 20, -46.2f, 0, 22)]);
        to.AddRange([
            new("shelf", BarRecords.Shelf, 20, -40, 90),
            new("stool-1", BarRecords.Stool, 8, -5, 180, Seat: true), new("stool-2", BarRecords.Stool, 20, -5, 180, Seat: true), new("stool-3", BarRecords.Stool, 32, -5, 180, Seat: true),
            new("lamp", BarRecords.CeilingLamp, 0, 8, Lift: 42),
        ]);

        if (!done.Contains(Upgrades.Junk))
            to.AddRange([
                new("junk-1", BarRecords.BrokenBarrel, -40, -32, 20), new("junk-2", BarRecords.BrokenChest, -24, -34, 75), new("junk-3", BarRecords.BrokenCrate, 38, 30, 130),
                new("junk-4", BarRecords.BrokenBarrel, 21, 35, 250),
            ]);
        if (done.Contains(Upgrades.Lamps)) to.AddRange([new("gas-1", BarRecords.GasLamp, 30, 22, Lift: -10), new("gas-2", BarRecords.GasLamp, -18, -16, Lift: -10)]);
        if (done.Contains(Upgrades.Sign)) to.AddRange([DoorSign(-24, 53, 63), FrontBoard(22, 53, 52)]);
        if (done.Contains(Upgrades.Cards)) to.AddRange(CardTable(-44, 26));
        if (done.Contains(Upgrades.Barrels)) to.AddRange([new("barrels", BarRecords.BarrelRack, 45, -30, 90), new("barrel-small", BarRecords.SmallBarrel, -4, -39)]);

        if (done.Contains(Upgrades.Benches))
            to.AddRange([
                new("table", BarRecords.LongTable, 28, 24), new("seat-1", BarRecords.Bench, 28, 14, 0, Seat: true), new("seat-2", BarRecords.Bench, 28, 35, 180, Seat: true),
                new("table-2", BarRecords.LongTable, -36, -16, 90), new("seat-3", BarRecords.Bench, -47, -16, 90, Seat: true), new("seat-4", BarRecords.Bench, -26, -16, 270, Seat: true),
            ]);
        else if (done.Contains(Upgrades.Booths))
            to.AddRange([
                new("table", BarRecords.SmallTable, 44, 14, 0), new("seat-1", BarRecords.Box, 40, 5, 0, Seat: true), new("wall-1", BarRecords.Partition, 37, 30),
                new("table-2", BarRecords.SmallTable, -42, -22, 0), new("seat-2", BarRecords.Box, -42, -32, 0, Seat: true), new("wall-2", BarRecords.Partition, -38, -8),
                new("seat-3", BarRecords.Box, 46, 22, 180, Seat: true),
            ]);
        else if (done.Contains(Upgrades.Table))
            to.AddRange([
                new("table", BarRecords.RoundTable, 28, 24), new("seat-1", BarRecords.Stool, 12, 24, 90, Seat: true), new("seat-2", BarRecords.Stool, 44, 24, 270, Seat: true),
            ]);
    }

    /// <summary>
    /// The card table and the dealer's own stool behind it, which no guest takes.
    /// </summary>
    static Piece[] CardTable(float x, float z) => [new("card-table", BarRecords.SmallTable, x, z), new(DealerSeat, BarRecords.Stool, x, z + 10, 180)];

    // The way behind the counter is round its front end, and it takes a gap of more than a metre to walk through.
    // The stairs up start in the left back corner: nothing stands left of -26 and behind -20 there, or nobody gets upstairs.
    static void House(List<Piece> to, IReadOnlySet<string> done)
    {
        to.AddRange([CounterAt(done, 29, -10, 90), LedgerAt(done, 29, 3, 285), PortraitAt(done, 56.4f, -10, 270, 22)]);
        to.AddRange([
            new("shelf", BarRecords.Shelf, 50, -10, 180),
            new("stool-1", BarRecords.Stool, 15, -20, 90, Seat: true), new("stool-2", BarRecords.Stool, 15, -9, 90, Seat: true), new("stool-3", BarRecords.Stool, 15, 2, 90, Seat: true),
            new("lamp", BarRecords.CeilingLamp, 16, 8, Lift: 44), new("lamp-2", BarRecords.CeilingLamp, -18, -6, Lift: 44),
        ]);
        if (done.Contains(Upgrades.Lamps)) to.AddRange([new("gas-1", BarRecords.GasLamp, 38, 36, Lift: -8), new("gas-2", BarRecords.GasLamp, -46, -20, Lift: -8)]);
        if (done.Contains(Upgrades.Sign)) to.AddRange([DoorSign(-30, 62.5f, 56), FrontBoard(28, 61, 55)]);
        if (done.Contains(Upgrades.Cards)) to.AddRange(CardTable(-6, 14));
        if (done.Contains(Upgrades.Barrels)) to.AddRange([new("barrels", BarRecords.BarrelRack, 40, -40), new("barrel-small", BarRecords.SmallBarrel, 49, -27)]);

        if (done.Contains(Upgrades.Benches))
            to.AddRange([
                new("table", BarRecords.LongTable, 30, 34), new("seat-1", BarRecords.Bench, 30, 24, 0, Seat: true), new("seat-2", BarRecords.Bench, 30, 45, 180, Seat: true),
                new("table-2", BarRecords.LongTable, -39, 2, 90), new("seat-3", BarRecords.Bench, -50, 2, 90, Seat: true), new("seat-4", BarRecords.Bench, -28, 2, 270, Seat: true),
            ]);
        else if (done.Contains(Upgrades.Booths))
            to.AddRange([
                new("table", BarRecords.SmallTable, 44, 34, 0), new("seat-1", BarRecords.Box, 44, 25, 0, Seat: true), new("seat-3", BarRecords.Box, 44, 43, 180, Seat: true),
                new("wall-1", BarRecords.Partition, 28, 34, 90),
                new("table-2", BarRecords.SmallTable, -46, 0, 0), new("seat-2", BarRecords.Box, -46, -10, 0, Seat: true), new("wall-2", BarRecords.Partition, -39, 14),
            ]);
        else
            // A house has a table to begin with, whatever the Dive had.
            to.AddRange([
                new("table", BarRecords.RoundTable, 32, 35), new("seat-1", BarRecords.Stool, 16, 35, 90, Seat: true), new("seat-2", BarRecords.Stool, 48, 35, 270, Seat: true),
                new("table-2", BarRecords.RoundTable, -40, 0), new("seat-3", BarRecords.Stool, -40, -16, 0, Seat: true), new("seat-4", BarRecords.Stool, -40, 16, 180, Seat: true),
            ]);

        if (done.Contains(Upgrades.Fans)) to.AddRange([new("fan-1", BarRecords.Fan, 0, 26, Lift: 44), new("fan-2", BarRecords.Fan, 54, 0, Floor: 1, Lift: 38)]);
        if (done.Contains(Upgrades.Stove)) to.Add(new("stove", BarRecords.Stove, 0, 42, 180));
        if (done.Contains(Upgrades.Boards))
            to.AddRange([
                .. Armed(new("board-1", BarRecords.WeaponBoard, -49, 30, 90), BarRecords.Katana, BarRecords.Chopper),
                .. Armed(new("board-2", BarRecords.WeaponBoard, 68, 20, 270, 1), BarRecords.Sabre, BarRecords.Cleaver),
            ]);
        if (done.Contains(Upgrades.TopShelf)) to.Add(new("top-shelf", BarRecords.TopShelf, 50, 17, 180));
        if (done.Contains(Upgrades.Upstairs))
            to.AddRange([
                new("up-table", BarRecords.RoundTable, 54, -26, Floor: 1), new("up-seat-1", BarRecords.Stool, 38, -26, 90, 1, Seat: true), new("up-seat-2", BarRecords.Stool, 70, -26, 270, 1, Seat: true),
                new("up-lamp", BarRecords.CeilingLamp, 40, -10, Floor: 1, Lift: 38),
            ]);

        // Between the room and the roof's stairs. The wrestler looks to the stairs up; whoever takes him on has the other side.
        // The lamp hangs behind him: over the table it would hide him from a click, and be in the way of the match's camera.
        if (done.Contains(Upgrades.Wrestling))
            to.AddRange([
                new("wrestling-table", BarRecords.SmallTable, -20, 14, Floor: 1), new(WrestlerSeat, BarRecords.Stool, -20, 24, 180, 1),
                new("wrestling-lamp", BarRecords.CeilingLamp, -33, 37, Floor: 1, Lift: 38),
            ]);

        // The player's own room, at the left end upstairs behind two lengths of wall.
        if (done.Contains(Upgrades.Room))
            to.AddRange([
                new("room-wall-1", BarRecords.Partition, -42, -36, 90, 1), new("room-wall-2", BarRecords.Partition, -42, 36, 90, 1),
                new("room-bed-1", BarRecords.Bed, -60, -40, Floor: 1), new("room-chest", BarRecords.Chest, -67, 8, 90, 1),
            ]);
        if (done.Contains(Upgrades.Beds)) to.Add(new("room-bed-2", BarRecords.Bed, -60, 42, Floor: 1));
        if (done.Contains(Upgrades.Storage)) to.AddRange([new("room-cabinet-1", BarRecords.Cabinet, -69, -10, 90, 1), new("room-cabinet-2", BarRecords.Cabinet, -69, -22, 90, 1)]);
        if (done.Contains(Upgrades.Safe)) to.Add(new("room-safe", BarRecords.Safe, -69, 24, 90, 1));
        if (done.Contains(Upgrades.Furnishings)) to.AddRange([new("room-rug", BarRecords.Rug, -54, 0, Floor: 1), new("room-lamp", BarRecords.CeilingLamp, -56, 0, Floor: 1, Lift: 38), new("room-board", BarRecords.WeaponBoard, -69, 8, 90, 1, Lift: 14)]);

        // The roof: a crossbow on each front corner, turned out to cover the front and its side (behind the bar the ground drops away), the chairs in the corner that looks out over the hills.
        if (done.Contains(Upgrades.Crossbow)) to.Add(new("roof-crossbow", BarRecords.MountedCrossbow, -62, 46, 315, 2, On: Rests.Roof));
        if (done.Contains(Upgrades.SecondCrossbow)) to.Add(new("roof-crossbow-2", BarRecords.MountedCrossbow, 62, 46, 45, 2, On: Rests.Roof));
        if (done.Contains(Upgrades.Chairs))
            to.AddRange([
                new("roof-chair-1", BarRecords.Box, 46, -46, 135, 2, On: Rests.Roof), new("roof-chair-2", BarRecords.Box, 62, -30, 135, 2, On: Rests.Roof),
                new("roof-barrel", BarRecords.SmallBarrel, 54, -38, Floor: 2, On: Rests.Roof),
            ]);
    }

    /// <summary>
    /// A weapon board with a blade on each of its two rails, for the look of it: what the player keeps there does not show.
    /// </summary>
    static Piece[] Armed(Piece board, string upper, string lower)
    {
        float turn = board.Yaw * MathF.PI / 180;
        var (cos, sin) = (MathF.Cos(turn), MathF.Sin(turn));

        // A blade's model starts at its guard: its middle is 4 further on.
        Piece On(string key, string blade, float up) =>
            board with { Key = $"{board.Key}-{key}", Record = blade, X = board.X - 4 * cos + 1.6f * sin, Z = board.Z + 4 * sin + 1.6f * cos, Lift = up, Hung = true };
        return [board, On("upper", upper, 13.6f), On("lower", lower, 7.3f)];
    }

    /// <summary>
    /// The sign lies along the wall, so it faces the way out. The arch over the door sticks out: the Dive's sign hangs above it, the House's in front.
    /// </summary>
    static Piece DoorSign(float x, float z, float lift) => new("sign", BarRecords.Sign, x, z, 270, Lift: lift, On: Rests.Wall);

    /// <summary>
    /// The board with the bar's name, next to the lit sign and clear of the front's ledge.
    /// </summary>
    static Piece FrontBoard(float x, float z, float lift) => new("sign-board", BarRecords.Board, x, z, Lift: lift, On: Rests.Wall);

    /// <summary>
    /// The middle of the canopy, across and out from the bar.
    /// </summary>
    public static readonly Vector2 CanopyAt = new(215, 40);

    static void Outside(List<Piece> to, IReadOnlySet<string> done)
    {
        if (done.Contains(Upgrades.LampPosts)) to.AddRange([new("post-1", BarRecords.LampPost, -62, 118, On: Rests.Ground), new("post-2", BarRecords.LampPost, 60, 118, On: Rests.Ground)]);
        if (done.Contains(Upgrades.Canopy))
            to.AddRange([
                new("canopy", BarRecords.CanopyRoof, CanopyAt.X, CanopyAt.Y, Lift: 4, On: Rests.Highest),
                new("canopy-lamp-1", BarRecords.CeilingLamp, 190, 40, Lift: 66, On: Rests.Canopy), new("canopy-lamp-2", BarRecords.CeilingLamp, 240, 40, Lift: 66, On: Rests.Canopy),
                new("canopy-table", BarRecords.LongTable, 190, 40, On: Rests.Ground), new("canopy-seat-1", BarRecords.Bench, 190, 30, 0, On: Rests.Ground, Seat: true),
                new("canopy-seat-2", BarRecords.Bench, 190, 51, 180, On: Rests.Ground, Seat: true), new("canopy-barrel", BarRecords.Barrel, 245, 5, On: Rests.Ground),
                new("canopy-table-2", BarRecords.LongTable, 240, 50, 90, On: Rests.Ground), new("canopy-seat-3", BarRecords.Bench, 230, 50, 90, On: Rests.Ground, Seat: true),
                new("canopy-seat-4", BarRecords.Bench, 251, 50, 270, On: Rests.Ground, Seat: true),
                new("canopy-seat-5", BarRecords.Stool, 160, 40, 90, On: Rests.Ground, Seat: true), new("canopy-seat-6", BarRecords.Stool, 240, 81, 180, On: Rests.Ground, Seat: true),
            ]);
    }
}
