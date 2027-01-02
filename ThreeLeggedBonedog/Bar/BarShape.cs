using System.Numerics;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// One bar's two buildings and where everything stands in and round them, in the measure of <see cref="Piece"/>.
/// </summary>
abstract class BarShape
{
    /// <summary>
    /// The building it opens as, and the one it can become.
    /// </summary>
    public abstract string First { get; }
    public abstract string Second { get; }

    /// <summary>
    /// The height of each floor, the last being the roof's.
    /// </summary>
    public abstract IReadOnlyList<float> FloorAt { get; }

    /// <summary>
    /// Out in front, clear of the steps: where the owner waits while the bar is shut.
    /// </summary>
    public abstract Vector3 Post { get; }

    /// <summary>
    /// The bouncer's place beside the door.
    /// </summary>
    public abstract Vector3 Doorside { get; }

    /// <summary>
    /// The height <see cref="Doorside"/> is at when it is on a deck; null on the ground.
    /// </summary>
    public virtual float? Deck => null;

    /// <summary>
    /// The watch post, its crossbow and where its lookout stands, measured from the watch post; null without one.
    /// </summary>
    public virtual (Piece Tower, Piece Crossbow, Vector3 Behind)? Watch => null;

    /// <summary>
    /// The ground no tree may grow on, in the building's own measure: under what is <paramref name="built"/> or being built; empty where the ground is left alone.
    /// </summary>
    public virtual IReadOnlyList<(Vector2 From, Vector2 To)> Treeless(IReadOnlySet<string> built) => [];

    /// <summary>
    /// Where in the world plants stand that reach over the bar from well outside <see cref="Treeless"/>: the game keeps a plant off by where its stem is,
    /// so each of these is kept off at its stem.
    /// </summary>
    public virtual IReadOnlyList<Vector2> Overhanging(IReadOnlySet<string> built) => [];

    /// <summary>
    /// The tracks worn to what is <paramref name="built"/>, the first of them off to the town by <paramref name="way"/>, which starts at the
    /// <see cref="Gate"/>; empty where there is no way to walk.
    /// </summary>
    public virtual IReadOnlyList<Track> Tracks(IReadOnlySet<string> built, IReadOnlyList<Vector2> way, float worn) => [];

    /// <summary>
    /// Where the track to the town leaves the bar, in front of its steps.
    /// </summary>
    public virtual Vector2 Gate => default;

    /// <summary>
    /// The building beside it with beds for the guests.
    /// </summary>
    public abstract Bunkhouse Bunk { get; }

    /// <summary>
    /// Behind the bar, where the barkeep waits out a fight while it is shut.
    /// </summary>
    public virtual Vector3 Cover => new(0, 0, -150);

    /// <summary>
    /// Room outside for mercenaries who find no seat.
    /// </summary>
    public abstract IReadOnlyList<Vector3> Standing { get; }

    /// <summary>
    /// Where a gang's visitor stands to be spoken to, where those with them stand, and where they could hide a parcel: x and z on the ground floor, and its turn. None where no gang calls.
    /// </summary>
    public virtual Vector3 Visitor(bool second) => default;
    public virtual IReadOnlyList<Vector3> Crowd(bool second) => [];
    public virtual IReadOnlyList<(float X, float Z, float Yaw)> Hides(bool second) => [];

    public abstract Vector3 Barkeep(bool second);
    public abstract float BarkeepYaw(bool second);

    /// <summary>
    /// Where somebody stands to read the ledger.
    /// </summary>
    public abstract Vector3 Reader(bool second);

    /// <summary>
    /// Whether the piece at <paramref name="key"/> stays while the larger building goes up.
    /// </summary>
    public virtual bool Stays(string key) => key.StartsWith("post", StringComparison.Ordinal);

    /// <summary>
    /// The pieces the bar should have now.
    /// </summary>
    public abstract IReadOnlyList<Piece> Of(bool second, IReadOnlySet<string> done);

    /// <summary>
    /// The pieces while an upgrade is <paramref name="share"/> done, each with how much of it stands: the new ones rise, what goes for good sinks.
    /// The ledger is away while its counter is changed.
    /// </summary>
    public IReadOnlyList<(Piece Piece, float Stands)> Between(bool second, IReadOnlySet<string> done, IReadOnlySet<string> coming, float share)
    {
        var now = Of(second, done).ToDictionary(p => p.Key, StringComparer.Ordinal);
        var then = Of(second, coming).ToDictionary(p => p.Key, StringComparer.Ordinal);
        bool counter = now["counter"].Record != then["counter"].Record;
        return
        [
            .. then.Values.Where(p => !counter || p.Key != "ledger").Select(p => (p, now.TryGetValue(p.Key, out var old) && old.Record == p.Record ? 1 : share)),
            .. now.Values.Where(p => !then.ContainsKey(p.Key)).Select(p => (p, 1 - share)),
        ];
    }

    /// <summary>
    /// The ground it needs.
    /// </summary>
    public abstract Footing Footing { get; }
}

/// <summary>
/// The ground a bar needs.
/// </summary>
/// <param name="From">The back left corner of all it has to have open, beside it as well.</param>
/// <param name="To">The front right corner of that.</param>
/// <param name="Beside">How far to the right the bar itself goes: what is beyond counts less.</param>
/// <param name="Front">How far to the front the building stands on legs.</param>
/// <param name="Legs">How far down from its own height the legs reach.</param>
/// <param name="Sink">How far below the highest ground under it the building is put.</param>
/// <param name="Step">Where the front steps end.</param>
/// <param name="StepLow">How far below the building's height the ground may be there.</param>
/// <param name="StepHigh">How far above.</param>
/// <param name="Walls">How far from its middle the walls of the larger building go, with a little room.</param>
readonly record struct Footing(Vector2 From, Vector2 To, float Beside, float Front, float Legs, float Sink, Vector2 Step, float StepLow, float StepHigh, Vector2 Walls);

/// <summary>
/// The Dive and the House, outside The Hub: <see cref="BarLayout"/>.
/// </summary>
sealed class HubShape : BarShape
{
    public override string First => BarRecords.Dive;
    public override string Second => BarRecords.House;
    public override IReadOnlyList<float> FloorAt => BarLayout.FloorAt;
    public override Vector3 Post => BarLayout.Post;
    public override Vector3 Doorside => BarLayout.Doorside;
    public override IReadOnlyList<Vector3> Standing => BarLayout.Standing;
    public override Vector3 Barkeep(bool second) => BarLayout.Barkeep(second);
    public override float BarkeepYaw(bool second) => BarLayout.BarkeepYaw(second);
    public override Vector3 Reader(bool second) => BarLayout.Reader(second);
    public override Bunkhouse Bunk => Bunkhouse.Hub;
    public override IReadOnlyList<Piece> Of(bool second, IReadOnlySet<string> done) => BarLayout.Of(second, done);
    public override bool Stays(string key) => base.Stays(key) || key.StartsWith("canopy", StringComparison.Ordinal);
    public override Footing Footing => new(new(-150, -100), new(330, 200), 120, 80, 47, 3, new(BarLayout.Post.X, 122), 33, 4, new(82, 70));
}

/// <summary>
/// The swamp's: a hall on a deck three metres up, and the same with a floor above. The hall is 192 x 88 inside with round ends, its door in the
/// front wall at x 3, its floor at 30 and its ceiling at 71. The larger one is 218 x 104, its door at x 9, its ceiling at 78, its stairs along the
/// back from x -41, their foot, to 12, and its upper floor at 82, 36 high. Both have a terrace with a sheet over it in front, from the wall to z 90
/// or 100, steps down from its middle and more at the right end, and the deck goes all the way round. The roof is a dome: what stands on the House's
/// roof is on the deck here.
/// </summary>
sealed class SwampShape : BarShape
{
    static readonly float[] Floors = [30, 82, 118];
    static readonly Vector3[] Room = [new(60, 0, 150), new(76, 0, 160), new(60, 0, 172), new(92, 0, 150), new(108, 0, 160), new(92, 0, 172)];

    public override string First => BarRecords.SwampBar;
    public override string Second => BarRecords.SwampInn;

    // At the two spots the bar has been seen to choose: hanging roots 70 metres off with a loose log of theirs over the path and the watch post, a piece of
    // melted tower through the watch post's legs, and a tree over the bunkhouse's roof.
    public override IReadOnlyList<Vector2> Overhanging(IReadOnlySet<string> built)
    {
        List<Vector2> stems = [new(-38415, 31890)];
        if (built.Contains(Upgrades.Watch)) stems.Add(new(-38717, 29493));
        if (built.Contains(Upgrades.Bunk)) stems.Add(new(-39162, 32621));
        return stems;
    }
    public override IReadOnlyList<float> FloorAt => Floors;
    public override Vector3 Post => new(3, 0, 172);
    public override Vector3 Doorside => new(27, 0, 67);
    public override float? Deck => Floors[0];
    // On the ground, so that it stays while the larger building goes up: left of the path, its upper platform to the front and its stairs' foot by the
    // path. Up there nothing gets at the lookout before it has climbed both flights.
    static readonly (Piece Tower, Piece Crossbow, Vector3 Behind) Lookout = (new("post-watch", BarRecords.WatchPost, -95, 150, On: Rests.Ground),
        new("post-watch-crossbow", BarRecords.MountedCrossbow, -27, 50, Lift: 80.5f, On: Rests.Tower), new(-27, 80.5f, 38));
    public override (Piece Tower, Piece Crossbow, Vector3 Behind)? Watch => Lookout;
    public override Bunkhouse Bunk => Bunkhouse.Swamp;

    // The larger building with its deck and steps, the watch post, the bunkhouse with its steps, each with a little round it.
    public override IReadOnlyList<(Vector2 From, Vector2 To)> Treeless(IReadOnlySet<string> built)
    {
        List<(Vector2, Vector2)> parts = [(new(-140, -85), new(185, 155))];
        if (built.Contains(Upgrades.Watch)) parts.Add((new(-175, 80), new(-15, 225)));
        if (built.Contains(Upgrades.Bunk)) parts.Add((new(150, -70), new(430, 130)));
        return parts;
    }

    public override Vector2 Gate => new(8, 215);

    // From the foot of the steps and off to Rot, gone in the grass after some 65 metres; from it to the foot of the watch post's stairs and the bunkhouse's.
    public override IReadOnlyList<Track> Tracks(IReadOnlySet<string> built, IReadOnlyList<Vector2> way, float worn)
    {
        Vector2 foot = new(3, 140), bend = Gate;
        Track main = way.Count > 1 ? new(Track.Trodden([foot, new(-2, 180), .. way], 650), worn, 0, 470, Thinning: true) : new([foot, new(-2, 180), bend], worn, worn / 2, 75);
        List<Track> tracks = [main];
        if (built.Contains(Upgrades.Watch)) tracks.Add(new([bend, new(-42, 218), new(-88, 204)], worn * 0.85f, worn * 0.8f, 97));
        if (built.Contains(Upgrades.Bunk)) tracks.Add(new([new(3, 195), new(70, 188), new(150, 172), new(205, 150), Bunk.Foot - new Vector2(0, 26)], worn * 0.85f, worn * 0.8f, 270));
        return tracks;
    }

    public override IReadOnlyList<Vector3> Standing => Room;
    public override Vector3 Barkeep(bool second) => new(second ? 79 : 65, Floors[0], 0);
    public override Vector3 Visitor(bool second) => new(second ? 26 : 20, Floors[0], 2);
    public override IReadOnlyList<Vector3> Crowd(bool second)
    {
        float x = second ? 8 : 4;
        return [new(x + 18, Floors[0], 18), new(x + 20, Floors[0], -14), new(x, Floors[0], 10), new(x, Floors[0], -4)];
    }

    // Behind the counter, in the far corner and by the door (GangPages.Places).
    public override IReadOnlyList<(float X, float Z, float Yaw)> Hides(bool second) => second ? [(80, 22, 12), (-95, 16, 30), (-10, 46, 8)] : [(64, 24, 12), (-78, -26, 30), (-10, 38, 8)];
    public override float BarkeepYaw(bool second) => 270;
    public override Vector3 Reader(bool second) => new(second ? 63 : 49, Floors[0], 26);
    public override Footing Footing => new(new(-150, -100), new(210, 200), 210, 100, 50, 8, new(3, 142), 30, 12, new(135, 105));

    public override IReadOnlyList<Piece> Of(bool second, IReadOnlySet<string> done)
    {
        var pieces = new List<Piece>();
        if (second) Inn(pieces, done);
        else Hall(pieces, done);
        Terrace(pieces, second, done);
        Bunkhouse.AtSwamp(pieces, done);
        return [.. pieces.Select(p => Rats.TryGetValue(p.Record, out string? rat) ? p with { Record = rat } : p)];
    }

    // The same pictures as in the Hub, of the rat.
    static readonly Dictionary<string, string> Rats = new()
    {
        [BarRecords.Sketch] = BarRecords.RatSketch, [BarRecords.PlainPortrait] = BarRecords.RatPlain, [BarRecords.FramedPortrait] = BarRecords.RatFramed,
        [BarRecords.Board] = BarRecords.RatBoard,
    };

    /// <summary>
    /// The counter across the right end with the shelf behind it. The way in behind it is round its front end.
    /// </summary>
    static void Counter(List<Piece> to, IReadOnlySet<string> done, float x, float shelf) => to.AddRange([
        BarLayout.CounterAt(done, x, 0, 90), BarLayout.LedgerAt(done, x, 13, 285), new("shelf", BarRecords.Shelf, shelf, 0, 180),
        new("stool-1", BarRecords.Stool, x - 14, -12, 90, Seat: true), new("stool-2", BarRecords.Stool, x - 14, -2, 90, Seat: true),
        new("stool-3", BarRecords.Stool, x - 14, 8, 90, Seat: true),
    ]);

    static void Hall(List<Piece> to, IReadOnlySet<string> done)
    {
        Counter(to, done, 52, 80);
        to.AddRange([
            BarLayout.PortraitAt(done, 0, -42, 0, 14),
            new("lamp", BarRecords.CeilingLamp, 38, 6, Lift: 41), new("lamp-2", BarRecords.CeilingLamp, -40, 0, Lift: 41), new("lamp-3", BarRecords.CeilingLamp, 0, 12, Lift: 41),
        ]);

        if (!done.Contains(Upgrades.Junk))
            to.AddRange([
                new("junk-1", BarRecords.BrokenBarrel, -66, -18, 20), new("junk-2", BarRecords.BrokenChest, -34, -33, 75), new("junk-3", BarRecords.BrokenCrate, -46, 28, 130),
                new("junk-4", BarRecords.BrokenBarrel, 24, -33, 250),
            ]);
        if (done.Contains(Upgrades.Lamps))
            to.AddRange([new("gas-1", BarRecords.GasLamp, 68, 22, Lift: -10), new("gas-2", BarRecords.GasLamp, -68, 12, Lift: -10), new("gas-3", BarRecords.GasLamp, 14, -20, Lift: -10)]);
        if (done.Contains(Upgrades.Cards)) to.AddRange(BarLayout.CardTable(-74, -2));
        if (done.Contains(Upgrades.Barrels)) to.AddRange([new("barrels", BarRecords.BarrelRack, 58, -32), new("barrel-small", BarRecords.SmallBarrel, 79, 21)]);

        if (done.Contains(Upgrades.Benches))
            to.AddRange([
                new("table", BarRecords.LongTable, -32, 24), new("seat-1", BarRecords.Bench, -32, 14, 0, Seat: true), new("seat-2", BarRecords.Bench, -32, 35, 180, Seat: true),
                new("table-2", BarRecords.LongTable, -44, -20, 90), new("seat-3", BarRecords.Bench, -55, -20, 90, Seat: true), new("seat-4", BarRecords.Bench, -34, -20, 270, Seat: true),
                new("table-3", BarRecords.LongTable, 0, -25), new("seat-5", BarRecords.Bench, 0, -35, 0, Seat: true), new("seat-6", BarRecords.Bench, 0, -14, 180, Seat: true),
            ]);
        else if (done.Contains(Upgrades.Booths))
            to.AddRange([
                new("table", BarRecords.SmallTable, -34, 28), new("seat-1", BarRecords.Box, -34, 19, 0, Seat: true), new("seat-2", BarRecords.Box, -34, 37, 180, Seat: true),
                new("wall-1", BarRecords.Partition, -20, 28, 90),
                new("table-2", BarRecords.SmallTable, -44, -26), new("seat-3", BarRecords.Box, -44, -35, 0, Seat: true), new("seat-4", BarRecords.Box, -44, -17, 180, Seat: true),
                new("wall-2", BarRecords.Partition, -26, -28, 90),
                new("table-3", BarRecords.SmallTable, 0, -28), new("seat-5", BarRecords.Box, 0, -19, 180, Seat: true),
            ]);
        else if (done.Contains(Upgrades.Table))
            to.AddRange([
                new("table", BarRecords.RoundTable, -36, 20), new("seat-1", BarRecords.Stool, -52, 20, 90, Seat: true), new("seat-2", BarRecords.Stool, -20, 20, 270, Seat: true),
            ]);
    }

    // Nothing stands left of -26 and behind -20 downstairs near the stairs' foot, nor upstairs right of the stairwell where they come out.
    static void Inn(List<Piece> to, IReadOnlySet<string> done)
    {
        Counter(to, done, 66, 90);
        to.AddRange([
            BarLayout.PortraitAt(done, 104.7f, 0, 270, 25),
            new("lamp", BarRecords.CeilingLamp, 50, 6, Lift: 47), new("lamp-2", BarRecords.CeilingLamp, -36, 16, Lift: 47), new("lamp-3", BarRecords.CeilingLamp, 10, 8, Lift: 47),
            new("lamp-4", BarRecords.CeilingLamp, -80, 0, Lift: 47),
        ]);
        if (done.Contains(Upgrades.Lamps))
            to.AddRange([new("gas-1", BarRecords.GasLamp, 82, 26, Lift: -9), new("gas-2", BarRecords.GasLamp, -80, 18, Lift: -9), new("gas-3", BarRecords.GasLamp, 34, -30, Lift: -9)]);
        if (done.Contains(Upgrades.Cards)) to.AddRange(BarLayout.CardTable(-82, -4));
        if (done.Contains(Upgrades.Barrels)) to.AddRange([new("barrels", BarRecords.BarrelRack, 70, -36), new("barrel-small", BarRecords.SmallBarrel, 93, 20)]);

        if (done.Contains(Upgrades.Benches))
            to.AddRange([
                new("table", BarRecords.LongTable, 37, 36), new("seat-1", BarRecords.Bench, 37, 26, 0, Seat: true), new("seat-2", BarRecords.Bench, 37, 47, 180, Seat: true),
                new("table-2", BarRecords.LongTable, -36, 7, 90), new("seat-3", BarRecords.Bench, -47, 7, 90, Seat: true), new("seat-4", BarRecords.Bench, -26, 7, 270, Seat: true),
                new("table-3", BarRecords.LongTable, -32, 37), new("seat-5", BarRecords.Bench, -32, 27, 0, Seat: true), new("seat-6", BarRecords.Bench, -32, 47.5f, 180, Seat: true),
            ]);
        else if (done.Contains(Upgrades.Booths))
            to.AddRange([
                new("table", BarRecords.SmallTable, 42, 36), new("seat-1", BarRecords.Box, 42, 27, 0, Seat: true), new("seat-2", BarRecords.Box, 42, 45, 180, Seat: true),
                new("wall-1", BarRecords.Partition, 29, 36, 90),
                new("table-2", BarRecords.SmallTable, -36, 37), new("seat-3", BarRecords.Box, -36, 28, 0, Seat: true), new("seat-4", BarRecords.Box, -36, 46, 180, Seat: true),
                new("wall-2", BarRecords.Partition, -22, 36, 90),
                new("table-3", BarRecords.SmallTable, -36, 4), new("seat-5", BarRecords.Box, -36, 13, 180, Seat: true),
            ]);
        else
            to.AddRange([
                new("table", BarRecords.RoundTable, 40, 39), new("seat-1", BarRecords.Stool, 24, 39, 90, Seat: true), new("seat-2", BarRecords.Stool, 56, 39, 270, Seat: true),
                new("table-2", BarRecords.RoundTable, -36, 14), new("seat-3", BarRecords.Stool, -52, 14, 90, Seat: true), new("seat-4", BarRecords.Stool, -20, 14, 270, Seat: true),
            ]);

        if (done.Contains(Upgrades.Fans)) to.AddRange([new("fan-1", BarRecords.Fan, 24, -8, Lift: 47), new("fan-2", BarRecords.Fan, 62, 0, Floor: 1, Lift: 35)]);
        if (done.Contains(Upgrades.Stove)) to.Add(new("stove", BarRecords.Stove, -57, 44, 180));
        if (done.Contains(Upgrades.Boards))
            to.AddRange([
                .. BarLayout.Armed(new("board-1", BarRecords.WeaponBoard, -103.5f, 0, 90), BarRecords.Katana, BarRecords.Chopper),
                .. BarLayout.Armed(new("board-2", BarRecords.WeaponBoard, 103.5f, 0, 270, 1), BarRecords.Sabre, BarRecords.Cleaver),
            ]);

        // The round end's wall turns there, and the shelf with it.
        if (done.Contains(Upgrades.TopShelf)) to.Add(new("top-shelf", BarRecords.TopShelf, 93, -26, 210));
        if (done.Contains(Upgrades.Upstairs))
            to.AddRange([
                new("up-table", BarRecords.RoundTable, 64, -26, Floor: 1), new("up-seat-1", BarRecords.Stool, 48, -26, 90, 1, Seat: true), new("up-seat-2", BarRecords.Stool, 80, -26, 270, 1, Seat: true),
                new("up-table-2", BarRecords.RoundTable, 64, 26, Floor: 1), new("up-seat-3", BarRecords.Stool, 48, 26, 90, 1, Seat: true), new("up-seat-4", BarRecords.Stool, 80, 26, 270, 1, Seat: true),
                new("up-lamp", BarRecords.CeilingLamp, 44, -8, Floor: 1, Lift: 35), new("up-lamp-2", BarRecords.CeilingLamp, 84, 6, Floor: 1, Lift: 35),
            ]);

        // The wrestler looks to the stairs. The lamp hangs behind, as in the House.
        if (done.Contains(Upgrades.Wrestling))
            to.AddRange([
                new("wrestling-table", BarRecords.SmallTable, 0, 14, Floor: 1), new(BarLayout.WrestlerSeat, BarRecords.Stool, 0, 24, 180, 1),
                new("wrestling-lamp", BarRecords.CeilingLamp, -13, 37, Floor: 1, Lift: 35),
            ]);

        // The player's own room, at the left end upstairs behind two lengths of wall.
        if (done.Contains(Upgrades.Room))
            to.AddRange([
                new("room-wall-1", BarRecords.Partition, -52, -36, 90, 1), new("room-wall-2", BarRecords.Partition, -52, 36, 90, 1),
                new("room-bed-1", BarRecords.Bed, -69, -35, Floor: 1), new("room-chest", BarRecords.Chest, -101, 5, 90, 1),
            ]);
        if (done.Contains(Upgrades.Beds)) to.Add(new("room-bed-2", BarRecords.Bed, -69, 35, Floor: 1));
        if (done.Contains(Upgrades.Storage)) to.AddRange([new("room-cabinet-1", BarRecords.Cabinet, -100, -13.5f, 90, 1), new("room-cabinet-2", BarRecords.Cabinet, -96, -25, 71, 1)]);
        if (done.Contains(Upgrades.Safe)) to.Add(new("room-safe", BarRecords.Safe, -96, 24, 109, 1));
        if (done.Contains(Upgrades.Furnishings))
            to.AddRange([new("room-rug", BarRecords.Rug, -78, 0, Floor: 1), new("room-lamp", BarRecords.CeilingLamp, -78, 0, Floor: 1, Lift: 35), new("room-board", BarRecords.WeaponBoard, -101.5f, 4, 90, 1, Lift: 14)]);
    }

    /// <summary>
    /// What stands on the deck: tables under the sheet instead of a canopy, and what the House has on its roof. The larger building's deck goes
    /// a little further out. The lit sign stands on the front of the sheet, which would hide it from above on the wall. The way to the steps at the right end stays open along the wall.
    /// </summary>
    static void Terrace(List<Piece> to, bool second, IReadOnlySet<string> done)
    {
        Piece On(string key, string record, float x, float z, float yaw = 0, float lift = 0, bool seat = false) => new(key, record, x, z, yaw, Lift: lift, On: Rests.Deck, Seat: seat);

        if (done.Contains(Upgrades.Sign)) to.AddRange([On("sign", BarRecords.Sign, second ? -2 : -9, second ? 94 : 89, 270, 56), On("sign-board", BarRecords.Board, second ? 38 : 37, second ? 98 : 92, lift: 9)]);
        if (done.Contains(Upgrades.LampPosts)) to.AddRange([new("post-1", BarRecords.LampPost, -24, 142, On: Rests.Ground), new("post-2", BarRecords.LampPost, 38, 142, On: Rests.Ground)]);
        if (done.Contains(Upgrades.Watch)) to.AddRange([Lookout.Tower, done.Contains(Upgrades.WatchCrossbow) ? Lookout.Crossbow with { Record = BarRecords.BetterCrossbow } : Lookout.Crossbow]);
        if (done.Contains(Upgrades.Canopy))
        {
            float z = second ? 80 : 74;
            to.AddRange([
                On("canopy-table", BarRecords.LongTable, -36, z), On("canopy-seat-1", BarRecords.Bench, -36, z - 10, seat: true), On("canopy-seat-2", BarRecords.Bench, -36, z + 10.5f, 180, seat: true),
                On("canopy-barrel", BarRecords.SmallBarrel, -72, z - 10), On("canopy-seat-3", BarRecords.Stool, -72, z - 19, seat: true), On("canopy-seat-4", BarRecords.Stool, -63, z - 10, 270, seat: true),
                On("canopy-barrel-2", BarRecords.SmallBarrel, second ? 68 : 56, z + 3), On("canopy-seat-5", BarRecords.Stool, second ? 59 : 47, z + 3, 90, seat: true),
                On("canopy-seat-6", BarRecords.Stool, second ? 77 : 65, z + 1, 270, seat: true),
            ]);
        }

        if (!second) return;
        if (done.Contains(Upgrades.Crossbow)) to.Add(On("roof-crossbow", BarRecords.MountedCrossbow, 38, 84));
        if (done.Contains(Upgrades.SecondCrossbow)) to.Add(On("roof-crossbow-2", BarRecords.MountedCrossbow, -92, 58, 315));
        if (done.Contains(Upgrades.Chairs))
            to.AddRange([On("roof-chair-1", BarRecords.Box, -118, -8, 270), On("roof-chair-2", BarRecords.Box, -118, 8, 270), On("roof-barrel", BarRecords.SmallBarrel, -118, 0)]);
    }
}
