using Meitou.Data.Gameplay.Ai;
using Meitou.Data.Gameplay;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;
using Meitou.Simulation;
using System.Numerics;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// The guests who stay the night in the bunkhouse: they pay, lie down till morning, and run to the bar when something comes for them.
/// </summary>
sealed partial class BarPeople
{
    /// <summary>
    /// How long after turning in they sit about first, with somewhere to sit, and how long they stay for a drink in the morning once there is a stove.
    /// </summary>
    const double Boots = 0.75, Breakfast = 1.5;

    /// <summary>
    /// The game hour everybody stays up until after an alarm. Not saved.
    /// </summary>
    double _up = double.MinValue, _upSince = -1;

    /// <summary>
    /// The guests in the bunkhouse or on their way to it.
    /// </summary>
    public int Lodgers => _parties.Sum(p => p.Abed >= 0 ? p.Count : 0);

    /// <summary>
    /// The beds to let: those that stand finished.
    /// </summary>
    /// <param name="all">The first one too while it is kept for somebody (<see cref="FavourBook.KeepsBed"/>).</param>
    List<Fixture> BedsOf(World world, BarSite bar, bool all = false) => bar.Bunk(world) is null ? []
        : [.. bar.Pieces.Where(p => p.Key.StartsWith(Bunkhouse.Bed, StringComparison.Ordinal)).OrderBy(p => p.Key, StringComparer.Ordinal).Where(p => all || !_favours.KeepsBed(world.GameHours) || p.Key != Bunkhouse.Bed + "1")
            .Where(p => world.Buildings.Find(p.Value) is { Complete: true }).Select(p => world.Fixtures.OfBuilding(p.Value).FirstOrDefault(f => f.Kind == FixtureKind.Bed)).OfType<Fixture>()];

    /// <summary>
    /// Has a party turn in for the night when it is late enough and there is a bed for each of them. Most do. Returns the party as it is from now on.
    /// </summary>
    Guests TurnIn(World world, BarSite bar, BarState books, Guests party, List<int> slots)
    {
        double now = world.GameHours;
        if (slots.Count == 0 || !Bunkhouse.Bedtime(now) || now < _up || party.Number * 7919L % 10 >= 7 || !slots.All(s => Free(world, s))) return party;

        // The player's own may have taken some.
        int free = BedsOf(world, bar).Count(b => !b.Occupants.Any(o => world.Characters.TryResolveNext(o, out int s) && world.Characters.Cold(s)!.IsPlayer)) - Lodgers;
        if (free < slots.Count) return party;

        double up = Bunkhouse.Next(now, Bunkhouse.Dawn) + party.Number * 31L % 10 * 0.07;
        foreach (int slot in slots)
        {
            int paid = books.Skim(Bunkhouse.Night * books.Times);
            if (paid > 0) world.Floaters?.Enqueue(new Floater(FloaterKind.Text, world.Characters.IdOf(slot), world.Characters.Next[slot].Position, false, false, $"{PriceYellow}+{paid} cats", default, default));
        }

        log($"guests {party.Number}: {slots.Count} to bed, until hour {up:0.0}");
        return party with { Count = slots.Count, Until = up, Abed = up };
    }

    /// <summary>
    /// A night's rest for a party: to bed, or up and off to the bar while there is trouble. Returns the party as it is from now on.
    /// </summary>
    Guests Sleep(World world, BarSite bar, BuildSite site, BarState books, Guests party, List<int> slots)
    {
        double now = world.GameHours;
        if (bar.Bunk(world) is not { } bunk) return party with { Abed = -1 };
        if (now >= party.Abed)
        {
            foreach (int slot in slots) Wake(world, slot);
            return party with { Abed = -1, Until = books.Done.Contains(Upgrades.BunkStove) ? now + Breakfast : now };
        }

        if (slots.Count > 0 && Alarm(world, bunk, site, books, slots, now)) return party;

        bool boots = books.Done.Contains(Upgrades.BunkSeats) && now % 24 is >= Bunkhouse.Dusk and < Bunkhouse.Dusk + Boots;
        List<Fixture>? beds = null;
        foreach (int slot in slots)
        {
            var cold = world.Characters.Cold(slot)!;
            if (cold.InSomething == HeldState.Bed || world.Characters.Next[slot].Task == (byte)CharacterTask.Sleep || !Free(world, slot)) continue;
            if (boots && Bench(world, bar, slot)) continue;

            beds ??= BedsOf(world, bar);
            var lying = world.SystemOf<BedSystem>();
            var me = world.Characters.IdOf(slot);
            if (beds.FirstOrDefault(b => b.Occupants.Count == 0 && lying?.Reserved(b, me) != true) is not { } bed) { Once("a guest finds no bed"); continue; }

            LieDown(world, slot, bed);
        }

        return party;
    }

    static void LieDown(World world, int slot, Fixture bed)
    {
        if (world.Characters.Cold(slot)!.Running?.Row == SeatRow) TaskStart.End(world, slot, TaskEnd.Stopped);
        TaskStart.Start(world, slot, new TaskRequest(CharacterTask.Sleep, TaskType.UseBed, TaskSource.Goal) { Site = bed.Id });
    }

    /// <summary>
    /// Gets those who sleep there up and off to the bar while there is trouble. Whether there is.
    /// </summary>
    bool Alarm(World world, BuildSite bunk, BuildSite site, BarState books, List<int> slots, double now)
    {
        if (now >= _up)
        {
            if (Prowler(world, bunk) is not { } foe) _upSince = -1;
            // Somebody who only stands about, an hour on, is no reason to lose a night's sleep.
            else if (_upSince < 0 || now < _upSince + 1 || world.Characters.Cold(foe)!.InCombat)
            {
                Once($"{world.Characters.Cold(foe)!.Name} is near the bunkhouse: everybody up");
                if (_upSince < 0) _upSince = now;
                _up = now + 0.5;
            }
        }

        if (now >= _up) return false;

        if (Floor(world, site, place.Shape.Reader(books.Stage == BarStage.House) with { Y = place.Shape.FloorAt[0] }) is { } inside)
            foreach (int slot in slots) { Wake(world, slot); GoTo(world, slot, inside, 80); }
        return true;
    }

    /// <summary>
    /// Whether somebody sits on one of the bunkhouse's benches, or goes to.
    /// </summary>
    bool Bench(World world, BarSite bar, int slot)
    {
        if (production is null) return false;

        string[] benches = [.. bar.Pieces.Where(p => p.Key.StartsWith("bunk-seat-", StringComparison.Ordinal)).Select(p => p.Value)];
        var cold = world.Characters.Cold(slot)!;
        if (cold.Running?.Row == SeatRow)
        {
            if (benches.Contains(cold.OperateSite)) return true;
            TaskStart.End(world, slot, TaskEnd.Stopped);
        }

        return benches.FirstOrDefault(id => world.Buildings.Find(id) is { Complete: true } && production.CanSit(world, slot, id) == SeatAnswer.Seated) is { } free
            && production.SitOn(world, slot, free, SeatRow, TaskSource.Goal) == SeatAnswer.Seated;
    }

    /// <summary>
    /// Gets somebody out of bed, or off the way to one.
    /// </summary>
    static void Wake(World world, int slot)
    {
        bool lies = world.Characters.Cold(slot)?.InSomething == HeldState.Bed;
        if (!lies && world.Characters.Next[slot].Task != (byte)CharacterTask.Sleep) return;

        TaskStart.End(world, slot, TaskEnd.Stopped);
        if (lies) world.Fixtures.GetOutOfBed(world, world.Characters.IdOf(slot));
    }

    /// <summary>
    /// Somebody near the bunkhouse who is no friend of the guests, or is fighting there: nobody in a bed looks round for themselves. The nearest, or null.
    /// </summary>
    int? Prowler(World world, BuildSite bunk)
    {
        var table = world.Characters;
        int drifters = data.FactionIndex(BarRecords.Drifters);
        int? found = null;
        float best = Bunkhouse.Alarm;
        for (int i = 0; i < table.HighWater; i++)
        {
            if (!Lives(world, i) || table.Cold(i) is not { IsPlayer: false } cold || Flat(table.Next[i].Position, bunk.Position) is var away && away >= best) continue;
            if (!CharacterFacts.Conscious(cold) || cold.IsImprisoned || !cold.CarriedBy.IsNone || Ours(world, i)) continue;
            if (!cold.InCombat && (cold.Faction < 0 || data.Relations.Get(cold.Faction, drifters) > FactionRelations.HostileThreshold)) continue;

            (best, found) = (away, i);
        }

        return found;
    }
}
