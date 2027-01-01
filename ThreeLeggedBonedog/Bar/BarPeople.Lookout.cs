using System.Numerics;
using Meitou.Data.Gameplay;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Aggro;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Carriers;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Dialogue;
using Meitou.Simulation.Movement;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// The lookout behind the watch post's crossbow, and the barkeep, who leaves the fighting to those paid for it.
/// </summary>
sealed partial class BarPeople
{
    readonly Regular _lookout = new("lookout", place.LookoutTag, place.Lookout?.Squad ?? "", Upgrades.Watch, "", "");

    /// <summary>
    /// The lookout's and the barkeep's places in the character table, -1 for nobody. Found anew every slow tick.
    /// </summary>
    int _gunner = -1;
    volatile int _barkeep = -1;
    // The barkeep until behind the counter of a bar that is ready.
    volatile int _outside = -1;

    /// <summary>
    /// The turret as the game has it manned, the bolts loaded at the last look, whether it has shot at somebody since the last quiet spell, and when.
    /// </summary>
    CarriedTurret? _crossbow;
    bool _shooting;
    // How far from the crossbow the lookout still is at it.
    const float UpThere = 20;
    const float OverTheEdge = 14;
    // How far below it the lookout can still turn back on the way down.
    const float StillUp = 60;
    int _bolts;
    Vector3? _stand;
    long _shotAt;

    /// <summary>
    /// Turns the crossbow back to the front after <see cref="QuietAfter"/> ticks without anybody to aim at, counted from here.
    /// </summary>
    readonly TurretRest _rest = new(log);
    long _aimedAt;

    /// <summary>
    /// Whom the crossbow aims at, and since when without a shot.
    /// </summary>
    CharacterId _aimedFor = CharacterId.None;
    long _aimedSince;

    /// <summary>
    /// Those the lookout has given up on, where they were and whether they fought; replaced whole, as <see cref="Allows"/> reads it on any thread.
    /// </summary>
    volatile (CharacterId Who, Vector3 Where, bool Fighting)[] _passed = [];

    /// <summary>
    /// How far somebody given up on has to get before the lookout looks at them again.
    /// </summary>
    const float Moved = 15;

    /// <summary>
    /// The ticks without a shot after which it is quiet again, about ten seconds.
    /// </summary>
    const int QuietAfter = 600;

    /// <summary>
    /// Has the lookout walk in and keep behind the crossbow, day and night, while the bar is rebuilt too.
    /// </summary>
    void StepLookout(World world, BarSite bar, BuildSite site, BarState books, Vector3 post)
    {
        _gunner = -1;
        if (place.Lookout is not { } lookout || place.Shape.Watch is not { } watch || !books.Done.Contains(Upgrades.Watch) || books.Unwatched) return;

        int slot = Hired(_lookout, lookout.Name, world, bar, site, post, how =>
        {
            _lookout.Set(_lookout.Number + 1, false, 0, -1);
            books.LoseLookout();
            world.Post($"{lookout.Name} {how}. The ledger can find somebody else for the crossbow.");
        });
        if (slot < 0) return;

        _gunner = slot;
        // Until the watch post stands the lookout waits where the barkeep does.
        _stand = bar.Pieces.GetValueOrDefault(watch.Tower.Key) is { } id1 && world.Buildings.Find(id1) is { Complete: true } tower ? Floor(world, tower, watch.Behind) : null;
        GoTo(world, slot, _stand ?? post, _stand is null ? 40 : 8);
        if (bar.Pieces.GetValueOrDefault(watch.Crossbow.Key) is not { } id || world.Buildings.Find(id) is not { Complete: true } there) { _crossbow = null; return; }

        // By the building's own id, so that the crossbow that is seen turns with the aim.
        if (_crossbow?.Key != id || _crossbow.Building != there.Record) _crossbow = new(id, there.Record);
        // Somewhat over where it is seen: a turret a mod hands out does not know the building it stands on, and each shot down at the path would be held
        // for the tower's own floor.
        _crossbow.Position = there.Position + Vector3.UnitY * OverTheEdge;
        _crossbow.Yaw = MathF.Atan2(Vector3.Transform(Vector3.UnitZ, there.Rotation).X, Vector3.Transform(Vector3.UnitZ, there.Rotation).Z);
    }

    /// <summary>
    /// Every tick: the lookout mans the crossbow while standing at it, and not with somebody at arm's length. A gunner of the game's shoots only at
    /// their own faction's enemies and whoever attacks one of it: this one is told of those the bouncer would step in against too.
    /// </summary>
    void Man(World world, BuildSite site)
    {
        if (_gunner < 0 || place.Lookout is not { } lookout) return;
        if (!Lives(world, _gunner) || world.Characters.Cold(_gunner) is not { } cold) return;

        bool there = _crossbow is not null && AtLarge(cold) && _stand is { } at && Vector3.Distance(world.Characters.Next[_gunner].Position, at) < UpThere;
        cold.CarriedTurret = there && !cold.InCombat ? _crossbow : null;

        // Whoever got up there is fought up there, and not run after: down on the path is where lookouts die.
        if (cold is { InCombat: true, Running.Task: CharacterTask.Attack } && _stand is { } top && world.Characters.Next[_gunner].Position is var own
            && Vector3.Distance(own, top) >= UpThere && own.Y >= top.Y - StillUp) TaskStart.End(world, _gunner, TaskEnd.Stopped);
        if (world.Tick % LookEvery != 0) return;

        if (there && Trouble(world, site, _gunner) is { } foe)
        {
            var them = world.Characters.IdOf(foe.Foe);
            if (world.SystemOf<DialogueSystem>()?.Memory is { } memory && !memory.HasShort(world, cold.SquadId, them, MemoryTag.TempEnemy))
                memory.Flag(world, cold.SquadId, them, MemoryTag.TempEnemy);
            // Somebody shouts: a lookout looks where the barrel points, and would miss a fight behind their back.
            world.SystemOf<AggroSystem>()?.Notice(world, world.Characters.IdOf(_gunner), them);
        }

        // A shot is seen by the bolt it takes: reloading is far slower than this looks.
        int bolts = _crossbow is { } bow && world.SystemOf<CombatSystem>()?.TurretPanelOf(world, bow.Key) is { } gun ? gun.Loaded : 0;
        bool shot = bolts < _bolts;
        _bolts = bolts;
        if (shot) _shotAt = world.Tick;
        // With nobody on it the game keeps it as it was: it turns once the lookout is back up.
        if (cold.CarriedTurret is { } manned && world.SystemOf<CombatSystem>() is { } combat) Aim(world, combat, manned, shot || bolts == 0);
        if (shot && !_shooting) Say(true, lookout.Sights);
        else if (_shooting && world.Tick - _shotAt > QuietAfter && Free(world, _gunner)) Say(false, lookout.Quiet);

        void Say(bool shooting, IReadOnlyList<string> lines)
        {
            _shooting = shooting;
            log(shooting ? "the lookout shoots" : "the lookout is done shooting");
            if (CharacterFacts.Conscious(cold)) world.Bark(world.Characters.IdOf(_gunner), lines[(int)(world.Tick / QuietAfter % lines.Count)]);
        }
    }

    /// <summary>
    /// Gives up on whoever the loaded crossbow has aimed at for <see cref="QuietAfter"/> ticks without a shot, and turns it back to the front once
    /// there is nobody. The game never gives up on anybody by itself.
    /// </summary>
    void Aim(World world, CombatSystem combat, CarriedTurret crossbow, bool busy)
    {
        var table = world.Characters;
        if (_passed.Length > 0 && _passed.Any(p => !StillPassed(world, p))) _passed = [.. _passed.Where(p => StillPassed(world, p))];

        int target = _rest.TargetOf(combat, crossbow.Key);
        if (target < 0)
        {
            _aimedFor = CharacterId.None;
            if (world.Tick - _aimedAt > QuietAfter && _rest.Ahead(combat, crossbow.Key, crossbow.Position, crossbow.Yaw)) log("the crossbow is turned back to the front");
            return;
        }

        _aimedAt = world.Tick;
        var who = table.IdOf(target);
        // Longer in the middle of a fight: whoever stands in the line of fire then will move.
        bool fighting = table.Cold(target) is { InCombat: true };
        if (who != _aimedFor || busy) (_aimedFor, _aimedSince) = (who, world.Tick);
        else if (world.Tick - _aimedSince > (fighting ? 2 * QuietAfter : QuietAfter))
        {
            _passed = [.. _passed, (who, table.Next[target].Position, fighting)];
            _aimedAt = world.Tick - QuietAfter;
            log("the lookout can't get a shot at somebody, and looks elsewhere");
        }
    }

    /// <summary>
    /// Whether somebody given up on is where they were, and has not joined a fight since.
    /// </summary>
    static bool StillPassed(World world, (CharacterId Who, Vector3 Where, bool Fighting) passed) =>
        world.Characters.TryResolveNext(passed.Who, out int slot) && world.Characters.Cold(slot) is { } cold && (passed.Fighting || !cold.InCombat)
        && Vector3.DistanceSquared(world.Characters.Previous[slot].Position, passed.Where) < Moved * Moved;

    /// <summary>
    /// Whether anybody the bar looks after is attacked near it.
    /// </summary>
    bool Danger(World world, BuildSite site) => Trouble(world, site, _barkeep) is not null;

    /// <summary>
    /// The barkeep fights nobody but whoever goes for the barkeep, and a lookout up on the watch post does not come down to anybody who has not climbed
    /// it. The crossbow only ever asks as it chooses, never to start a fight. Nobody but the player goes for a barkeep who is not behind the counter yet:
    /// out there by the works a single spider is the end of one, and of the bar's opening day. Nobody climbs the watch post after the lookout
    /// but the player: five raiders had one down in 20 seconds. Those who shoot may shoot up there. Asked on any thread.
    /// </summary>
    public bool Allows(World world, in EngageAsk ask)
    {
        if (_outside >= 0 && ask.Target.Slot == _outside && world.Characters.Cold(ask.Attacker.Slot)?.IsPlayer == false) return false;

        if (_gunner >= 0 && ask.Target.Slot == _gunner && _stand is { } top && world.Characters.Cold(ask.Attacker.Slot) is { IsPlayer: false } climber && climber.Fighter?.Crossbow is null)
        {
            var up = world.Characters.Next[_gunner].Position;
            if (Vector3.Distance(up, top) <= UpThere && MathF.Abs(world.Characters.Next[ask.Attacker.Slot].Position.Y - up.Y) >= UpThere) return false;
        }

        if (_gunner >= 0 && ask.Attacker.Slot == _gunner && ask.Kind == EngageKind.Choice && !ask.Picked && _passed is { Length: > 0 } passed
            && world.Characters.Cold(_gunner) is { InCombat: false })
        {
            foreach (var p in passed) if (p.Who == ask.Target && StillPassed(world, p)) return false;
        }

        if (_gunner >= 0 && ask.Attacker.Slot == _gunner && ask.Kind != EngageKind.Choice && _stand is { } post)
        {
            // Down on the ground already, whoever comes is fought.
            return world.Characters.Next[_gunner].Position.Y < post.Y - StillUp || MathF.Abs(world.Characters.Next[ask.Target.Slot].Position.Y - post.Y) < UpThere;
        }

        int me = _barkeep;
        if (me < 0 || ask.Attacker.Slot != me || world.Characters.Cold(me)?.IsPlayer != false) return true;

        return world.SystemOf<CombatSystem>() is not { } combat || combat.TargetOf(ask.Target.Slot, ask.Target.Generation).Slot == me;
    }

    void ForgetLookout()
    {
        _lookout.Set(0, false, 0, -1);
        (_gunner, _barkeep, _outside, _crossbow, _stand, _bolts, _shooting) = (-1, -1, -1, null, null, 0, false);
        (_passed, _aimedFor) = ([], CharacterId.None);
    }
}
