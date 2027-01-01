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
/// The one guest of the bunkhouse a favour is about: who sleeps on the Grayflayers' crate, or leaves before it is light without paying.
/// </summary>
sealed partial class BarPeople
{
    /// <summary>
    /// From the moment they are on the way, or have said they'd pay in the morning, until they have had an answer or are out of reach.
    /// </summary>
    void StepSleeper(World world, BarSite bar, BuildSite site, BarState books, Vector3 post, double now)
    {
        if (!_favours.Sleeps) return;

        bool near = bar.PlayerNear(world, Sight);
        if (!_loserSent)
        {
            if (_favours.Now != Errand.Stuffed) { _favours.Missing(now, false); return; }
            if (now < _favours.SeekAt || !near || !bar.Ready || bar.Bunk(world) is null || RoadEnd(world, site, post) is not { } road) return;

            (_loser, _loserSeen) = (_favours.Visitor, false);
            _loserSent = Send(world, bar, BarRecords.SleeperSquad, LoserTag, road, 0, 80, 0);
            if (_loserSent) log("favour: somebody is on the way to sleep on the crate");
            return;
        }

        var squad = Find(world, LoserTag);
        var slots = squad is null ? [] : Members(world, squad).Where(s => Lives(world, s)).ToList();
        if (squad is null || squad.SquadId >= 0 && slots.Count == 0)
        {
            log("favour: whoever had the bed is gone");
            if (squad is not null) Release(world, squad);
            _loserSent = false;
            _favours.Missing(now, false);
            return;
        }

        Hold(world, squad);
        if (slots.Count == 0) return;

        int who = slots[0];
        if (Struck(world, slots))
        {
            log("favour: the player's people went for whoever had the bed");
            Wake(world, who);
            Turned(world, books);
            _goneBy = now + Recover;
            _favours.Missing(now, true);
            return;
        }

        if (!bar.Ready || bar.Bunk(world) is not { } bunk) { Wake(world, who); GoTo(world, who, post, 40); return; }
        // Nobody gets up before the player can see what comes of it.
        if (near && _favours.Wakes(now))
        {
            Wake(world, who);
            (_mutter, _mutters) = (0, 0);
            world.Post(_favours.Now == Errand.Found ? "Somebody slept badly, and wants a word about it." : "Somebody is creeping out of the bunkhouse with their boots in their hand.");
            log($"favour: whoever had the bed is up ({_favours.Now})");
        }

        if (_favours.Now is not (Errand.Found or Errand.Slips) && Alarm(world, bunk, site, books, slots, now)) return;

        switch (_favours.Now)
        {
            case Errand.Found:
                if (now >= _favours.Until) { Woken(world, books, Reply.Pillow, now); return; }
                if (Floor(world, site, place.Shape.Visitor(books.Stage == BarStage.House)) is not { } stand) return;

                Stand(world, site, who, stand, 12, 90);
                Mutter(stand, 40, "My back.", "Who do I see about a bed?", "I've slept on rocks. This had corners.");
                return;
            case Errand.Slips:
                // At the foot of the steps, until the boots are on.
                if (now >= _favours.Until && Quiet(world, who))
                {
                    log("favour: the drifter got away without paying");
                    world.Post("They are gone. So is the price of a bed.");
                    _goneBy = now;
                    _favours.Slipped(now);
                    return;
                }

                if (Ground(world, bunk, new(place.Shape.Bunk.Step.X, 0, place.Shape.Bunk.Step.Y)) is not { } step) return;

                GoTo(world, who, step, 20);
                Mutter(step, 40, "Quietly. Quietly.", "Left. No. Other left.");
                return;
            default:
                if (_favours.Now == Errand.Stuffed && !_favours.Sought && now % 24 is >= 6 and < 18) return;

                var cold = world.Characters.Cold(who)!;
                _favours.TurnsIn(now);
                if (cold.InSomething == HeldState.Bed || world.Characters.Next[who].Task == (byte)CharacterTask.Sleep || !Free(world, who)) return;

                var me = world.Characters.IdOf(who);
                if (BedsOf(world, bar, all: true).FirstOrDefault(b => b.Occupants.Count == 0 && world.SystemOf<BedSystem>()?.Reserved(b, me) != true) is { } bed) LieDown(world, who, bed);
                else Once("the favour's guest finds no bed");
                return;
        }

        void Mutter(Vector3 at, float within, params string[] lines)
        {
            if (now < _mutters || Flat(world.Characters.Next[who].Position, at) > within || !Quiet(world, who)) return;

            Says(world, who, lines[_mutter++ % lines.Length]);
            _mutters = now + Mutters / 2;
        }
    }

    /// <summary>
    /// What whoever had the bed was told in the morning, or in the middle of the night.
    /// </summary>
    void Woken(World world, BarState books, Reply reply, double now)
    {
        if (reply == Reply.Hush && world.Player.Money < FavourBook.Breakfast || _favours.Answer(reply, now) is not { } pays) return;

        log($"favour: whoever had the bed was told {reply}");
        world.Player.Money += pays;
        _goneBy = now;
        switch (reply)
        {
            case Reply.Pillow: books.Lose(1); world.Post("Word gets round about your pillows."); break;
            case Reply.Perk:
                books.Earn(1);
                world.Post("The crate is gone, and so is whoever slept on it. The Grayflayers won't forget that.");
                Guestbook.Note($"Gave a Grayflayer crate to a guest of {place.Called} with a bad back.");
                break;
            case Reply.Charge: world.Post($"{pays:N0} cats, out of a boot."); break;
            case Reply.LetGo: books.Earn(1); break;
        }
    }
}
