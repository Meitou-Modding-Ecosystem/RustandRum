using System.Numerics;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Population;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// The Blackshifters' night at the card table. The bar's own dealer is one of theirs: the visitor stands where he can see a player's hand and lets him know.
/// A Grayflayer comes in to play, loses, and wants his cats back from the owner.
/// </summary>
sealed partial class BarPeople
{
    /// <summary>
    /// The number of the loser, for their squad's tag; whether they were sent, and seen in this loaded game; and the rounds they have lost.
    /// </summary>
    int _loser, _rounds;
    bool _loserSent, _loserSeen;

    string LoserTag => $"{place.FavourTag}loser.{_loser}";

    /// <summary>
    /// The dealer, sitting at the table; null when nobody deals.
    /// </summary>
    int? Dealing(World world)
    {
        if (!_dealer.Sent || Find(world, _dealer.Tag) is not { } squad) return null;
        foreach (int slot in Members(world, squad))
            if (Lives(world, slot) && world.Characters.Cold(slot)?.Running?.Row == SeatRow) return slot;
        return null;
    }

    void StepGame(World world, BarSite bar, BuildSite site, BarState books, Vector3 post, int shifter, double now)
    {
        bool second = books.Stage == BarStage.House;
        if (place.Shape.Of(second, books.Done).FirstOrDefault(p => p.Key == "card-table") is not { } table) { _favours.Over(now); Break(now); return; }

        Vector3? At(float x, float z) => Floor(world, site, new(table.X + x, place.Shape.FloorAt[0], table.Z + z));
        // He watches the player's hand.
        if (At(14, -7) is { } behind) Stand(world, site, shifter, behind, 8, 247);

        var squad = _loserSent ? Find(world, LoserTag) : null;
        if (!_loserSent && _favours.Now == Errand.Game && RoadEnd(world, site, post) is { } road)
        {
            _loserSent = Send(world, bar, BarRecords.LoserSquad, LoserTag, road, 0, 80, 0);
            _loserSeen = false;
            if (_loserSent) log("favour: somebody is on the way to lose at cards");
            return;
        }

        var slots = squad is null ? [] : Members(world, squad).Where(s => Lives(world, s)).ToList();
        if (squad is not null)
        {
            Hold(world, squad);
            if (slots.Count > 0) _loserSeen = true;
            if (slots.Count > 0 && Struck(world, slots))
            {
                log("favour: the player's people went for the loser");
                world.Post("The Grayflayers won't forget that.");
                _favours.AttackedLoser(now);
                Release(world, squad);
                _loserSent = false;
                Break(now);
                return;
            }
        }

        bool lost = _loserSent && (squad is null || _loserSeen && slots.Count == 0);
        if (now >= _favours.Until || lost && _favours.Now == Errand.Sore)
        {
            // Nobody had an answer for him, which is one.
            if (_favours.Now == Errand.Sore && !lost) { Answer(world, books, Reply.Shrug); return; }

            Says(world, shifter, "Slow night. We'll call it practice.");
            log("favour: a slow night at the card table");
            _favours.Quiet(now);
            Break(now);
            return;
        }

        if (slots.Count == 0) return;

        int loser = slots[0];
        if (_favours.Now == Errand.Sore)
        {
            if (Floor(world, site, place.Shape.Visitor(second)) is not { } stand) return;
            Stand(world, site, loser, stand, 12, 90);
            if (now < _mutters || Flat(world.Characters.Next[loser].Position, stand) > 40 || !Quiet(world, loser)) return;

            string[] sore = ["Who runs that table?", "Five hundred cats!", "I counted the cards. There were too many."];
            Says(world, loser, sore[_mutter++ % sore.Length]);
            _mutters = now + Mutters;
            return;
        }

        if (At(0, -13) is not { } seat) return;
        Stand(world, site, loser, seat, 8, 0);
        if (now < _mutters || Flat(world.Characters.Next[loser].Position, seat) > 14 || Dealing(world) is not { } dealer || !Quiet(world, loser)) return;

        // A round: he plays, then the dealer, and somebody who drinks here sees more than he does.
        _mutters = now + Mutters / 2;
        bool plays = _mutter++ % 2 == 0;
        if (plays)
        {
            string[] hopes = ["Cards? I'm good at cards.", "One more. My luck's due.", "That can't be right. I had four of them.", "That's my boots, that is."];
            Says(world, loser, hopes[Math.Min(_rounds, hopes.Length - 1)]);
            if (_rounds == 2) Remark(world, "That hiver's got a very itchy nose.");
            return;
        }

        string[] deals = ["Bad luck, friend. Again?", "So close. Again?", "Four of them. So have I. Again?", "The boots will do."];
        Says(world, dealer, deals[Math.Min(_rounds, deals.Length - 1)]);
        _rounds++;
        int paid = books.Skim(FavourBook.Cut);
        if (paid > 0) world.Floaters?.Enqueue(new Floater(FloaterKind.Text, world.Characters.IdOf(dealer), world.Characters.Next[dealer].Position, false, false, $"{PriceYellow}+{paid} cats", default, default));
        if (_rounds < FavourBook.Rounds) return;

        _favours.Fleeced(now);
        (_mutter, _mutters) = (0, now + 0.1);
        world.Post($"A Grayflayer has lost {FavourBook.Loss} cats at your card table, and wants a word.");
        log("favour: the Grayflayer has lost everything");
    }

    /// <summary>
    /// Has somebody go to a spot and turn to <paramref name="yaw"/> there.
    /// </summary>
    static void Stand(World world, BuildSite site, int slot, Vector3 at, float within, float yaw)
    {
        GoTo(world, slot, at, within);
        if (Flat(world.Characters.Next[slot].Position, at) < within) Look(world, slot, site, yaw);
    }

    /// <summary>
    /// The loser has had an answer.
    /// </summary>
    void Settled(World world, BarState books, Reply reply)
    {
        if (reply == Reply.Shrug)
        {
            books.Lose(FavourBook.CrookedRenown);
            world.Post("Word gets round that the cards here are crooked.");
        }
        else if (reply == Reply.Expel)
        {
            books.Earn(1);
            Guestbook.Note($"Threw a crooked Blackshifter out of {place.Called}.");
            if (Find(world, place.FavourTag + _favours.Visitor) is { } squad)
                foreach (int slot in Members(world, squad).Where(s => Lives(world, s) && Quiet(world, s))) Says(world, slot, "Big Darkbrow will hear about this. He hears about everything.");
        }
    }

    /// <summary>
    /// The visitor goes, and the loser with them.
    /// </summary>
    void Break(double now) => (_going, _goneBy) = (true, now);

    /// <summary>
    /// Once no game is on whoever lost at it goes home.
    /// </summary>
    void StepLoserOut(World world, BuildSite site, Vector3 post)
    {
        if (!_loserSent || _favours.Now is Errand.Hidden or Errand.Hunt or Errand.Dawn || _called && !_going && _favours.Now is Errand.Game or Errand.Sore || _quips.Count > 0) return;

        if (Find(world, LoserTag) is not { } squad) { _loserSent = false; return; }

        Hold(world, squad);
        var slots = Members(world, squad).Where(s => Lives(world, s)).ToList();
        if (squad.SquadId < 0) return;
        if (slots.Count == 0) { Release(world, squad); _loserSent = false; return; }

        if (Leave(world, site, squad, slots, _goneBy, RoadEnd(world, site, post) ?? post)) _loserSent = false;
    }

    /// <summary>
    /// Has a guest on a seat say something.
    /// </summary>
    bool Remark(World world, string line, int but = -1)
    {
        foreach (var party in _parties)
            if (Find(world, place.GuestTag + party.Number) is { } squad)
                foreach (int slot in Loaded(world, squad).Where(s => s != but && Lives(world, s) && world.Characters.Cold(s)?.Running?.Row == SeatRow && Quiet(world, s)))
                {
                    Says(world, slot, line);
                    return true;
                }
        return false;
    }
}
