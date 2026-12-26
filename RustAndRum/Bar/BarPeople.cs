using System.Numerics;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;

namespace RustAndRum.Bar;

/// <summary>
/// Halen and the guests. Halen waits outside until the bar is open, then stands behind the counter; nothing depends on him living. Guests come in
/// small parties from The Hub's side, sit for some hours and go again. Losing one costs nothing.
/// </summary>
sealed class BarPeople(PopulationData data, PopulationSystem population, ProductionSystem? production, Action<string> log)
{
    /// <summary>
    /// The shared tag of Halen's squad, and the start of every guests' squad's: other mods know our guests by it.
    /// </summary>
    public const string HalenTag = "rustandrum.halen", GuestTag = "rustandrum.guests.";

    /// <summary>
    /// The task row a guest sits on (README "Numbers").
    /// </summary>
    public const TaskType SeatRow = (TaskType)5600;

    /// <summary>
    /// Guests come and go this far out, and only while someone of the player's is within <see cref="Watched"/> to see them.
    /// </summary>
    const float Road = 1500, Watched = 5000;

    const int Party = 3;

    /// <summary>
    /// A party of guests: its number, how many, and the game hour it leaves at.
    /// </summary>
    sealed record Guests(int Number, int Count, double Until);

    readonly List<Guests> _parties = [];
    bool _halenMade, _halenAgain, _halenDead;
    double _next;
    int _count, _roadTry, _refusals;
    Vector3? _road;
    string _said = "";

    public bool HalenDead => _halenDead;

    /// <summary>
    /// The guests that are on a seat or on their way to one.
    /// </summary>
    public int Seated { get; private set; }

    /// <summary>
    /// How many guests the bar draws at once.
    /// </summary>
    internal static int Draws(bool house, IReadOnlySet<string> done) =>
        (house ? 6 : 2) + (!house && done.Contains(Upgrades.Table) ? 1 : 0) + (done.Contains(Upgrades.Benches) ? 2 : 0)
        + (done.Contains(Upgrades.Upstairs) ? 2 : 0) + (done.Contains(Upgrades.Canopy) ? 1 : 0);

    /// <summary>
    /// The game hours to the next party: a sign and lamp posts bring them sooner.
    /// </summary>
    internal static double Wait(BarState books) => 3.0 - (books.Done.Contains(Upgrades.Sign) ? 1 : 0) - (books.Done.Contains(Upgrades.LampPosts) ? 0.5 : 0);

    public void Step(World world, BarSite bar, BuildSite site, BarState books)
    {
        var post = BarSite.Out(site, BarLayout.Post);
        StepHalen(world, bar, site, books, post);
        StepGuests(world, bar, site, books, post);
    }

    void Once(string line)
    {
        if (line == _said) return;
        _said = line;
        log(line);
    }

    #region Halen

    void StepHalen(World world, BarSite bar, BuildSite site, BarState books, Vector3 post)
    {
        if (_halenDead) return;

        // A squad the game lost (a save drops one that never loaded) is made again, once per loaded game.
        if (_halenMade && !_halenAgain && Find(world, HalenTag) is null) { log("Halen's squad is gone: made again"); (_halenMade, _halenAgain) = (false, true); }
        if (!_halenMade) _halenMade = Send(world, bar, BarRecords.HalenSquad, HalenTag, post, 0, 30, 0);
        if (Find(world, HalenTag) is not { } squad) return;

        Hold(world, squad);
        bool inside = bar.Ready;
        foreach (int slot in Loaded(world, squad))
        {
            if (!Lives(world, slot))
            {
                _halenDead = true;
                world.Post(books.Stage == BarStage.ForSale ? "Halen is dead. A note on the bar's door still names the price." : "Halen is dead. The bar will have to pour for itself.");
                return;
            }

            var spot = BarLayout.Barkeep(books.Stage == BarStage.House);
            if (!inside) GoTo(world, slot, post);
            else if (Floor(world, site, spot) is { } counter) GoTo(world, slot, counter);
        }
    }

    #endregion

    #region Guests

    void StepGuests(World world, BarSite bar, BuildSite site, BarState books, Vector3 post)
    {
        double now = world.GameHours;
        var road = RoadEnd(world, site, post);
        Seated = 0;
        for (int i = _parties.Count - 1; i >= 0; i--)
        {
            var party = _parties[i];
            if (Find(world, GuestTag + party.Number) is not { } squad) { _parties.RemoveAt(i); continue; }

            Hold(world, squad);
            var slots = Loaded(world, squad).Where(s => Lives(world, s)).ToList();
            bool leaves = now >= party.Until || !books.Open;
            if (!leaves) { if (bar.Ready) Seat(world, bar, site, books, slots); continue; }

            // Off up the road, and gone once well away, or at once with nobody of theirs in sight of anyone.
            bool away = slots.All(s => Flat(world.Characters.Next[s].Position, site.Position) > Road - 250) || now >= party.Until + 2;
            if (away && population.DespawnPlatoon(world, squad.Id)) { _parties.RemoveAt(i); continue; }
            foreach (int slot in slots)
            {
                if (!Free(world, slot)) continue;
                if (world.Characters.Cold(slot)?.Running?.Row == SeatRow) TaskStart.End(world, slot, TaskEnd.Stopped);
                GoTo(world, slot, road ?? post);
            }
        }

        // Behind a locked door the bar is shut: they would only stand about in the wild.
        if (!bar.Ready || !bar.PlayerNear(world, Watched) || world.Fixtures.AllDoorsLocked(site.Id)) return;

        int room = Draws(books.Stage == BarStage.House, books.Done) - _parties.Sum(p => p.Count);
        // Nobody in: it has been open a while without anyone to see it, so the first ones are at the door already.
        bool first = _parties.Count == 0;
        if (room <= 0 || !first && now < _next) return;

        if (!first && road is null) return;

        var dice = new Random(_count * 7919 + 17);
        int number = _count, count = Math.Min(room, 1 + dice.Next(Party));
        if (!Send(world, bar, BarRecords.GuestSquad, GuestTag + number, first ? post : road!.Value, 0, first ? 40 : 80, count)) return;

        _count++;

        _parties.Add(new(number, count, now + 5 + dice.NextDouble() * 6));
        _next = now + (first ? 0.5 : Wait(books) * (0.6 + dice.NextDouble() * 0.8));
        log($"guests {number}: {count}, until hour {_parties[^1].Until:0.0}");
    }

    /// <summary>
    /// Where guests come from and go to: a spot <see cref="Road"/> out that has a way to the door, straight ahead of it if it can be. One is tried a
    /// look, as each asks for a path. Null until one is found.
    /// </summary>
    Vector3? RoadEnd(World world, BuildSite site, Vector3 post)
    {
        if (_road is { } known && world.Walkability.IsWalkable(known.X, known.Z)) return known;

        // 0, 10, -10, 20, -20 ... degrees off straight ahead, up to 100 either way.
        int step = _roadTry++ % 21;
        float turn = (step + 1) / 2 * (step % 2 == 0 ? -1 : 1) * MathF.PI / 18;
        var at = BarSite.Out(site, new(MathF.Sin(turn) * Road, 0, MathF.Cos(turn) * Road));
        _road = null;
        if (!world.Walkability.IsWalkable(at.X, at.Z)) return null;

        at.Y = world.Walkability.GroundHeight(at.X, at.Z);
        var path = world.Walkability.FindPath(post, at);
        if (path.Found && Flat(path.Points[^1], at) < 60) _road = at;
        return _road;
    }

    /// <summary>
    /// Finds each guest without one a seat.
    /// </summary>
    void Seat(World world, BarSite bar, BuildSite site, BarState books, List<int> slots)
    {
        if (production is null || slots.Count == 0) return;

        var seats = BarLayout.Of(books.Stage == BarStage.House, books.Done).Where(p => p.Seat).Select(p => bar.Pieces.GetValueOrDefault(p.Key))
            .Where(id => id is not null && world.Buildings.Find(id) is { Complete: true }).ToList();
        foreach (int slot in slots)
        {
            if (world.Characters.Cold(slot)?.Running?.Row == SeatRow) { Seated++; continue; }
            if (!Free(world, slot)) continue;

            // Not the same seats every evening.
            int from = (slot * 31 + _count) % Math.Max(1, seats.Count);
            string? free = seats.Skip(from).Concat(seats.Take(from)).FirstOrDefault(id => production.CanSit(world, slot, id!) == SeatAnswer.Seated);
            if (free is null) { if (seats.Count > 0) Once($"a guest finds no seat: {production.CanSit(world, slot, seats[0]!)}"); continue; }
            if (production.SitOn(world, slot, free, SeatRow, TaskSource.Goal) == SeatAnswer.Seated) Seated++;
        }
    }

    #endregion

    #region Squads

    static Platoon? Find(World world, string tag) => world.Platoons.All.FirstOrDefault(p => p.ModTag == tag);

    bool Send(World world, BarSite bar, string template, string tag, Vector3 at, float from, float to, int most)
    {
        if (Find(world, tag) is not null) return true;

        // The game tries the same few spots each time it is asked, so after a refusal it is asked for a wider ring.
        int id = population.SpawnPlatoon(world, data.FactionIndex(BarRecords.Drifters), template, bar.HubIndex, new(at.X, at.Z), from, to + 10 * (_refusals % 20),
            new SpawnOptions(IgnoreCaps: true) { MaxMembers = most });
        if (id < 0 || world.Platoons.Find(id) is not { } platoon) { _refusals++; Once($"{tag}: no open ground for them, looking further out"); return false; }

        platoon.ModTag = tag;
        _refusals = 0;
        return true;
    }

    /// <summary>
    /// A hold is not saved, so it is taken again after a load.
    /// </summary>
    static void Hold(World world, Platoon squad)
    {
        if (!squad.Held) PopulationSystem.HoldPlatoon(world, squad.Id, true);
    }

    /// <summary>
    /// Whether the game may not clear a squad away: it is ours.
    /// </summary>
    public static bool Keeps(World world, in RemovalAsk ask) => ask.Kind is RemovalKind.PlatoonDespawned or RemovalKind.PlatoonOrphaned
        && world.Platoons.Find(ask.Platoon)?.ModTag is { } tag && (tag == HalenTag || tag.StartsWith(GuestTag, StringComparison.Ordinal));

    /// <summary>
    /// <see cref="CharacterHot.Alive"/> says only that the slot is taken: the dead lie in theirs.
    /// </summary>
    internal static bool Lives(World world, int slot) => world.Characters.Next[slot].Alive && world.Characters.Cold(slot)?.Medical is not { Dead: true };

    /// <summary>
    /// Whether they can be told where to go: any order would break off a fight or a flight, and one out cold or carried goes nowhere.
    /// </summary>
    static bool Free(World world, int slot) => world.Characters.Cold(slot) is { InCombat: false, Fleeing: false } cold && CharacterFacts.Conscious(cold);

    static List<int> Loaded(World world, Platoon squad)
    {
        var slots = new List<int>();
        if (squad.SquadId < 0) return slots;

        var table = world.Characters;
        for (int i = 0; i < table.HighWater; i++)
            if (table.Next[i].Alive && table.Cold(i) is { } cold && cold.SquadId == squad.SquadId && cold.RecordId is BarRecords.Halen or BarRecords.Guest) slots.Add(i);
        return slots;
    }

    static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));

    static void GoTo(World world, int slot, Vector3 at)
    {
        if (!Free(world, slot)) return;

        ref readonly var hot = ref world.Characters.Next[slot];
        if (Flat(hot.Position, at) < 25 && MathF.Abs(hot.Position.Y - at.Y) < 30 || hot.Task == (byte)CharacterTask.GoTo) return;
        TaskStart.Walk(world, slot, at, 0, TaskType.TravelToTargetPackage, TaskSource.Goal);
    }

    /// <summary>
    /// A point of the building's floor; null until its inside can be walked.
    /// </summary>
    static Vector3? Floor(World world, BuildSite site, Vector3 local)
    {
        var at = BarSite.Out(site, local);
        return world.Walkability.AwaitsMesh(at.X, at.Z) ? null : world.Walkability.FloorNear(at.X, at.Z, at.Y, 25);
    }

    #endregion

    #region Saves

    public void Write(BinaryWriter w)
    {
        w.Write(_halenMade);
        w.Write(_halenDead);
        w.Write(_next);
        w.Write(_count);
        w.Write(_parties.Count);
        foreach (var party in _parties)
        {
            w.Write(party.Number);
            w.Write(party.Count);
            w.Write(party.Until);
        }
    }

    public void Read(BinaryReader r)
    {
        (_halenMade, _halenDead, _next, _count, _halenAgain) = (r.ReadBoolean(), r.ReadBoolean(), r.ReadDouble(), r.ReadInt32(), false);
        _parties.Clear();
        for (int n = r.ReadInt32(); n > 0; n--) _parties.Add(new(r.ReadInt32(), r.ReadInt32(), r.ReadDouble()));
    }

    #endregion
}
