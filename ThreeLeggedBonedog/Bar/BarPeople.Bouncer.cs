using System.Numerics;
using Meitou.Data.Gameplay.Ai;
using Meitou.Data.Gameplay;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Population;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// The bouncer: Big Gristle or Plank, and whoever says he is after him. He stands by the door and steps in when somebody goes for the player's people, the
/// barkeep or the guests near the bar. The game's own "protect" goals look after a character's own faction only, and the player's isn't his.
/// </summary>
sealed partial class BarPeople
{
    /// <summary>
    /// How near the bar somebody has to be for him to step in, and how far he goes after anyone.
    /// </summary>
    internal const float Patch = 700, Leash = 1100;

    /// <summary>
    /// The game hours a squad that the player's people picked a fight with is theirs to deal with.
    /// </summary>
    const double Grudge = 3;

    /// <summary>
    /// The ticks between two looks round.
    /// </summary>
    const int LookEvery = 10;

    readonly Regular _bouncer = new("bouncer", place.BouncerTag, place.Bouncer.Squad, "", "", "");

    /// <summary>
    /// The squads the player's people went for first, or single people without one, and until which game hour he leaves them to it. Not saved.
    /// </summary>
    readonly Dictionary<long, double> _picked = [];

    /// <summary>
    /// Whether he fought since the last quiet look, and the game hour the owner last had something to say about a fight.
    /// </summary>
    bool _fought;
    double _remarked = double.MinValue;

    /// <summary>
    /// The game hour he next helps himself from the barkeep's shelf at; negative before the first look. Not saved.
    /// </summary>
    double _meal = -1;

    /// <summary>
    /// Has the bouncer hired walk in, keep by the door and be missed when he is dead or gone, as the barkeep is.
    /// </summary>
    void StepBouncer(World world, BarSite bar, BuildSite site, BarState books, Vector3 post)
    {
        if (!books.Guarded) return;

        if (_bouncer.Number != books.Bouncers) _bouncer.Set(books.Bouncers, false, 0, -1);
        int slot = Hired(_bouncer, place.Bouncer.Name, world, bar, site, post, how =>
        {
            books.LoseBouncer();
            world.Post($"{place.Bouncer.Name} {how}. The ledger can find you another one.");
        });
        if (slot < 0) return;

        Eat(world, world.GameHours, slot);
        if (Doorside(world, site) is { } door) GoTo(world, slot, door, 10);
        Look(world, slot, site, 0);
    }

    /// <summary>
    /// Has somebody hired from the ledger walk in, and says so with <paramref name="lost"/> when they are dead or gone. Returns where they are, or -1
    /// while they aren't here.
    /// </summary>
    int Hired(Regular who, string called, World world, BarSite bar, BuildSite site, Vector3 post, Action<string> lost)
    {
        double now = world.GameHours;
        var squad = Find(world, who.Tag);
        if (who.Sent && squad is null)
        {
            // As with the barkeep: a save drops a squad that never loaded.
            if (who.Seen || who.Again) return Lost("is gone for good");
            (who.Sent, who.Again) = (false, true);
        }

        if (!who.Sent)
        {
            if (!bar.PlayerNear(world, Watched)) return -1;
            who.Sent = Send(world, bar, who.Squad, who.Tag, RoadEnd(world, site, post) ?? post, 0, 80, 0);
            squad = Find(world, who.Tag);
            if (who.Sent) log($"{who.Name} {who.Number} is on the way");
        }

        if (squad is null) return -1;

        Hold(world, squad);
        var slots = Members(world, squad);
        if (slots.Count == 0) return -1;

        who.Seen = true;
        int slot = slots[0];
        if (!Lives(world, slot)) return Lost("is dead");

        world.Characters.Cold(slot)!.Name = called;
        if (AtLarge(world.Characters.Cold(slot)!) && Flat(world.Characters.Next[slot].Position, site.Position) < Road + 500) who.Missing = -1;
        else if (who.Missing < 0) who.Missing = now;
        return who.Missing >= 0 && now - who.Missing >= Patience ? Lost("is gone for good") : slot;

        int Lost(string how)
        {
            if (squad is not null)
            {
                PopulationSystem.HoldPlatoon(world, squad.Id, false);
                squad.ModTag = "";
            }

            log($"{who.Name} {who.Number} {how}");
            lost(how);
            return -1;
        }
    }

    /// <summary>
    /// Something he likes off the barkeep's shelf, twice a day or so. The shelf is restocked daily.
    /// </summary>
    void Eat(World world, double now, int me)
    {
        if (place.Bouncer.Eats.Length == 0) return;
        if (_meal < 0) _meal = now + 4;
        if (now < _meal) return;

        _meal = now + 9 + new Random((int)now * 7919).NextDouble() * 6;
        if (Find(world, _keeper.Tag) is not { SquadId: >= 0 and var squad } || world.Squads.Find(squad)?.Shop is not { } shop) return;
        if (shop.Stock.Items.FirstOrDefault(i => i.Record == place.Bouncer.Eats) is not { } meat) return;

        shop.Stock.RemoveOne(meat);
        log("the bouncer helps himself from the shelf");
        if (Free(world, me)) world.Bark(world.Characters.IdOf(me), place.Bouncer.Eaten);
    }

    /// <summary>
    /// Every tick: notes whom the player's people go for, and now and then has him look round for somebody to throw out.
    /// </summary>
    public void Guard(World world, BuildSite site, Action<SimCommand> enqueue)
    {
        var table = world.Characters;
        Picks(world, site);
        Man(world, site);
        if (world.Tick % LookEvery != 0 || !_bouncer.Sent || Find(world, _bouncer.Tag) is not { } squad) return;

        var slots = Members(world, squad);
        if (slots.Count == 0 || !Lives(world, slots[0]) || !CharacterFacts.Conscious(table.Cold(slots[0])!)) return;

        int me = slots[0];
        var cold = table.Cold(me)!;
        if (cold.InCombat)
        {
            _fought = true;
            // Far enough: whoever runs may run.
            if (Flat(table.Next[me].Position, site.Position) > Leash && cold.Running is { Task: CharacterTask.Attack }) TaskStart.End(world, me, TaskEnd.Stopped);
            return;
        }

        if (!Free(world, me) || Flat(table.Next[me].Position, site.Position) > Leash) return;

        // Badly hurt he stays out of it, or he would get up from one beating only to walk into the next.
        if (cold.Medical is not { Crawling: false, WorstPart: > 0.1f }) return;

        if (Trouble(world, site, me) is { } foe)
        {
            Once($"the bouncer steps in: {table.Cold(foe.Foe)!.Name} is after {table.Cold(foe.Victim)!.Name}");
            enqueue(new AttackOrder([table.IdOf(me)], table.IdOf(foe.Foe)) { Tick = 0, Defensive = true, Cause = "the bouncer" });
            // Once a fight: he is told again whenever the next of them has a go.
            if (!_fought) world.Bark(table.IdOf(me), world.Tick / LookEvery % 2 == 0 ? place.Bouncer.Warning : place.Bouncer.Challenge);
            _fought = true;
            return;
        }

        if (!_fought) return;

        _fought = false;
        if (place.AfterFight.Length == 0 || world.GameHours - _remarked < 6 || _keeper is not { Number: 0, Gone: false } || Find(world, place.OwnersTag) is not { } his) return;
        foreach (int owner in Loaded(world, his).Where(s => Lives(world, s) && Free(world, s)))
        {
            _remarked = world.GameHours;
            world.Bark(table.IdOf(owner), place.AfterFight);
            log($"the bouncer's fight is over, and {place.Owner} had a word about it");
        }
    }

    /// <summary>
    /// The nearest to him of those who fight somebody he looks after near the bar; null with all quiet.
    /// </summary>
    (int Foe, int Victim)? Trouble(World world, BuildSite site, int me)
    {
        if (world.SystemOf<CombatSystem>() is not { } combat) return null;

        var table = world.Characters;
        (int, int)? found = null;
        float best = float.MaxValue;
        for (int i = 0; i < table.HighWater; i++)
        {
            if (i == me || !Lives(world, i) || Flat(table.Next[i].Position, site.Position) > Patch || !Ours(world, i)) continue;

            int foe = combat.BestAttackerOf(world, i, me);
            if (foe < 0 || foe == me || !Lives(world, foe) || Ours(world, foe) || Picked(world, foe)) continue;

            float away = Flat(table.Next[foe].Position, table.Next[me].Position);
            if (away < best) (best, found) = (away, (foe, i));
        }

        return found;
    }

    /// <summary>
    /// Whether he looks after them: the player's own, and everybody the bar brought.
    /// </summary>
    bool Ours(World world, int slot) =>
        world.Characters.Cold(slot) is { } cold && (cold.IsPlayer || cold.SquadId >= 0 && world.Platoons.All.FirstOrDefault(p => p.SquadId == cold.SquadId)?.ModTag is { } tag && place.Has(tag));

    /// <summary>
    /// A squad's key in <see cref="_picked"/>, or somebody's own.
    /// </summary>
    static long Side(CharacterCold cold, int slot) => cold.SquadId >= 0 ? cold.SquadId : -1L - slot;

    bool Picked(World world, int foe) => world.Characters.Cold(foe) is { } cold && _picked.TryGetValue(Side(cold, foe), out double until) && world.GameHours < until;

    /// <summary>
    /// Notes the people the player's go for on the player's order while they were at peace with them and fought nobody: that fight is none of his. An
    /// animal is always his, whoever began it.
    /// </summary>
    void Picks(World world, BuildSite site)
    {
        if (!_bouncer.Sent && _gunner < 0) return;

        var table = world.Characters;
        for (int i = 0; i < table.HighWater; i++)
        {
            if (!table.Next[i].Alive || table.Cold(i) is not { IsPlayer: true, Running: { Task: CharacterTask.Attack, Row: TaskType.FocusedMeleeAttack or TaskType.UnprovokedFocusedMeleeAttack } run }) continue;
            if (!table.TryResolveNext(run.Target, out int foe) || table.Cold(foe) is not { Animal: null } cold || Picked(world, foe)) continue;
            if (Flat(table.Next[foe].Position, site.Position) > Leash || cold.InCombat && !_picked.ContainsKey(Side(cold, foe))) continue;
            if (data.Relations.Get(cold.Faction, world.Player.Faction) <= FactionRelations.HostileThreshold) continue;

            _picked[Side(cold, foe)] = world.GameHours + Grudge;
            log($"the player's people went for {cold.Name} first: not the bouncer's fight");
        }
    }

    void WriteBouncer(BinaryWriter w) => _bouncer.Write(w);

    /// <summary>
    /// The bouncer as saved; none from a save before there were any.
    /// </summary>
    void ReadBouncer(BinaryReader? r)
    {
        _picked.Clear();
        (_fought, _remarked, _meal) = (false, double.MinValue, -1);
        if (r is null) _bouncer.Set(0, false, 0, -1);
        else _bouncer.Read(r);
    }
}
