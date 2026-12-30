using System.Numerics;
using Meitou.Simulation;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Factions;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// The player wants a bar's ledger read: by the nearest of <paramref name="Who"/>, or of all their people when it is empty.
/// </summary>
sealed record ReadLedger(IReadOnlyList<CharacterId> Who, string Bar = "hub") : SimCommand;

/// <summary>
/// Sends somebody to the counter and opens the ledger once they are there. Any other order, a fight or a way that can't be walked ends it.
/// </summary>
sealed class LedgerReader(BarShape shape, Action open, Action<string> log)
{
    /// <summary>
    /// So near to the reader's place is there; only who is this near to the bar is sent when nobody was picked.
    /// </summary>
    const float There = 25, Near = 3000;

    /// <summary>
    /// How many ticks they may stand still short of it, five seconds, before the walk counts as over.
    /// </summary>
    const int Patience = 100;

    CharacterId? _who;
    MoveOrder? _sent;
    long _still;

    /// <summary>
    /// Whether somebody is on the way.
    /// </summary>
    public bool Walking => _who is not null;

    /// <summary>
    /// By the counter; while the crew raises the House, outside, where the barkeep waits with the book.
    /// </summary>
    Vector3 Place(World world, BuildSite site, BarState books)
    {
        if (books.Open) return BarSite.Out(site, shape.Reader(books.Stage == BarStage.House));

        var at = BarSite.Out(site, shape.Post + new Vector3(12, 0, 8));
        return at with { Y = world.Walkability.GroundHeight(at.X, at.Z) };
    }

    /// <summary>
    /// Has the nearest who can go there read it.
    /// </summary>
    public void Send(World world, BuildSite site, BarState books, IReadOnlyList<CharacterId> who)
    {
        _who = null;
        var place = Place(world, site, books);
        var table = world.Characters;
        int best = -1;
        float nearest = who.Count == 0 ? Near : float.MaxValue;
        for (int i = 0; i < table.HighWater; i++)
        {
            if (!table.Next[i].Alive || table.Cold(i) is not { IsPlayer: true, IsImprisoned: false } cold || !cold.CarriedBy.IsNone || !CharacterFacts.Conscious(cold)) continue;
            if (who.Count > 0 && !who.Contains(table.IdOf(i))) continue;

            float away = Vector3.Distance(table.Next[i].Position, place);
            if (away < nearest) (best, nearest) = (i, away);
        }

        if (best < 0) { world.Post("Nobody is at hand to read the ledger."); return; }
        if (nearest <= There) { open(); return; }

        var id = table.IdOf(best);
        var book = BarSite.Out(site, new(0, 0, 0)) - place;
        _sent = new([id], place)
        {
            Tick = world.Tick + 1, Points = new Dictionary<CharacterId, Vector3> { [id] = place },
            Facings = new Dictionary<CharacterId, float> { [id] = MathF.Atan2(book.X, book.Z) },
        };
        world.Commands.Enqueue(_sent);
        (_who, _still) = (id, world.Tick);
    }

    /// <summary>
    /// Follows the reader's walk.
    /// </summary>
    public void Step(World world, BuildSite? site, BarState books, IReadOnlyList<SimCommand> commands)
    {
        if (_who is not { } who) return;

        // Sent somewhere else since.
        if (commands.Any(c => c is MoveOrder move && move != _sent && move.Characters.Contains(who) || c is FollowOrder follow && follow.Characters.Contains(who)))
        {
            _who = null;
            return;
        }

        var table = world.Characters;
        int slot = -1;
        for (int i = 0; i < table.HighWater && slot < 0; i++) if (table.Next[i].Alive && table.IdOf(i) == who) slot = i;
        if (site is null || slot < 0 || table.Cold(slot) is not { InCombat: false } cold) { _who = null; return; }

        var place = Place(world, site, books);
        if (Vector3.Distance(table.Next[slot].Position, place) <= There)
        {
            _who = null;
            open();
            return;
        }

        if (cold.Running?.Runs(CharacterTask.GoTo) == true) _still = world.Tick;
        else if (world.Tick - _still > Patience)
        {
            log($"{cold.Name} did not get to the ledger: {Vector3.Distance(table.Next[slot].Position, place) / 10:0} m short");
            _who = null;
        }
    }

    public void Forget() => _who = null;
}
