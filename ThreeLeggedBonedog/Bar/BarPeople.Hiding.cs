using System.Numerics;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Population;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// The drifter who sits among the others for a night while the Twinblades look for them, and the Stone Rats who want protection money.
/// </summary>
sealed partial class BarPeople
{
    /// <summary>
    /// In <see cref="_looksAt"/>: the Twinblades look at who sits here, and not in a hiding place.
    /// </summary>
    const int Heads = 100;

    /// <summary>
    /// The game hours between two lines of a conversation others have.
    /// </summary>
    const double Beat = 0.08;

    /// <summary>
    /// What is still to be said, in order; a slot of -1 is any guest on a seat. Not saved.
    /// </summary>
    readonly Queue<(int Slot, string Line)> _quips = [];
    double _quipAt;

    void Quip(int slot, string line) => _quips.Enqueue((slot, line));

    /// <summary>
    /// Says the next of what is still to be said. Whether there is any left: nobody walks off in the middle of it.
    /// </summary>
    bool Quips(World world, double now)
    {
        if (_quips.Count == 0) return false;
        if (now < _quipAt) return true;

        var (slot, line) = _quips.Dequeue();
        if (slot < 0) { if (!Remark(world, line, _hider)) Owner(world, line); }
        else if (Lives(world, slot) && Quiet(world, slot)) Says(world, slot, line);
        _quipAt = now + Beat;
        return true;
    }

    /// <summary>
    /// The bouncer, awake and by the bar: the Stone Rats know him. Null for nobody.
    /// </summary>
    int? Minder(World world)
    {
        if (!_bouncer.Sent || Find(world, _bouncer.Tag) is not { } squad) return null;
        foreach (int slot in Members(world, squad))
            if (Lives(world, slot) && Quiet(world, slot) && _bar?.PlayerNear(world, Sight) == true && Flat(world.Characters.Next[slot].Position, _hall) < Patch) return slot;
        return null;
    }

    /// <summary>
    /// What the Stone Rats' talk asks: whether the Hounds would answer for the player, and whether the bouncer is about.
    /// </summary>
    public bool Known => _favours.Standing(Gang.Hounds) > 0;
    public bool Minded(World world) => Minder(world) is not null;

    BarSite? _bar;
    Vector3 _hall;
    int _hider = -1;

    /// <summary>
    /// The drifter, from the moment they sit down until the thanks.
    /// </summary>
    void StepHidden(World world, BarSite bar, BuildSite site, BarState books, Vector3 post, double now)
    {
        (_bar, _hall, _hider) = (bar, site.Position, -1);
        if (_favours.Now is not (Errand.Hidden or Errand.Hunt or Errand.Dawn)) return;

        var squad = Find(world, LoserTag);
        var slots = squad is null ? [] : Members(world, squad).Where(s => Lives(world, s)).ToList();
        if (squad is null || squad.SquadId >= 0 && slots.Count == 0)
        {
            log("favour: the drifter is gone");
            world.Post("The drifter is gone. Nobody saw who with.");
            if (squad is not null) Release(world, squad);
            if (_called && !_going) (_going, _goneBy, _looksAt) = (true, now, -1);
            _loserSent = false;
            _favours.Vanished(now);
            return;
        }

        Hold(world, squad);
        if (slots.Count == 0) return;

        int who = _hider = slots[0];
        if (Struck(world, slots))
        {
            log("favour: the player's people went for the drifter");
            Turned(world, books);
            if (_called && !_going) (_going, _looksAt) = (true, -1);
            _goneBy = now + Recover;
            _favours.Vanished(now);
            return;
        }

        if (!bar.Ready) { GoTo(world, who, post, 40); return; }

        bool second = books.Stage == BarStage.House;
        if (_favours.Now == Errand.Hidden && (!_called || _going) && bar.PlayerNear(world, Sight) && _favours.Rises(now))
        {
            if (world.Characters.Cold(who)?.Running?.Row == SeatRow) TaskStart.End(world, who, TaskEnd.Stopped);
            world.Post("The drifter is still here, and wants to thank you.");
            log("favour: the drifter made it to the morning");
            (_mutter, _mutters) = (0, 0);
        }

        if (_favours.Now != Errand.Dawn)
        {
            Seat(world, bar, books, slots);
            // With every seat taken they stand about, as others do.
            if (world.Characters.Cold(who)?.Running?.Row != SeatRow && Floor(world, site, place.Shape.Crowd(second)[1]) is { } corner) GoTo(world, who, corner, 12);
            return;
        }

        if (now >= _favours.Until) { Thanked(world, books, Reply.Take, now); return; }
        if (Floor(world, site, place.Shape.Visitor(second)) is not { } stand) return;

        Stand(world, site, who, stand, 12, 90);
        if (now < _mutters || Flat(world.Characters.Next[who].Position, stand) > 40 || !Quiet(world, who)) return;

        string[] lines = ["Morning. Is it morning? Good.", "I never slept. I kept a hand on each."];
        Says(world, who, lines[_mutter++ % lines.Length]);
        _mutters = now + Mutters;
    }

    /// <summary>
    /// The Twinblades look the guests over. Nobody knows anybody.
    /// </summary>
    void Count(World world, BuildSite site, int lead, double now)
    {
        if (_looksAt < 0) (_looksAt, _looksUntil) = (Heads, now + Looks);
        if (_looksAt == Heads)
        {
            if (_hider >= 0)
            {
                var at = world.Characters.Next[_hider].Position;
                GoTo(world, lead, at, 20);
                if (Flat(world.Characters.Next[lead].Position, at) > 28 && now < _looksUntil || !Free(world, lead)) return;
            }

            Quip(lead, "You. Have we met?");
            Quip(_hider, "I've one of those faces.");
            Quip(-1, "That one's been here all day. Owes me a drink.");
            Quip(lead, "Hm. Must have been some other kidneys.");
            _looksAt++;
            return;
        }

        log("favour: the Twinblades counted heads, and found nobody");
        _favours.Counted();
        (_going, _goneBy, _looksAt) = (true, now, -1);
    }

    /// <summary>
    /// What follows from an answer to the drifter, the Twinblades or the Stone Rats.
    /// </summary>
    void After(World world, BarState books, Errand asked, Reply reply)
    {
        double now = world.GameHours;
        var squad = Find(world, place.FavourTag + _favours.Visitor);
        var slots = squad is null ? [] : Members(world, squad).Where(s => Lives(world, s)).ToList();
        int last = slots.Count == 0 ? -1 : slots.FirstOrDefault(s => world.Characters.Cold(s)!.RecordId == BarRecords.StoneRatTwo, slots[0]);
        _quipAt = now + Beat / 2;
        switch (asked, reply)
        {
            case (Errand.Hide, Reply.Yes) when squad is not null:
                // They are a visitor no longer: the next one is whoever comes looking.
                (_loser, _loserSent, _loserSeen) = (_favours.Visitor, true, true);
                squad.ModTag = LoserTag;
                (_called, _going) = (false, false);
                world.Post("A drifter sits at your tables, and hopes to look like all the others.");
                break;
            case (Errand.Credit, Reply.Yes) when squad is not null:
                (_loser, _loserSent, _loserSeen) = (_favours.Visitor, true, true);
                squad.ModTag = LoserTag;
                (_called, _going) = (false, false);
                world.Post("A drifter has bed one, and pays in the morning.");
                break;
            case (Errand.Debt, Reply.Tell):
                books.Lose(FavourBook.ToldRenown);
                world.Post($"{FavourBook.Tip:N0} cats from the Blackshifters. Word gets round who told them.");
                Guestbook.Note($"Told the Blackshifters which way a guest of {place.Called} went.");
                break;
            case (Errand.Debt, Reply.Never):
                books.Earn(FavourBook.ToldRenown);
                Guestbook.Note($"Never saw the guest the Blackshifters were after at {place.Called}.");
                break;
            case (Errand.Debt, Reply.Cover):
                books.Earn(FavourBook.ToldRenown + 1);
                Guestbook.Note($"Paid a stranger's debt to the Blackshifters at {place.Called}.");
                break;
            case (Errand.Who, Reply.Point):
                books.Lose(FavourBook.ToldRenown);
                world.Post($"{FavourBook.Pointed:N0} cats from the Hounds. Word gets round that your beds aren't private.");
                Guestbook.Note($"Told a Hound which bed the Stone Rat was in at {place.Called}.");
                break;
            case (Errand.Who, Reply.Square):
                books.Earn(1);
                Guestbook.Note($"Paid the Hounds for a bale somebody else smoked at {place.Called}.");
                break;
            case (Errand.Hunt, Reply.Give):
                books.Lose(FavourBook.SoldRenown);
                if (_hider >= 0)
                {
                    if (world.Characters.Cold(_hider)?.Running?.Row == SeatRow) TaskStart.End(world, _hider, TaskEnd.Stopped);
                    Quip(_hider, "I should have tried Rot.");
                }

                Quip(-1, "I'll finish this one standing up.");
                world.Post($"{FavourBook.Bounty:N0} cats from the Twinblades. Word gets round what you sold.");
                Guestbook.Note($"Sold a drifter to the Twinblades at {place.Called}.");
                break;
            case (Errand.Hunt, Reply.Defy):
                books.Earn(1);
                Guestbook.Note($"Told the Twinblades that nobody gets taken from {place.Called}.");
                break;
            case (_, Reply.Pay):
                Guestbook.Note($"Paid the Stone Rats to protect {place.Called} from the Stone Rats.");
                break;
            case (_, Reply.Grim):
                Quip(last, "I said it was the Hounds'. I said.");
                Guestbook.Note($"Sent the Stone Rats away from {place.Called} with one name.");
                break;
            case (_, Reply.Him) when Minder(world) is { } plank:
                Quip(plank, "I'm not him.");
                Quip(last, "Sounds like him.");
                Quip(plank, "Lots of people sound like me.");
                Quip(last, "Al's still got your mug.");
                Quip(plank, "Is it all right?");
                break;
        }
    }

    /// <summary>
    /// The drifter's thanks, taken or not.
    /// </summary>
    void Thanked(World world, BarState books, Reply reply, double now)
    {
        if (_favours.Answer(reply, now) is not { } pays) return;

        world.Player.Money += pays;
        books.Earn(FavourBook.SavedRenown + (reply == Reply.Keep ? 1 : 0));
        if (pays > 0) world.Post($"{pays:N0} cats from the drifter.");
        Guestbook.Note($"Hid a drifter from the Twinblades at {place.Called}, in plain sight.");
        log($"favour: the drifter leaves, {reply}");
        _goneBy = now;
    }

    void Turned(World world, BarState books)
    {
        books.Lose(FavourBook.SoldRenown);
        world.Post("They came to you for help. Word gets round.");
    }
}
