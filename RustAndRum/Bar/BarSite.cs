using System.Numerics;
using Meitou.Data.Gameplay.Construction;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Population;

namespace RustAndRum.Bar;

/// <summary>
/// The bar in the world: finds its spot outside The Hub, puts it up, and keeps the building and every piece in it as the books say. The books' clock
/// builds it: no materials, no builders. Everything is decided anew at each step, so a load, a loss or a skipped day puts itself right.
/// </summary>
sealed class BarSite(PopulationData data, ConstructionSystem construction, Action<SimCommand> enqueue, Action<string> log)
{
    const string Hub = "18919-Newwworld.mod";

    /// <summary>
    /// How much of the shell a wreck shows, and what the House starts from.
    /// </summary>
    const float WreckShare = 0.3f, HouseShare = 0.4f;

    /// <summary>
    /// Kept this far from every place but The Hub: a working bar, Rebel Base, stands about 480 m north of it.
    /// </summary>
    internal const float Clear = 2500;

    const float Nearest = 2650, Furthest = 3800;

    readonly Dictionary<string, string> _pieces = new(StringComparer.Ordinal);
    Vector3 _at;
    float _yaw;
    string _said = "";
    bool _asked;

    /// <summary>
    /// The building's id, or "" before it stands.
    /// </summary>
    public string Id { get; private set; } = "";

    /// <summary>
    /// The ids of the pieces by their place in the bar.
    /// </summary>
    public IReadOnlyDictionary<string, string> Pieces => _pieces;

    /// <summary>
    /// Whether the building stands finished in the shape the books say, so that people can come in.
    /// </summary>
    public bool Ready { get; private set; }

    /// <summary>
    /// The Hub's index among the world's places; -1 when it is not in this world.
    /// </summary>
    public int HubIndex => data.Sites.FirstOrDefault(s => s.Record.Id == Hub)?.Index ?? -1;

    public BuildSite? Find(World world) => Id.Length > 0 ? world.Buildings.Find(Id) : null;

    /// <summary>
    /// A point of the building's own measure in the world.
    /// </summary>
    public static Vector3 Out(BuildSite site, Vector3 local) => site.Position + Vector3.Transform(local, site.Rotation);

    /// <summary>
    /// Brings the bar in line with <paramref name="books"/>. Returns the building, or null while it can't stand yet.
    /// </summary>
    public BuildSite? Step(World world, BarState books)
    {
        Ready = false;
        if (Stand(world) is not { } site) return null;

        Own(world, site, books.Stage != BarStage.ForSale);
        bool house = books.Stage == BarStage.House || books.Work == BarState.RaiseHouse;
        string shape = house ? BarRecords.House : BarRecords.Dive;
        double done = books.WorkShare(world.GameHours);
        if (site.Record != shape)
        {
            foreach (string key in _pieces.Keys.ToList()) if (!key.StartsWith("post", StringComparison.Ordinal) && !key.StartsWith("canopy", StringComparison.Ordinal)) TakeOut(key);
            if (InTheWay(world, site, done)) return site;

            Reshape(world, site, shape);
        }

        float share = books.Work == BarState.RaiseHouse ? Between(HouseShare, done) : books.Stage is BarStage.Dive or BarStage.House ? 1
            : books.Work == BarState.RaiseDive ? Between(WreckShare, done) : WreckShare;
        Build(world, site, share);
        Ready = site.Complete && books.Open;
        if (Ready) Furnish(world, site, BarLayout.Of(house, books.Done));
        return site;
    }

    static float Between(float from, double done) => from + (1 - from) * (float)Math.Min(done, 0.99);

    void Once(string line)
    {
        if (line == _said) return;
        _said = line;
        log(line);
    }

    #region The spot

    /// <summary>
    /// The building, put up first when there is none.
    /// </summary>
    BuildSite? Stand(World world)
    {
        if (Find(world) is { } there)
        {
            if (Vector3.Distance(there.Position, _at) > 3 || !Turned(there.Rotation, Turn(_yaw)))
                enqueue(new MoveBuilding(there.Id, _at, Turn(_yaw)) { Tick = 0 });
            return there;
        }

        if (data.Sites.FirstOrDefault(s => s.Record.Id == Hub)?.Position is not { } hub) { Once("The Hub is not in this world: no bar"); return null; }
        if (!Players(world).Any(p => Flat(p, hub) < 9000)) return null;

        bool again = Id.Length > 0;
        if (!again && !Look(world, hub)) return null;

        if (construction.PlaceSites(world, [new(BarRecords.Dive, _at, Turn(_yaw))], complete: false) is not [{ } site])
        {
            Once($"the bar was refused at {_at:0}");
            return null;
        }

        Id = site.Id;
        _pieces.Clear();
        log($"the bar {(again ? "was gone and stands again" : "stands")} at {_at:0}, {Away(hub, _at)}, site {Id}");
        if (!again) world.Post($"There is a wrecked bar {Away(hub, _at)}, with an old man outside it.");
        return site;
    }

    static string Away(Vector3 hub, Vector3 at)
    {
        string[] names = ["south", "south-east", "east", "north-east", "north", "north-west", "west", "south-west"];
        int k = (int)MathF.Round(MathF.Atan2(at.X - hub.X, at.Z - hub.Z) / (MathF.PI / 4));
        return $"{MathF.Round(Flat(hub, at) / 100) * 10:0} metres {names[(k + 8) % 8]} of The Hub";
    }

    /// <summary>
    /// Finds the flattest open ground round The Hub that is clear of other places, the bar facing The Hub; nearer first among equals. False while
    /// too little of the ground has loaded, or when none will do.
    /// </summary>
    bool Look(World world, Vector3 hub)
    {
        const int around = 48;
        var walk = world.Walkability;
        var spots = new List<(float Radius, float Angle, Vector2 At)>();
        for (float r = Nearest; r <= Furthest; r += 100)
            for (int k = 0; k < around; k++)
            {
                float a = k * MathF.Tau / around;
                var at = new Vector2(hub.X + r * MathF.Sin(a), hub.Z + r * MathF.Cos(a));
                if (data.Sites.All(o => o.Record.Id == Hub || Flat(o.Position, new(at.X, 0, at.Y)) >= Clear)) spots.Add((r, a, at));
            }

        int waiting = spots.Count(s => walk.AwaitsMesh(s.At.X, s.At.Y));
        if (waiting > spots.Count / 3) { Once("waiting for the ground round The Hub to load"); return false; }

        (float Score, Vector3 At, float Yaw)? best = null;
        foreach (var (r, a, at) in spots)
        {
            float yaw = a + MathF.PI;
            if (Ground(walk, at, yaw) is not { } ground) continue;

            float score = ground.High - ground.Low + (r - Nearest) / 200;
            if (best is null || score < best.Value.Score) best = (score, new(at.X, ground.Floor, at.Y), yaw);
        }

        if (best is not { } found) { Once("no open ground for the bar round The Hub"); return false; }

        (_at, _yaw) = (found.At, found.Yaw);
        log($"spot {found.At:0}, unevenness {found.Score:0.0}, {waiting} of {spots.Count} not loaded");
        return true;
    }

    /// <summary>
    /// The ground under the bar, its steps and the canopy beside it: its lowest and highest, and the height the building stands at so that no
    /// earth comes through its floor. Null when some of it is not open ground.
    /// </summary>
    static (float Low, float High, float Floor)? Ground(IWalkability walk, Vector2 at, float yaw)
    {
        var turn = Turn(yaw);
        float low = float.MaxValue, high = float.MinValue, under = float.MinValue;
        for (float x = -150; x <= 330; x += 30)
            for (float z = -100; z <= 200; z += 30)
            {
                var p = Vector3.Transform(new Vector3(x, 0, z), turn);
                float px = at.X + p.X, pz = at.Y + p.Z;
                if (walk.AwaitsMesh(px, pz)) return null;

                float y = walk.TerrainHeight(px, pz);
                if (!walk.IsWalkable(px, pz) || MathF.Abs(walk.GroundHeight(px, pz) - y) > 8) return null;

                (low, high) = (MathF.Min(low, y), MathF.Max(high, y));
                if (x <= 120 && z <= 80) under = MathF.Max(under, y);
            }

        return (low, high, under - 3);
    }

    static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));

    static Quaternion Turn(float yaw) => Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);

    static bool Turned(Quaternion a, Quaternion b) => MathF.Abs(Quaternion.Dot(a, b)) > 0.9995f;

    static IEnumerable<Vector3> Players(World world)
    {
        var table = world.Characters;
        for (int i = 0; i < table.HighWater; i++)
            if (table.Next[i].Alive && table.Cold(i) is { IsPlayer: true }) yield return table.Next[i].Position;
    }

    /// <summary>
    /// Whether anyone of the player's is within <paramref name="reach"/> of the bar.
    /// </summary>
    public bool PlayerNear(World world, float reach) => Players(world).Any(p => Flat(p, _at) < reach);

    #endregion

    #region The building

    /// <summary>
    /// Nobody's until it is sold, the player's after. It is marked as the town's own either way: that keeps the panel's Dismantle and Upgrade off it.
    /// </summary>
    static void Own(World world, BuildSite site, bool sold)
    {
        int owner = sold ? world.Player.Faction : -1;
        if (site.TownBuilt && site.InNoTown && site.Owner == owner) return;

        (site.TownBuilt, site.InNoTown, site.Owner) = (true, true, owner);
        world.Buildings.Changed();
    }

    /// <summary>
    /// Whether somebody stands where the new walls go. The squad is asked to leave; strangers hold the work up for its first tenth only.
    /// </summary>
    bool InTheWay(World world, BuildSite site, double done)
    {
        var table = world.Characters;
        var back = Quaternion.Inverse(site.Rotation);
        bool squad = false, anyone = false;
        for (int i = 0; i < table.HighWater; i++)
        {
            if (!BarPeople.Lives(world, i) || table.Cold(i) is not { } cold) continue;

            var local = Vector3.Transform(table.Next[i].Position - site.Position, back);
            if (MathF.Abs(local.X) > 112 || MathF.Abs(local.Z) > 78 || MathF.Abs(local.Y) > 200) continue;
            anyone = true;
            squad |= cold.IsPlayer;
        }

        if (squad && !_asked) world.Post("The crew can't start with your squad in the bar. Get everybody out.");
        _asked = squad;
        return squad || anyone && done < 0.1;
    }

    /// <summary>
    /// Makes the building the other shape in its place, unfinished, as the game's own upgrade does.
    /// </summary>
    void Reshape(World world, BuildSite site, string record)
    {
        if (construction.Data(record) is not { } shape) { Once($"no record {record}"); return; }

        (site.Record, site.Name, site.Target, site.Rate) = (shape.Id, shape.Name, shape.Target, shape.Rate);
        (site.Materials, site.Complete, site.Upgrading) = ([], false, true);
        world.Buildings.Changed();
        log($"the building is now {record}");
    }

    static void Build(World world, BuildSite site, float share)
    {
        // Cats and the clock build it: with no materials asked for nobody hauls, and paused nobody builds.
        if (site.Materials.Length > 0) site.Materials = [];
        if (share >= 1)
        {
            if (site.Complete) return;
            (site.Progress, site.Complete, site.Upgrading, site.Paused) = (site.Target, true, false, false);
            world.Buildings.Changed();
            return;
        }

        bool changed = site.Complete;
        (site.Complete, site.Paused, site.Progress) = (false, true, site.Target * share);
        if (changed) world.Buildings.Changed();
        else world.Buildings.Touch();
    }

    #endregion

    #region The pieces

    /// <summary>
    /// Takes out what shouldn't be there, puts back what was moved and puts in what is missing.
    /// </summary>
    void Furnish(World world, BuildSite site, IReadOnlyList<Piece> wanted)
    {
        var by = wanted.ToDictionary(p => p.Key, StringComparer.Ordinal);
        var freed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (key, id) in _pieces.ToList())
        {
            if (world.Buildings.Find(id) is not { } there) _pieces.Remove(key);
            else if (!by.TryGetValue(key, out var piece) || piece.Record != there.Record)
            {
                TakeOut(key);
                freed.Add(key);
            }
            else if (PlanOf(world, site, piece) is { } plan && (Vector3.Distance(plan.Position, there.Position) > 3 || !Turned(plan.Rotation, there.Rotation) || there.Parent != plan.Parent))
                enqueue(new MoveBuilding(id, plan.Position, plan.Rotation, plan.Floor, plan.Parent, plan.Outside) { Tick = 0 });
        }

        // A piece in another's place waits for the next step, when the other is gone.
        var plans = wanted.Where(p => !_pieces.ContainsKey(p.Key) && !freed.Contains(p.Key) && construction.Data(p.Record) is not null)
            .Select(p => (p.Key, Plan: PlanOf(world, site, p))).Where(p => p.Plan is not null).ToList();
        if (plans.Count == 0) return;

        var made = construction.PlaceSites(world, [.. plans.Select(p => p.Plan!)], complete: true);
        for (int i = 0; i < made.Length; i++)
        {
            if (made[i] is not { } piece) { Once($"{plans[i].Key} was refused"); continue; }

            // The ledger's own: not to be taken apart.
            (piece.TownBuilt, piece.InNoTown) = (true, true);
            _pieces[plans[i].Key] = piece.Id;
        }
        world.Buildings.Changed();
        log($"put in {string.Join(", ", plans.Select(p => p.Key))}");
    }

    static PlannedBuilding? PlanOf(World world, BuildSite site, Piece piece)
    {
        var turn = site.Rotation * Turn(piece.Yaw * MathF.PI / 180);
        if (piece.On != Rests.Ground)
            return new(piece.Record, Out(site, new(piece.X, BarLayout.FloorAt[piece.Floor] + piece.Lift, piece.Z)), turn, piece.Floor, site.Id, Outside: piece.On == Rests.Wall);

        var at = Out(site, new(piece.X, 0, piece.Z));
        if (world.Walkability.AwaitsMesh(at.X, at.Z)) return null;

        at.Y = world.Walkability.TerrainHeight(at.X, at.Z) + piece.Lift;
        return new(piece.Record, at, turn);
    }

    void TakeOut(string key)
    {
        if (_pieces.Remove(key, out string? id)) enqueue(new DebugRemovePlayerBuilding(id) { Tick = 0 });
    }

    #endregion

    #region Saves

    public void Write(BinaryWriter w)
    {
        w.Write(Id);
        w.Write(_at.X);
        w.Write(_at.Y);
        w.Write(_at.Z);
        w.Write(_yaw);
        w.Write(_pieces.Count);
        foreach (var (key, id) in _pieces.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            w.Write(key);
            w.Write(id);
        }
    }

    public void Read(BinaryReader r)
    {
        Id = r.ReadString();
        _at = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        _yaw = r.ReadSingle();
        _pieces.Clear();
        for (int n = r.ReadInt32(); n > 0; n--) _pieces[r.ReadString()] = r.ReadString();
    }

    #endregion
}
