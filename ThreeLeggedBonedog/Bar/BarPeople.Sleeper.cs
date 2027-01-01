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
/// The one guest of the bunkhouse a favour is about: who sleeps on the Grayflayers' crate, leaves before it is light without paying, or has smoked what
/// was the Hounds'.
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
            if (_favours.Now != Errand.Stuffed && (_favours.Now != Errand.Dozing || _favours.Sought)) { Alone(now); _favours.Missing(now, false); return; }
            if (now < _favours.SeekAt || !near || !bar.Ready || bar.Bunk(world) is null || RoadEnd(world, site, post) is not { } road) return;

            (_loser, _loserSeen) = (_favours.Visitor, false);
            _loserSent = Send(world, bar, _favours.Now == Errand.Dozing ? BarRecords.DozerSquad : BarRecords.SleeperSquad, LoserTag, road, 0, 80, 0);
            if (_loserSent) log($"favour: {(_favours.Now == Errand.Dozing ? "the Stone Rat is on the way to bed" : "somebody is on the way to sleep on the crate")}");
            return;
        }

        var squad = Find(world, LoserTag);
        var slots = squad is null ? [] : Members(world, squad).Where(s => Lives(world, s)).ToList();
        if (squad is null || squad.SquadId >= 0 && slots.Count == 0)
        {
            log("favour: whoever had the bed is gone");
            // Who was only on the way is followed by another, and nobody need know.
            if (_favours.Now is Errand.Who or Errand.Up || _favours.Now == Errand.Dozing && _favours.Sought) world.Post("The Stone Rat in bed one is gone. His friends will want to know where.");
            else if (_favours.Now == Errand.Abed) world.Post("Whoever had bed one is gone. They hadn't paid.");
            if (squad is not null) Release(world, squad);
            _loserSent = false;
            Alone(now);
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
            Alone(now);
            _favours.Missing(now, true);
            return;
        }

        if (!bar.Ready || bar.Bunk(world) is not { } bunk) { Wake(world, who); GoTo(world, who, post, 40); return; }
        // By daylight there is no creeping out: they were gone before the player came back.
        if (near && _favours.Now == Errand.Abed && now >= _favours.CollectAt && now % 24 is >= 6 and < 20)
        {
            log("favour: the drifter left in the night without paying");
            world.Post("Whoever had bed one left in the night. So did the price of it.");
            Wake(world, who);
            _goneBy = now;
            _favours.Slipped(now);
            return;
        }

        // Nobody gets up before the player can see what comes of it.
        if (near && _favours.Wakes(now))
        {
            Wake(world, who);
            (_mutter, _mutters) = (0, 0);
            world.Post(_favours.Now == Errand.Up ? "The Stone Rat is up, and can't think why he was in bed." : _favours.Now == Errand.Found ? "Somebody slept badly, and wants a word about it." : "Somebody is creeping out of the bunkhouse with their boots in their hand.");
            log($"favour: whoever had the bed is up ({_favours.Now})");
        }

        if (_favours.Now is not (Errand.Found or Errand.Slips or Errand.Up) && Alarm(world, bunk, site, books, slots, now)) return;

        switch (_favours.Now)
        {
            case Errand.Found or Errand.Up:
                bool rat = _favours.Now == Errand.Up;
                if (now >= _favours.Until) { Woken(world, books, rat ? Reply.Take : Reply.Pillow, now); return; }
                if (Floor(world, site, place.Shape.Visitor(books.Stage == BarStage.House)) is not { } stand) return;

                Stand(world, site, who, stand, 12, 90);
                if (rat) Mutter(stand, 40, "Is it still last night?", "I could eat a bale.", "Who do I say thank you to?");
                else Mutter(stand, 40, "My back.", "Who do I see about a bed?", "I've slept on rocks. This had corners.");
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
    /// A visitor who came about whoever is gone has nothing left to ask.
    /// </summary>
    void Alone(double now)
    {
        if (_favours.Now == Errand.Who && _called && !_going) (_going, _goneBy, _looksAt) = (true, now, -1);
    }

    /// <summary>
    /// The Hound walks along the beds himself. With enough others in them he can't tell which one he wants.
    /// </summary>
    void Peek(World world, BarSite bar, BarState books, int lead, double now)
    {
        if (_looksAt < 0) (_looksAt, _looksUntil) = (Heads, now + Looks);
        var squad = Find(world, LoserTag);
        if (bar.Bunk(world) is { } bunk && squad is not null && Members(world, squad).Where(s => Lives(world, s)).ToList() is [var who, ..])
        {
            var at = world.Characters.Next[who].Position;
            GoTo(world, lead, at, 30);
            if (Flat(world.Characters.Next[lead].Position, at) > 38 && now < _looksUntil || !Free(world, lead)) return;
        }
        else who = -1;

        // Nobody in the bed he looks in: nothing to find.
        int others = who < 0 ? FavourBook.Lumps : BedsOf(world, bar).Count(b => b.Occupants.Count > 0);
        bool found = _favours.Looked(others, now);
        log($"favour: the Hound looked at the beds, {others} others in them, and {(found ? "found him" : "found nobody")}");
        _quipAt = now;
        if (found && who >= 0)
        {
            Wake(world, who);
            Quip(lead, "There he is. Still smiling.");
            Quip(who, "I was minding it.");
            books.Lose(1);
            world.Post("The Hounds have their Stone Rat. An empty bunkhouse is no place to hide one.");
        }
        else
        {
            Quip(lead, "Lump. Lump. Lump. They all look stupid asleep, eh.");
            world.Post("The Hound can't tell one sleeper from another, and goes.");
        }

        (_going, _goneBy, _looksAt) = (true, now, -1);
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
            case Reply.Take or Reply.Keep:
                books.Earn(FavourBook.ToldRenown + (reply == Reply.Keep ? 1 : 0));
                if (pays > 0) world.Post($"{pays:N0} cats from the Stone Rats, counted twice.");
                Guestbook.Note($"Put a Stone Rat to bed for two nights at {place.Called}, and never said.");
                break;
            case Reply.LetGo: books.Earn(1); break;
        }
    }
}
