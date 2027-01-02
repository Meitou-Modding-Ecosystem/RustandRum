using System.Numerics;
using Meitou.Data.Gameplay.Construction;
using Meitou.Data.World;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Population;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// A bar in the world: finds its spot outside its town, puts it up, and keeps the building and every piece in it as the books say. The books' clock
/// builds it: no materials, no builders. Everything is decided anew at each step, so a load, a loss or a skipped day puts itself right.
/// </summary>
sealed class BarSite(BarPlace place, PopulationData data, ConstructionSystem construction, Action<SimCommand> enqueue, Action<string> log)
{
    /// <summary>
    /// How much of the shell a wreck shows, and what the House starts from.
    /// </summary>
    const float WreckShare = 0.3f, HouseShare = 0.4f;

    /// <summary>
    /// Kept this far from every place but The Hub: a working bar, Rebel Base, stands about 480 m north of it.
    /// </summary>
    internal const float Clear = 2500;

    /// <summary>
    /// The Hub's walls end 80 m to the east and west of its middle, and 150 m to the north and south.
    /// </summary>
    internal const float Nearest = 1700, Furthest = 3400;

    /// <summary>
    /// A little over the height of the world's water: no bar stands in it.
    /// </summary>
    const float Dry = WorldWater.Height + 4;

    /// <summary>
    /// How many looks it waits for the last of the ground, about a minute at the game's own speed.
    /// </summary>
    const int Patience = 60;

    /// <summary>
    /// Everything of a bar stands this near its middle.
    /// </summary>
    const float Yard = 500;

    readonly Dictionary<string, string> _pieces = new(StringComparer.Ordinal);
    Vector3 _at;
    float _yaw;
    int _looks;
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
    /// The town's index among the world's places; -1 when it is not in this world.
    /// </summary>
    public int TownIndex => data.Sites.FirstOrDefault(s => s.Record.Id == place.Town)?.Index ?? -1;

    public BuildSite? Find(World world) => Id.Length > 0 ? world.Buildings.Find(Id) : null;

    /// <summary>
    /// A point of the building's own measure in the world.
    /// </summary>
    public static Vector3 Out(BuildSite site, Vector3 local) => site.Position + Vector3.Transform(local, site.Rotation);

    /// <summary>
    /// A piece that is there for a while: the parcel, where it is hidden.
    /// </summary>
    public Piece? Extra { get; set; }

    /// <summary>
    /// Brings the bar in line with <paramref name="books"/>. Returns the building, or null while it can't stand yet.
    /// </summary>
    public BuildSite? Step(World world, BarState books)
    {
        Ready = false;
        if (Stand(world) is not { } site) return null;

        Wear(world, books);
        Own(world, site, books.Stage != BarStage.ForSale);
        bool house = books.Stage == BarStage.House || books.Work == BarState.RaiseHouse;
        string shape = house ? place.Shape.Second : place.Shape.First;
        double done = books.WorkShare(world.GameHours);
        if (site.Record != shape)
        {
            foreach (string key in _pieces.Keys.ToList()) if (!place.Shape.Stays(key)) TakeOut(key);
            if (InTheWay(world, site, starting: books.Work == BarState.RaiseHouse && done < 0.1)) return site;

            Reshape(world, site, shape);
        }

        float share = books.Work == BarState.RaiseHouse ? Between(HouseShare, done) : books.Stage is BarStage.Dive or BarStage.House ? 1
            : books.Work == BarState.RaiseDive ? Between(WreckShare, done) : WreckShare;
        Build(world, site, share);
        Ready = site.Complete && books.Open;
        if (Ready) Furnish(world, site, place.Shape.Between(house, books.Done, books.Coming, (float)Math.Min(done, 0.99)), Extra);
        return site;
    }

    /// <summary>
    /// The maps of the running world, for the trees; null in a world without.
    /// </summary>
    public ModMaps? Maps { get; init; }

    MapPatch? _ground;
    Task<Func<int, int, uint?>>? _reading;
    (Vector3 At, float Yaw, string Built)? _laid;
    volatile Matrix4x4[] _boards = [];

    /// <summary>
    /// Where the boards over the mud lie, for the frame to draw; replaced whole.
    /// </summary>
    public IReadOnlyList<Matrix4x4> Boards => _boards;

    /// <summary>
    /// Keeps trees off where the bar's buildings stand or are going up, and wears the tracks to them: faint ones while the bar is a wreck for sale. A save brings
    /// the patch back; it is laid again only when something is built, or the bar stands elsewhere.
    /// </summary>
    void Wear(World world, BarState books)
    {
        if (Maps is not { } maps || data.Sites.FirstOrDefault(s => s.Record.Id == place.Town)?.Position is not { } hub) return;

        var built = books.Coming;
        bool sale = books.Stage == BarStage.ForSale;
        var now = (_at, _yaw, $"{sale} {built.Contains(Upgrades.Watch)} {built.Contains(Upgrades.Bunk)}");
        if (_laid == now || place.Shape.Treeless(built) is not { Count: > 0 } parts) return;

        var at = _at;
        _reading ??= Task.Run(() => Grounds.Read(at, 1200, log));
        if (!_reading.IsCompleted) return;

        if (_way is not { } known || known.At != _at || known.Yaw != _yaw)
        {
            if (Way(world, hub) is not { } found) return;
            _way = (_at, _yaw, found);
        }

        var tracks = place.Shape.Tracks(built, _way.Value.Line, sale ? 0.45f : 0.9f);
        string id = "trees-" + place.Key;
        var wanted = Grounds.Under(id, _at, _yaw, parts, tracks, _reading.Result, place.Shape.Overhanging(built));
        if (!Grounds.Same(_ground ?? maps.Find(MapKind.Paint, id), wanted))
        {
            if (!maps.Set(wanted)) return;
            log($"the ground round {place.Called}: {wanted.Columns} by {wanted.Rows} samples");
        }
        // Of a wreck's boards every other one is gone.
        _boards = [.. Grounds.Boards(_at, _yaw, tracks, world.Walkability.TerrainHeight).Where((_, i) => !sale || i % 2 == 0)];
        (_ground, _laid) = (wanted, now);
    }

    (Vector3 At, float Yaw, IReadOnlyList<Vector2> Line)? _way;
    int _wayTry;

    /// <summary>
    /// The way people walk from the bar to <paramref name="hub"/>, as far as the ground there is loaded, in the building's own measure: a track straight
    /// to the town ran into the foot of a tree as large as a hill. Null while it is still to be asked for; empty when there is none.
    /// </summary>
    IReadOnlyList<Vector2>? Way(World world, Vector3 hub)
    {
        const float enough = 700, wide = 30;
        const int tries = 40;
        var walk = world.Walkability;
        var gate = place.Shape.Gate;
        var from = _at + Vector3.Transform(new(gate.X, 0, gate.Y), Turn(_yaw));
        if (walk.AwaitsMesh(from.X, from.Z)) return null;

        from.Y = walk.GroundHeight(from.X, from.Z);
        hub.Y = walk.GroundHeight(hub.X, hub.Z);
        // For somebody broad, so that the boards keep clear of what the way goes round.
        var path = walk is IAgentWalkability agents ? agents.FindPath(from, hub, wide, default) : walk.FindPath(from, hub);
        var back = Quaternion.Conjugate(Turn(_yaw));
        List<Vector2> line = [gate];
        float length = 0;
        foreach (var point in path.Points.Take(path.Exact).Skip(1))
        {
            var local = Vector3.Transform(point - _at, back);
            Vector2 next = new(local.X, local.Z);
            length += Vector2.Distance(line[^1], next);
            line.Add(next);
            if (length >= enough) break;
        }
        if (length >= enough) { log($"the way from {place.Called}: {string.Join(" ", line.Select(p => $"{p.X:0},{p.Y:0}"))}"); return line; }
        if (++_wayTry < tries) return null;

        log($"no way found from {place.Called} to the town");
        return [];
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

        if (data.Sites.FirstOrDefault(s => s.Record.Id == place.Town)?.Position is not { } hub) { Once($"{place.TownName} is not in this world: no bar"); return null; }
        if (!Players(world).Any(p => Flat(p, hub) < 9000)) return null;

        bool again = Id.Length > 0;
        if ((again ? Put(world, _at, _yaw) : Look(world, hub)) is not { } site)
        {
            if (again) Once($"the bar was refused at {_at:0}");
            return null;
        }

        Id = site.Id;
        _pieces.Clear();
        log($"{place.Called} {(again ? "was gone and stands again" : "stands")} at {_at:0}, {Away(hub, _at)}, site {Id}");
        if (!again) world.Post($"There is a wrecked bar {Away(hub, _at)}, {place.Seen}.");
        return site;
    }

    string Away(Vector3 hub, Vector3 at)
    {
        string[] names = ["south", "south-east", "east", "north-east", "north", "north-west", "west", "south-west"];
        int k = (int)MathF.Round(MathF.Atan2(at.X - hub.X, at.Z - hub.Z) / (MathF.PI / 4));
        return $"{MathF.Round(Flat(hub, at) / 100) * 10:0} metres {names[(k + 8) % 8]} of {place.TownName}";
    }

    BuildSite? Put(World world, Vector3 at, float yaw) => construction.PlaceSites(world, [new(place.Shape.First, at, Turn(yaw))], complete: false)[0];

    /// <summary>
    /// Puts the bar on the best open ground round The Hub, facing it: level, about as high as The Hub, clear of other places and where the game lets
    /// anyone build (not in The Hub's own bounds, nor on a road). Null while too little of the ground has loaded, or when none will do.
    /// </summary>
    BuildSite? Look(World world, Vector3 hub)
    {
        const int around = 72;
        var walk = world.Walkability;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var spots = new List<(float Radius, float Angle, Vector2 At)>();
        for (float r = place.Nearest; r <= place.Furthest; r += 50)
            for (int k = 0; k < around; k++)
            {
                float a = k * MathF.Tau / around;
                var at = new Vector2(hub.X + r * MathF.Sin(a), hub.Z + r * MathF.Cos(a));
                if (data.Sites.All(o => o.Record.Id == place.Town || Flat(o.Position, new(at.X, 0, at.Y)) >= place.Clear)) spots.Add((r, a, at));
            }

        int waiting = spots.Count(s => walk.AwaitsMesh(s.At.X, s.At.Y));
        if (waiting > 0 && _looks++ < Patience || waiting > spots.Count / 3) { Once($"waiting for the ground round {place.TownName} to load"); return null; }

        var found = new List<(float Score, Vector3 At, float Yaw)>();
        foreach (var (r, a, at) in spots)
        {
            // Facing The Hub, or turned a little where the ground asks for it.
            for (int turn = -2; turn <= 2; turn++)
            {
                float yaw = a + MathF.PI + turn * MathF.PI / 6;
                if (Ground(world, at, yaw) is { } ground)
                    found.Add((ground.Uneven + (r - place.Nearest) / 200 + MathF.Abs(ground.Floor - hub.Y) / 5 + Math.Abs(turn), new(at.X, ground.Floor, at.Y), yaw));
            }
        }

        int refused = 0;
        foreach (var (score, at, yaw) in found.OrderBy(f => f.Score))
        {
            if (Put(world, at, yaw) is not { } site) { refused++; continue; }

            (_at, _yaw) = (at, yaw);
            log($"spot {at:0}, yaw {yaw:0.000}, score {score:0.0}, {found.Count} open, {refused} better ones refused, {waiting} of {spots.Count} not loaded, {clock.ElapsedMilliseconds} ms");
            return site;
        }

        Once($"no ground for the bar round {place.TownName}: {found.Count} open, all refused");
        return null;
    }

    /// <summary>
    /// How uneven the ground is under the bar and its steps, and a little of how uneven it is with the canopy's beside it, and the height the
    /// building stands at so that no earth comes through its floor. Null when some of it is not open ground,
    /// is under water, is on a road, or falls away further than the legs
    /// and the steps reach.
    /// </summary>
    (float Uneven, float Floor)? Ground(World world, Vector2 at, float yaw)
    {
        var walk = world.Walkability;
        var turn = Turn(yaw);
        float low = float.MaxValue, high = float.MinValue, barLow = float.MaxValue, barHigh = float.MinValue;
        float under = float.MinValue, legs = float.MaxValue;
        var need = place.Shape.Footing;
        for (float x = need.From.X; x <= need.To.X; x += 30)
            for (float z = need.From.Y; z <= need.To.Y; z += 30)
            {
                var p = Vector3.Transform(new Vector3(x, 0, z), turn);
                float px = at.X + p.X, pz = at.Y + p.Z;
                if (walk.AwaitsMesh(px, pz) || !walk.IsWalkable(px, pz)) return null;

                float y = walk.TerrainHeight(px, pz);
                if (y < Dry) return null;
                if (MathF.Abs(walk.GroundHeight(px, pz) - y) > 8) return null;

                (low, high) = (MathF.Min(low, y), MathF.Max(high, y));
                if (x <= need.Beside) (barLow, barHigh) = (MathF.Min(barLow, y), MathF.Max(barHigh, y));
                if (x <= need.Beside && z <= need.Front) (under, legs) = (MathF.Max(under, y), MathF.Min(legs, y));
            }

        if (data.Roads?.TooCloseToRoad(at, 100) == true) return null;

        float floor = under - need.Sink;
        var foot = Vector3.Transform(new Vector3(need.Step.X, 0, need.Step.Y), turn);
        float step = walk.TerrainHeight(at.X + foot.X, at.Y + foot.Z) - floor;
        if (legs < floor - need.Legs || step < -need.StepLow || step > need.StepHigh) return null;

        return (barHigh - barLow + (high - low) * 0.3f, floor);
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
    /// Whether somebody stands where the new walls go. The squad is asked to leave; strangers hold the work up while it is
    /// <paramref name="starting"/> only, and not once it is paid to be finished.
    /// </summary>
    bool InTheWay(World world, BuildSite site, bool starting)
    {
        var table = world.Characters;
        var back = Quaternion.Inverse(site.Rotation);
        string? squad = null;
        bool anyone = false;
        for (int i = 0; i < table.HighWater; i++)
        {
            if (!BarPeople.Lives(world, i) || table.Cold(i) is not { } cold) continue;

            var local = Vector3.Transform(table.Next[i].Position - site.Position, back);
            if (MathF.Abs(local.X) > place.Shape.Footing.Walls.X || MathF.Abs(local.Z) > place.Shape.Footing.Walls.Y || MathF.Abs(local.Y) > 200) continue;
            anyone = true;
            if (cold.IsPlayer) squad ??= cold.Name;
        }

        if (squad is not null && !_asked) world.Post($"The work can't start with {squad} in {place.Called} or up against its walls.");
        _asked = squad is not null;
        return _asked || anyone && starting;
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

    /// <summary>
    /// Bars of this place that are in nobody's books, and all that was put up with them: a game imported before the mod knew of importing had its bar
    /// left standing and a new wreck put up beside it. They are the player's to take apart from then on, cleared of everything but what
    /// somebody may keep things in. Whether there was any.
    /// </summary>
    public bool FreeLeftovers(World world)
    {
        if (data.Sites.FirstOrDefault(s => s.Record.Id == place.Town)?.Position is not { } hub) return false;

        bool Ours(BuildSite b) => Stray(world, b);
        var old = Strays(world, hub);
        if (old.Count == 0) return false;

        foreach (var b in world.Buildings.All.Where(b => Ours(b) && old.Any(o => Flat(o.Position, b.Position) < Yard)).ToList())
        {
            b.TownBuilt = false;
            if (old.Contains(b)) b.Name = "Old bar";
            // No building comes down with its furniture in it, and the bar has dozens of pieces.
            if (!old.Contains(b) && b.Record is not (BarRecords.Chest or BarRecords.Safe or BarRecords.Cabinet or BarRecords.WeaponBoard)) enqueue(new DebugRemovePlayerBuilding(b.Id) { Tick = 0 });
        }

        world.Buildings.Changed();
        log($"{old.Count} left from before an import, now the player's to dismantle");
        return true;
    }

    bool Stray(World world, BuildSite b) => b.TownBuilt && b.InNoTown && b.Owner == world.Player.Faction && b.Id != Id && !_pieces.ContainsValue(b.Id);

    List<BuildSite> Strays(World world, Vector3 hub) =>
        [.. world.Buildings.All.Where(b => Stray(world, b) && (b.Record == place.Shape.First || b.Record == place.Shape.Second) && Flat(b.Position, hub) < 9000)];

    /// <summary>
    /// Takes back a bar of the player's that is in nobody's books, in place of a wreck nobody has bought: whatever became of the books, what was built
    /// says how far it had come. The best one, when there are more. Null when there is none.
    /// </summary>
    public (BarStage Stage, IReadOnlyList<string> Done)? TakeBack(World world)
    {
        if (data.Sites.FirstOrDefault(s => s.Record.Id == place.Town)?.Position is not { } hub) return null;
        if (Strays(world, hub).OrderByDescending(b => b.Record == place.Shape.Second).ThenByDescending(b => b.Complete).FirstOrDefault() is not { } bar) return null;

        foreach (string key in _pieces.Keys.ToList()) TakeOut(key);
        if (Find(world) is { } wreck) enqueue(new DebugRemovePlayerBuilding(wreck.Id) { Tick = 0 });
        var ahead = Vector3.Transform(Vector3.UnitZ, bar.Rotation);
        (Id, _at, _yaw) = (bar.Id, bar.Position, MathF.Atan2(ahead.X, ahead.Z));

        bool house = bar.Record == place.Shape.Second;
        // A Dive that was being done up is paid for.
        if (!house && !bar.Complete && bar.Progress <= bar.Target * (WreckShare + 0.01f)) return (BarStage.Wreck, []);

        // Another old bar and what is nearer to it stay out of it.
        var others = Strays(world, hub);
        var near = world.Buildings.All.Where(b => b.Id != Id && Stray(world, b) && !others.Contains(b) && Flat(b.Position, _at) is var far && far < Yard
            && others.All(o => Flat(b.Position, o.Position) > far)).ToList();
        var bare = place.Shape.Of(house, new HashSet<string>()).Select(p => (p.Key, p.Record)).ToHashSet();
        var done = new HashSet<string>(StringComparer.Ordinal);
        // What stands on the bunkhouse's floor or the tower is found once those are, and so on.
        for (bool more = true; more;)
        {
            more = false;
            foreach (var upgrade in Upgrades.All.Where(u => !done.Contains(u.Id)))
            {
                var with = new HashSet<string>(done) { upgrade.Id };
                for (string after = upgrade.After; after.Length > 0; after = Upgrades.Find(after)?.After ?? "") with.Add(after);
                var own = place.Shape.Of(house, with).Where(p => !bare.Contains((p.Key, p.Record)) && !place.Shape.Of(house, with.Where(id => id != upgrade.Id).ToHashSet()).Any(o => o.Key == p.Key && o.Record == p.Record));
                if (!own.Any(p => Match(p) is not null)) continue;

                foreach (string id in with) done.Add(id);
                Claim();
                more = true;
            }
        }

        // Neither leaves a sign in the House.
        if (house) done.UnionWith([Upgrades.Junk, Upgrades.Table]);

        // Its one sign is that the junk is gone.
        if (!done.Contains(Upgrades.Junk) && near.Count > 0 && place.Shape.Of(house, done) is var rest
            && rest.Where(p => !place.Shape.Of(house, new HashSet<string>(done) { Upgrades.Junk }).Any(o => o.Key == p.Key)).ToList() is { Count: > 0 } junk && junk.All(p => !_pieces.ContainsKey(p.Key) && Match(p) is null)) done.Add(Upgrades.Junk);
        Claim();
        foreach (var b in near.Where(b => Stray(world, b))) b.TownBuilt = false;
        world.Buildings.Changed();
        log($"{place.Called} is taken back at {_at:0}: {(house ? BarStage.House : BarStage.Dive)}, {_pieces.Count} pieces, {string.Join(", ", done)}");
        return (house ? BarStage.House : BarStage.Dive, [.. done]);

        void Claim()
        {
            foreach (var piece in place.Shape.Of(house, done)) if (!_pieces.ContainsKey(piece.Key) && Match(piece) is { } there) _pieces[piece.Key] = there.Id;
        }

        // What stands on the ground goes by where it is, as the ground there may not be loaded: its height isn't known then.
        BuildSite? Match(Piece piece) => piece.On is Rests.Ground or Rests.Highest or Rests.Canopy or Rests.Legs
            ? Out(bar, new(piece.X, 0, piece.Z)) is var spot ? near.Where(b => b.Record == piece.Record && !_pieces.ContainsValue(b.Id) && Flat(b.Position, spot) < 6).MinBy(b => Flat(b.Position, spot)) : null
            : PlanOf(world, bar, piece) is { } plan
            ? near.Where(b => b.Record == piece.Record && !_pieces.ContainsValue(b.Id) && Vector3.Distance(b.Position, plan.Position) < 6).MinBy(b => Vector3.Distance(b.Position, plan.Position)) : null;
    }

    static void Build(World world, BuildSite site, float share)
    {
        // Cats and the clock build it: with no materials asked for there is nothing to haul or to build with, so nobody else works on it.
        if (site.Materials.Length > 0) site.Materials = [];
        if (share >= 1)
        {
            if (site.Complete) return;
            (site.Progress, site.Complete, site.Upgrading, site.Paused) = (site.Target, true, false, false);
            world.Buildings.Changed();
            return;
        }

        bool changed = site.Complete;
        (site.Complete, site.Paused, site.Progress) = (false, false, site.Target * share);
        if (changed) world.Buildings.Changed();
        else world.Buildings.Touch();
    }

    #endregion

    #region The pieces

    /// <summary>
    /// Takes out what shouldn't be there, puts back what was moved, puts in what is missing and has each stand as far as it is built.
    /// </summary>
    void Furnish(World world, BuildSite site, IReadOnlyList<(Piece Piece, float Stands)> asked, Piece? extra)
    {
        if (extra is not null) asked = [.. asked, (extra, 1)];
        List<Piece> wanted = [.. asked.Select(p => p.Piece)];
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
                enqueue(Move(id, plan));
        }

        // A piece in another's place waits for the next step, when the other is gone.
        var plans = wanted.Where(p => !_pieces.ContainsKey(p.Key) && !freed.Contains(p.Key) && construction.Data(p.Record) is not null)
            .Select(p => (p.Key, Plan: PlanOf(world, site, p)!)).Where(p => p.Plan is not null).ToList();
        if (plans.Count > 0) PutIn(world, site, plans);
        foreach (var (piece, stands) in asked)
            if (_pieces.TryGetValue(piece.Key, out string? id) && world.Buildings.Find(id) is { } there) Build(world, there, stands);
    }

    void PutIn(World world, BuildSite site, List<(string Key, PlannedBuilding Plan)> plans)
    {
        // The bar may stand right at The Hub's bounds, and the game refuses anything put down inside them: so all of it is put down where the bar
        // stands, and moved to its place at once.
        var made = construction.PlaceSites(world, [.. plans.Select(p => p.Plan with { Position = site.Position })], complete: true);
        for (int i = 0; i < made.Length; i++)
        {
            if (made[i] is not { } piece) { Once($"{plans[i].Key} was refused"); continue; }

            // The ledger's own: not to be taken apart.
            (piece.TownBuilt, piece.InNoTown) = (true, true);
            _pieces[plans[i].Key] = piece.Id;
            enqueue(Move(piece.Id, plans[i].Plan));
        }
        world.Buildings.Changed();
        if (made.Any(m => m is not null)) log($"put in {string.Join(", ", plans.Where((_, i) => made[i] is not null).Select(p => p.Key))}");
    }

    static MoveBuilding Move(string id, PlannedBuilding plan) => new(id, plan.Position, plan.Rotation, plan.Floor, plan.Parent, plan.Outside) { Tick = 0 };

    PlannedBuilding? PlanOf(World world, BuildSite site, Piece piece)
    {
        var turn = site.Rotation * Turn(piece.Yaw * MathF.PI / 180) * (piece.Hung ? new Quaternion(-0.5f, -0.5f, -0.5f, 0.5f) : Quaternion.Identity);
        if (piece.On is Rests.Floor or Rests.Wall or Rests.Deck or Rests.Roof)
            return new(piece.Record, Out(site, new(piece.X, place.Shape.FloorAt[piece.Floor] + piece.Lift, piece.Z)), turn, piece.Floor, site.Id, Outside: piece.On != Rests.Floor);

        if (piece.On == Rests.Tower)
            return place.Shape.Watch is { } watch && _pieces.GetValueOrDefault(watch.Tower.Key) is { } id && world.Buildings.Find(id) is { } tower
                ? new(piece.Record, Out(tower, new(piece.X, piece.Lift, piece.Z)), tower.Rotation * Turn(piece.Yaw * MathF.PI / 180), 0, tower.Id, Outside: true) : null;

        if (piece.On is Rests.Bunk or Rests.BunkWall)
            return Bunk(world) is { } bunk
                ? new(piece.Record, Out(bunk, new(piece.X, place.Shape.Bunk.Floor + piece.Lift, piece.Z)), bunk.Rotation * Turn(piece.Yaw * MathF.PI / 180), 0, bunk.Id, Outside: piece.On == Rests.BunkWall) : null;

        var at = Out(site, new(piece.X, 0, piece.Z));
        if (world.Walkability.AwaitsMesh(at.X, at.Z)) return null;

        at.Y = world.Walkability.TerrainHeight(at.X, at.Z);
        if (piece.On is Rests.Highest or Rests.Canopy)
            for (int x = -84; x <= 84; x += 28)
                for (int z = -60; z <= 60; z += 30)
                {
                    var under = Out(site, new(BarLayout.CanopyAt.X + x, 0, BarLayout.CanopyAt.Y + z));
                    if (world.Walkability.AwaitsMesh(under.X, under.Z)) return null;

                    at.Y = MathF.Max(at.Y, world.Walkability.TerrainHeight(under.X, under.Z));
                }

        if (piece.On == Rests.Legs)
            for (int x = -2; x <= 2; x++)
                for (int z = -2; z <= 2; z++)
                {
                    var under = at + Vector3.Transform(new(x * place.Shape.Bunk.Reach.X / 2, 0, z * place.Shape.Bunk.Reach.Y / 2), turn);
                    if (world.Walkability.AwaitsMesh(under.X, under.Z)) return null;

                    at.Y = MathF.Max(at.Y, world.Walkability.TerrainHeight(under.X, under.Z));
                }

        at.Y += piece.Lift;
        return new(piece.Record, at, turn);
    }

    /// <summary>
    /// The bunkhouse, once it stands finished.
    /// </summary>
    public BuildSite? Bunk(World world) => _pieces.GetValueOrDefault(Bunkhouse.Key) is { } id && world.Buildings.Find(id) is { Complete: true } there ? there : null;

    /// <summary>
    /// Whether something the player has built stands where the bunkhouse would go, or right at its edge.
    /// </summary>
    public bool InTheWayOfBunk(World world, BuildSite site)
    {
        const float room = 60;
        var bunk = place.Shape.Bunk;
        var at = Out(site, new(bunk.House.X, 0, bunk.House.Z));
        var back = Quaternion.Inverse(site.Rotation * Turn(bunk.House.Yaw * MathF.PI / 180));
        return world.Buildings.All.Any(b => b.Parent is null && b.Owner == world.Player.Faction && b.Id != site.Id && !_pieces.ContainsValue(b.Id)
            && Vector3.Transform(b.Position - at, back) is var p && MathF.Abs(p.X) < bunk.Reach.X + room && MathF.Abs(p.Z) < bunk.Reach.Y + room);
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
        _way = null;
    }

    /// <summary>
    /// The way to the town, kept so that the track lies where it did: the pathfinder's own answer differs a little from one load to the next.
    /// </summary>
    public void WriteWay(BinaryWriter w)
    {
        var line = _way is { } known && known.At == _at && known.Yaw == _yaw ? known.Line : [];
        w.Write(line.Count);
        foreach (var p in line)
        {
            w.Write(p.X);
            w.Write(p.Y);
        }
    }

    /// <summary>
    /// What <see cref="WriteWay"/> wrote, after <see cref="Read"/>. None is asked for again.
    /// </summary>
    public void ReadWay(BinaryReader r)
    {
        var line = new Vector2[r.ReadInt32()];
        for (int i = 0; i < line.Length; i++) line[i] = new(r.ReadSingle(), r.ReadSingle());
        _way = line.Length > 0 ? (_at, _yaw, line) : null;
    }

    #endregion
}
