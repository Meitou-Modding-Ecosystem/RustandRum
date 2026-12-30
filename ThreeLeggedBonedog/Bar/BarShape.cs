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
    /// Room outside for mercenaries who find no seat.
    /// </summary>
    public abstract IReadOnlyList<Vector3> Standing { get; }

    public abstract Vector3 Barkeep(bool second);
    public abstract float BarkeepYaw(bool second);

    /// <summary>
    /// Where somebody stands to read the ledger.
    /// </summary>
    public abstract Vector3 Reader(bool second);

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
    public override IReadOnlyList<Piece> Of(bool second, IReadOnlySet<string> done) => BarLayout.Of(second, done);
    public override Footing Footing => new(new(-150, -100), new(330, 200), 120, 80, 47, 3, new(BarLayout.Post.X, 122), 33, 4, new(82, 70));
}

/// <summary>
/// The swamp's: a hall on a deck three metres up, and the same with a floor above. The hall is 187 x 82 inside with round ends, its door in the
/// front wall at x 3 and its floor at 30. The larger one is 218 x 103, its door at x 9, its stairs along the back from x -41 to 12 and its upper
/// floor at 78. Both have a terrace with a sheet over it in front, from z 50 to 90, steps down from its middle to z 140 and more at the right end.
/// </summary>
sealed class SwampShape : BarShape
{
    static readonly float[] Floors = [30, 78, 108];
    static readonly Vector3[] Room = [new(60, 0, 150), new(76, 0, 160), new(60, 0, 172), new(-50, 0, 150), new(-66, 0, 160), new(-50, 0, 172)];

    public override string First => BarRecords.SwampBar;
    public override string Second => BarRecords.SwampInn;
    public override IReadOnlyList<float> FloorAt => Floors;
    public override Vector3 Post => new(3, 0, 172);
    public override Vector3 Doorside => new(-32, 0, 66);
    public override float? Deck => Floors[0];
    public override IReadOnlyList<Vector3> Standing => Room;
    public override Vector3 Barkeep(bool second) => second ? new(75, Floors[0], 0) : new(20, Floors[0], -29);
    public override float BarkeepYaw(bool second) => second ? 270 : 0;
    public override Vector3 Reader(bool second) => second ? new(52, Floors[0], 24) : new(-10, Floors[0], -16);
    public override Footing Footing => new(new(-150, -100), new(210, 200), 210, 100, 50, 8, new(3, 142), 30, 12, new(135, 105));

    public override IReadOnlyList<Piece> Of(bool second, IReadOnlySet<string> done) => second
        ? [
            new("counter", BarRecords.PlankCounter, 62, 8.8f, 90, Lift: 4.9f), new("ledger", BarRecords.Ledger, 62, 14, 285, Lift: 13.3f), new("shelf", BarRecords.Shelf, 86, 0, 180),
            new("lamp", BarRecords.CeilingLamp, 30, 8, Lift: 44), new("lamp-2", BarRecords.CeilingLamp, -40, 8, Lift: 44),
        ]
        : [
            new("counter", BarRecords.PlankCounter, 26.8f, -18, 180, Lift: 4.9f), new("ledger", BarRecords.Ledger, 5, -18, 195, Lift: 13.3f), new("shelf", BarRecords.Shelf, 20, -38, 90),
            new("lamp", BarRecords.CeilingLamp, 40, 6, Lift: 44), new("lamp-2", BarRecords.CeilingLamp, -40, 6, Lift: 44),
        ];
}
