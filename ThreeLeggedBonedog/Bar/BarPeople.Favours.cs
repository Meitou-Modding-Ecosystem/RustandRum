using System.Numerics;
using Meitou.Data.Gameplay;
using Meitou.Data.Gameplay.Ai;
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
/// The gangs' visitors: they come in, say what they want, wait to be spoken to and leave with their answer. One lot at a time, and only while the player
/// is there to see it.
/// </summary>
sealed partial class BarPeople
{
    /// <summary>
    /// How near somebody of the player's has to be for a favour to begin.
    /// </summary>
    const float Sight = 500;

    /// <summary>
    /// The game hours between two things a visitor says, and the seeker takes to look somewhere.
    /// </summary>
    const double Mutters = 0.7, Looks = 1;

    FavourBook _favours = new();

    /// <summary>
    /// Whether a visitor was sent, has had their answer, and since when; and whether they were seen in this loaded game.
    /// </summary>
    bool _called, _going, _calledSeen;
    double _goneBy, _outSince = -1;

    /// <summary>
    /// The game hours people who were beaten in the bar get to come round and walk out, before they are gone anyway.
    /// </summary>
    const double Recover = 22;

    /// <summary>
    /// Where the seeker looks, or -1, and until when; what a visitor says next and when. Not saved: a seeker who was looking starts over.
    /// </summary>
    int _looksAt = -1, _mutter;
    double _looksUntil, _mutters;

    /// <summary>
    /// The job as last listed.
    /// </summary>
    Ledger.GangJob? _job;

    internal FavourBook Favours => _favours;

    /// <summary>
    /// What the visitor is here for, as the talk asks.
    /// </summary>
    public int ErrandNow => _favours.Now is not (Errand.Dawn or Errand.Found or Errand.Slips or Errand.Up) && (_going || _looksAt >= 0) ? (int)Errand.Going : (int)_favours.Now;

    /// <summary>
    /// The parcel, where it is hidden.
    /// </summary>
    public Piece? Parcel(bool second, IReadOnlySet<string> done) => _favours.Crate
        // Under the first bed, with an end sticking out at its foot.
        ? place.Shape.Of(second, done).FirstOrDefault(p => p.Key == Bunkhouse.Bed + "1") is { } bed ? bed with { Key = "parcel", Record = BarRecords.Parcel, Z = bed.Z + 17 } : null
        : _favours.Spot is >= 0 and var spot && place.Shape.Hides(second) is { Count: > 0 } hides
        ? new Piece("parcel", BarRecords.Parcel, hides[spot].X, hides[spot].Z, hides[spot].Yaw) : null;

    void StepFavours(World world, BarSite bar, BuildSite site, BarState books, Vector3 post)
    {
        bool second = books.Stage == BarStage.House;
        if (place.Shape.Hides(second).Count == 0) return;

        double now = world.GameHours;
        (books.DryFrom, books.DryUntil, books.Favours) = (_favours.DryFrom, _favours.DryUntil, _favours.Done);
        // On another mod's list of jobs, which starts empty with every loaded game.
        var job = Ledger.GangPages.Job(_favours);
        if (job != _job && Guestbook.Job(place.Key + ".favour", $"{place.Begins}, outside Rot", job)) _job = job;
        if (bar.PlayerNear(world, Sight)) Rumour(world, now);
        StepLoserOut(world, site, post);
        StepHidden(world, bar, site, books, post, now);
        StepSleeper(world, bar, site, books, post, now);
        if (Quips(world, now)) return;

        if (!_called)
        {
            if (!bar.Ready || !books.Pouring || books.Work == BarState.RaiseHouse || !bar.PlayerNear(world, Sight) || world.Fixtures.AllDoorsLocked(site.Id)) return;
            if (_favours.Due(now, Dealing(world) is not null, bar.Bunk(world) is not null) is not { } errand || RoadEnd(world, site, post) is not { } road) return;

            string template = errand switch { Errand.Table => BarRecords.HoundTable, Errand.Seek => BarRecords.HoundSquad, Errand.Cards => BarRecords.BlackshifterSquad,
                Errand.Hide => BarRecords.RunawaySquad, Errand.Hunt => BarRecords.TwinbladeSquad, Errand.Dues or Errand.Bale => BarRecords.StoneRatSquad, Errand.Who => BarRecords.HoundSquad,
                Errand.Credit => BarRecords.SleeperSquad, Errand.Debt => BarRecords.BlackshifterSquad, _ => BarRecords.GrayflayerSquad };
            if (!Send(world, bar, template, place.FavourTag + (_favours.Visitor + 1), road, 0, 80, 0)) return;

            _favours.Begin(errand, now);
            (_called, _going, _calledSeen, _looksAt, _mutter, _mutters) = (true, false, false, -1, 0, 0);
            log($"favour: {errand}, visitor {_favours.Visitor} is on the way");
            return;
        }

        if (Find(world, place.FavourTag + _favours.Visitor) is not { } squad) { Gone("is gone"); return; }

        Hold(world, squad);
        var slots = Members(world, squad).Where(s => Lives(world, s)).ToList();
        if (squad.SquadId < 0 || slots.Count == 0)
        {
            if (!_calledSeen) return;
            if (squad.SquadId < 0)
            {
                // The player has walked away from them. Those with leave to stay do, whoever watches.
                bool stays = !_going && _favours.Now is Errand.Feast or Errand.Lean or Errand.Game;
                if (stays && now < _favours.Until || !population.DespawnPlatoon(world, squad.Id)) return;

                if (!stays) { Gone("was left alone"); return; }

                log($"favour: {_favours.Now} ended with nobody there to see it");
                if (_favours.Now == Errand.Feast) { Empty(world, int.MaxValue); _favours.Drunk(now); books.Earn(FavourBook.FeastRenown); Guestbook.Note($"The Hounds drank {place.Called} dry, on the house."); }
                else if (_favours.Now == Errand.Lean) { _favours.Bored(now); books.Earn(1); }
                else _favours.Quiet(now);
                (_called, _going, _looksAt, _outSince) = (false, false, -1, -1);
                return;
            }

            Release(world, squad);
            Gone("is dead");
            return;
        }

        _calledSeen = true;
        if (slots.Any(s => CharacterFacts.Conscious(world.Characters.Cold(s)!))) _outSince = -1;
        else if (_outSince < 0) _outSince = now;
        else if (now - _outSince > Mutters && !_going)
        {
            log($"favour: visitor {_favours.Visitor} was knocked out");
            _favours.Lost(now);
            (_going, _goneBy, _looksAt) = (true, now + Recover, -1);
        }

        if (_going)
        {
            if (Leave(world, site, squad, slots, _goneBy, RoadEnd(world, site, post) ?? post, Members(world, squad).Count > slots.Count && bar.PlayerNear(world, Sight))) _called = _going = false;
            return;
        }

        if (Struck(world, slots))
        {
            log($"favour: the player's people went for the visitor ({_favours.Now})");
            if (_favours.Now is Errand.Hide or Errand.Credit) Turned(world, books);
            else world.Post($"The {(_favours.Theirs == Gang.StoneRats ? "Stone Rats" : _favours.Theirs)} won't forget that.");
            _favours.Attacked(now);
            // Once it is over whoever can walk goes home, or they would stand about in the bar for good.
            (_going, _goneBy, _looksAt) = (true, now + Recover, -1);
            return;
        }

        if (!bar.Ready) { _favours.Over(now); Go(); return; }

        int lead = slots.FirstOrDefault(s => world.Characters.Cold(s)!.RecordId is BarRecords.Hound or BarRecords.Grayflayer or BarRecords.Blackshifter or BarRecords.Twinblade or BarRecords.StoneRat, slots[0]);
        var others = slots.Where(s => s != lead).ToList();
        if (_favours.Now == Errand.Feast) { Feast(world, bar, site, books, lead, slots, now); return; }

        if (_favours.Now is Errand.Game or Errand.Sore) { StepGame(world, bar, site, books, post, lead, now); return; }

        var crowd = place.Shape.Crowd(second);
        for (int i = 0; i < others.Count; i++)
            if (Floor(world, site, crowd[i % crowd.Count]) is { } spot) GoTo(world, others[i], spot, 12);

        if (_favours.Now == Errand.Hunt && (_looksAt >= 0 || now >= _favours.Until)) { Count(world, site, lead, now); return; }

        if (_favours.Now == Errand.Who && (_looksAt >= 0 || now >= _favours.Until)) { Peek(world, bar, books, lead, now); return; }

        if (_looksAt >= 0)
        {
            var hide = place.Shape.Hides(second)[_looksAt];
            bool there = false;
            if (Floor(world, site, new(hide.X, place.Shape.FloorAt[0], hide.Z)) is { } corner)
            {
                GoTo(world, lead, corner, 22);
                there = Flat(world.Characters.Next[lead].Position, corner) < 26;
            }

            if (!there && now < _looksUntil || !Free(world, lead)) return;

            bool found = _favours.Searched(_looksAt);
            log($"favour: the seeker looked {Ledger.GangPages.Places[_looksAt]}, and {(found ? "found it" : "found nothing")}");
            Says(world, lead, found ? "Well, well. Nailed shut and all. You might have said, eh." : "Nothing. My mistake, eh. Good bar, this.");
            if (found) world.Post("The Hounds found the parcel. Neither gang is pleased.");
            Go();
            return;
        }

        if (now >= _favours.Until)
        {
            if (_favours.Now == Errand.Lean)
            {
                _favours.Bored(now);
                books.Earn(1);
                Quip(lead, "Al never said how long.");
                Quip(others.FirstOrDefault(lead), "My feet hurt.");
                world.Post("The Stone Rats got bored and left.");
                log("favour: the Stone Rats got nothing");
                Go();
                return;
            }

            // Not spoken to: a seeker looks for himself, and a parcel that is there is fetched and paid for all the same.
            if (_favours.Now == Errand.Seek) { Deny(world, now); return; }
            if (_favours.Now == Errand.Debt) { Answer(world, books, Reply.Never); return; }
            if (_favours.Now is Errand.Collect or Errand.Fetch) { Answer(world, books, Reply.Take); return; }

            log($"favour: nobody spoke to visitor {_favours.Visitor}");
            _favours.Over(now);
            Go();
            return;
        }

        if (Floor(world, site, place.Shape.Visitor(second)) is not { } stand) return;
        // To the counter.
        Stand(world, site, lead, stand, 12, 90);
        if (Flat(world.Characters.Next[lead].Position, stand) > 40 || !Quiet(world, lead) || now < _mutters) return;

        if (_mutter == 0) world.Post(_favours.Now switch
        {
            Errand.Table => $"A table of Hounds at {place.Called}. One of them wants a word.",
            Errand.Seek => $"A Hound at {place.Called} is asking about a parcel.",
            Errand.Cards => $"A Blackshifter at {place.Called} has an offer.",
            Errand.Hide => $"A drifter at {place.Called} needs help.",
            Errand.Hunt => $"The Twinblades are at {place.Called}, and looking for somebody.",
            Errand.Mattress => $"A Grayflayer at {place.Called} is asking about the beds.",
            Errand.Credit => $"A drifter at {place.Called} wants a bed for the night.",
            Errand.Debt => $"A Blackshifter at {place.Called} is looking for somebody.",
            Errand.Bale => $"Two Stone Rats at {place.Called} are asking about a bed.",
            Errand.Who => $"A Hound at {place.Called} is missing a bale.",
            Errand.Dues => $"Two Stone Rats at {place.Called} are here about protection.",
            Errand.Lean => "The Stone Rats are standing about, and nobody will pay for a drink next to them.",
            _ => $"A Grayflayer at {place.Called} wants a word.",
        });
        var lines = Muttered(_favours.Now);
        // The second Stone Rat has as much to say as the first.
        Says(world, _favours.Now is Errand.Dues or Errand.Lean or Errand.Bale && _mutter % 2 == 1 && others.Count > 0 ? others[0] : lead, lines[_mutter++ % lines.Length]);
        _mutters = now + Mutters;
        if (_favours.Now != Errand.Empty || _mutter < 2) return;

        // He has seen enough.
        _favours.Over(now);
        Go();

        void Go() => (_going, _goneBy, _looksAt) = (true, now, -1);

        void Gone(string how)
        {
            // As with the barkeep: a save drops a squad that never loaded.
            log($"favour: visitor {_favours.Visitor} {how}");
            if (!_going) _favours.Lost(now);
            (_called, _going, _looksAt, _outSince) = (false, false, -1, -1);
        }
    }

    static string[] Muttered(Errand errand) => errand switch
    {
        Errand.Parcel => ["Owner about? Quiet word.", "I can wait. I'm good at waiting.", "Don't get up. I'm not here."],
        Errand.Seek => ["Anyone seen a parcel? Anyone?", "Nailed shut. You'd know it if you saw it, eh.", "Somebody in here knows something."],
        Errand.Collect => ["I've come about a parcel.", "Two days, we said."],
        Errand.Empty => ["That's not where I left it. That's not anywhere.", "We'll remember this."],
        Errand.Hide => ["Is it safe in here? Don't say it out loud.", "I wasn't followed. I was followed a bit.", "Who do I ask about not being here?"],
        Errand.Hunt => ["Evening, all. Don't get up. We'll come to you.", "Such healthy people in here.", "Somebody's a long way from their ransom."],
        Errand.Dues => ["Nice bar. Does it burn?", "You're not meant to ask them that.", "It's in danger, this bar.", "From us. He forgot to say from us."],
        Errand.Lean => ["We're leaning. This is us leaning.", "I'm not leaning. It's sticky.", "Is it working?", "Dunno. Ask Al."],
        Errand.Bale => ["Have you got beds? For lying in?", "Don't tell them what it's for.", "It's not for us. We're awake.", "Where did we leave him?"],
        Errand.Who => ["Anybody else smell that?", "Somebody's sleeping well in there, eh."],
        Errand.Mattress => ["Just looking at your beds.", "Firm, are they? Good. Firm's good."],
        Errand.Fetch => ["I've come about the bed. Not to sleep in it.", "Somebody's had a lie-in."],
        Errand.Credit => ["Any beds left? Quiet ones?", "Is there a back way out? I'm only asking."],
        Errand.Debt => ["Somebody slept here. Somebody who owes us.", "I can wait. It's twenty percent a week."],
        Errand.Cards => ["Owner? I've an offer. It's about your table.", "I like this table. I like who sits at it.", "No hurry. The house never hurries."],
        _ => ["Who runs this place, eh?", "Hoy! Five of us, and nobody pouring!", "Dry walk from Shark. Very dry."],
    };

    /// <summary>
    /// The Hounds drink: on every seat they can find, for nothing, until the shelf is bare.
    /// </summary>
    void Feast(World world, BarSite bar, BuildSite site, BarState books, int lead, List<int> slots, double now)
    {
        Seat(world, bar, books, slots);
        IReadOnlyList<Vector3> crowd = [.. place.Shape.Crowd(books.Stage == BarStage.House), place.Shape.Visitor(books.Stage == BarStage.House)];
        for (int i = 0; i < slots.Count; i++)
            if (world.Characters.Cold(slots[i])?.Running?.Row != SeatRow
                && Floor(world, site, crowd[i % crowd.Count]) is { } spot) GoTo(world, slots[i], spot, 12);

        if (now >= _favours.Until)
        {
            Empty(world, int.MaxValue);
            _favours.Drunk(now);
            books.Earn(FavourBook.FeastRenown);
            Says(world, lead, "Good bar. The Hounds won't forget it, eh.");
            Owner(world, "That's every bottle. They've even had the dregs.");
            world.Post("The Hounds have drunk the shelf dry. They like it here.");
            Guestbook.Note($"The Hounds drank {place.Called} dry, on the house.");
            log("favour: the Hounds have had enough");
            (_going, _goneBy) = (true, now);
            return;
        }

        if (now < _mutters) return;

        string[] lines = ["Another! Same price!", "Who's paying? Not me!", "This one's empty. This one's empty and all.", "What's the good stuff? Bring that.", "To whoever's paying!"];
        int who = slots[_mutter % slots.Count];
        if (Quiet(world, who)) Says(world, who, lines[_mutter % lines.Length]);
        Empty(world, 4);
        _mutter++;
        _mutters = now + Mutters;
    }

    /// <summary>
    /// Takes up to <paramref name="most"/> drinks off the barkeep's shelf. It is restocked daily.
    /// </summary>
    void Empty(World world, int most)
    {
        if (Find(world, _keeper.Tag) is not { SquadId: >= 0 and var squad } || world.Squads.Find(squad)?.Shop is not { } shop) return;
        for (; most > 0 && shop.Stock.Items.FirstOrDefault(i => i.Record is BarRecords.Rum or BarRecords.Grog or BarRecords.Sake) is { } drink; most--) shop.Stock.RemoveOne(drink);
    }

    /// <summary>
    /// What the player told the visitor, from the talk.
    /// </summary>
    public void Answer(World world, BarState books, Reply reply)
    {
        double now = world.GameHours;
        if (_favours.Now == Errand.Dawn) { Thanked(world, books, reply, now); return; }
        if (_favours.Now is Errand.Found or Errand.Slips or Errand.Up) { Woken(world, books, reply, now); return; }
        if (!_called || _going || _looksAt >= 0) return;
        if (reply == Reply.Deny && _favours.Now is Errand.Hunt or Errand.Who) { (_looksAt, _looksUntil) = (Heads, now + Looks); return; }
        if (reply == Reply.Deny) { if (_favours.Now == Errand.Seek) Deny(world, now); return; }

        var asked = _favours.Now;
        if (reply == Reply.Refund && world.Player.Money < FavourBook.Loss || reply == Reply.Pay && world.Player.Money < FavourBook.Dues || reply == Reply.Him && Minder(world) is null || reply == Reply.Cover && world.Player.Money < FavourBook.Debt || reply == Reply.Square && world.Player.Money < FavourBook.Bale
            || _favours.Answer(reply, now) is not { } pays) return;

        log($"favour: {asked}, {reply}");
        world.Player.Money += pays;
        if (asked == Errand.Collect)
        {
            books.Earn(FavourBook.KeptRenown);
            world.Post($"{pays:N0} cats from the Grayflayers.");
            Guestbook.Note($"Kept a parcel for the Grayflayers at {place.Called}, and never asked.");
        }
        else if (reply == Reply.HandOver) Guestbook.Note($"Gave the Hounds back a parcel the Grayflayers had hidden at {place.Called}.");

        else if (asked == Errand.Fetch)
        {
            books.Earn(FavourBook.KeptRenown);
            world.Post($"{pays:N0} cats from the Grayflayers.");
            Guestbook.Note($"Let somebody sleep on a Grayflayer crate at {place.Called}, and never said.");
        }

        if (asked == Errand.Sore) Settled(world, books, reply);
        if (asked is Errand.Hide or Errand.Hunt or Errand.Dues or Errand.Lean or Errand.Credit or Errand.Debt or Errand.Who) After(world, books, asked, reply);
        if (_favours.Now == Errand.Hidden && asked == Errand.Hide || _favours.Now == Errand.Abed) return;
        if (_favours.Now == Errand.Lean) (_mutter, _mutters) = (0, now + 0.2);
        else if (_favours.Now == Errand.Game) (_loser, _loserSent, _rounds, _mutter, _mutters) = (_favours.Visitor, false, 0, 0, now + 0.2);
        else if (_favours.Now == Errand.Feast)
        {
            (_mutter, _mutters) = (0, now + 0.3);
            Owner(world, "There goes the shelf.");
            world.Post("The Hounds drink for nothing today. Nobody else will be paying either.");
        }
        else (_going, _goneBy) = (true, now);
    }

    /// <summary>
    /// The seeker looks for himself, in one place.
    /// </summary>
    void Deny(World world, double now) => (_looksAt, _looksUntil) = (new Random((int)(now * 60) * 7919 + _favours.Visitor).Next(FavourBook.Places), now + Looks);

    /// <summary>
    /// Before the Hound comes, a guest has heard of him.
    /// </summary>
    void Rumour(World world, double now)
    {
        if (_favours is not { Now: Errand.Held, Sought: false, Mentioned: false, Spot: >= 0 } || now < _favours.SeekAt - 8) return;

        if (!Remark(world, "There's a Hound going door to door about a parcel. I said, what parcel?")) return;

        _favours.Mentioned = true;
        log("favour: a guest has heard of the seeker");
    }

    /// <summary>
    /// Whether the player's people go for any of them.
    /// </summary>
    static bool Struck(World world, List<int> slots)
    {
        var table = world.Characters;
        for (int i = 0; i < table.HighWater; i++)
            if (table.Next[i].Alive && table.Cold(i) is { IsPlayer: true, Running: { Task: CharacterTask.Attack, Row: TaskType.FocusedMeleeAttack or TaskType.UnprovokedFocusedMeleeAttack } run } && table.TryResolveNext(run.Target, out int foe) && slots.Contains(foe)) return true;
        return false;
    }

    static bool Quiet(World world, int slot) => Free(world, slot) && world.Characters.Next[slot].Task != (byte)CharacterTask.Talk;

    static void Says(World world, int slot, string line) => world.Bark(world.Characters.IdOf(slot), line);

    /// <summary>
    /// Has the owner, while it is still them who pours, say something.
    /// </summary>
    void Owner(World world, string line)
    {
        if (_keeper is not { Number: 0, Gone: false } || Find(world, place.OwnersTag) is not { } squad) return;
        foreach (int slot in Loaded(world, squad).Where(s => Lives(world, s) && Quiet(world, s))) Says(world, slot, line);
    }

    static void Release(World world, Platoon squad)
    {
        PopulationSystem.HoldPlatoon(world, squad.Id, false);
        squad.ModTag = "";
    }

    void WriteFavours(BinaryWriter w)
    {
        _favours.Write(w);
        w.Write(_called);
        w.Write(_going);
        w.Write(_goneBy);
        w.Write(_loser);
        w.Write(_loserSent);
        w.Write(_rounds);
    }

    void ReadFavours(BinaryReader? r, bool finished = true)
    {
        (_loser, _loserSent, _loserSeen, _rounds) = (0, false, false, 0);
        _quips.Clear();
        _job = null;
        (_favours, _called, _going, _goneBy, _calledSeen, _looksAt, _mutter, _mutters, _outSince) = (r is null ? new() : FavourBook.Read(r, finished), false, false, 0, false, -1, 1, 0, -1);
        if (r is not null) (_called, _going, _goneBy) = (r.ReadBoolean(), r.ReadBoolean(), r.ReadDouble());
        if (r is not null) (_loser, _loserSent, _rounds) = (r.ReadInt32(), r.ReadBoolean(), r.ReadInt32());
    }
}
