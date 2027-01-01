using System.Numerics;
using Meitou.Data.Gameplay.Ai;
using Meitou.Data.Gameplay;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// The barkeep and the guests. The owner, Halen at The Hub, waits outside until the bar is open, then stands behind the counter; when he is lost another can be hired.
/// Guests come in
/// small parties from The Hub's side, sit for some hours and go again. Losing one costs nothing.
/// </summary>
sealed partial class BarPeople(BarPlace place, PopulationData data, PopulationSystem population, ProductionSystem? production, Action<string> log)
{
    /// <summary>
    /// The task row a guest sits on (README "Numbers").
    /// </summary>
    public const TaskType SeatRow = (TaskType)5800;

    /// <summary>
    /// Guests come and go this far out, and only while someone of the player's is within <see cref="Watched"/> to see them.
    /// </summary>
    const float Road = 1500, Watched = 5000;

    /// <summary>
    /// A barkeep further than this from the bar, or held by somebody, is missing; after so many game hours of it, gone for good.
    /// </summary>
    const float Near = 600;
    const double Patience = 24;

    /// <summary>
    /// The cats a barkeep can pay for what is sold to them, until the next restock.
    /// </summary>
    internal const int Pocket = 500;

    const int Party = 3;

    /// <summary>
    /// What the hired barkeeps are called, one after the other.
    /// </summary>
    static readonly string[] Names = ["Tibbs", "Oda", "Marl", "Pell", "Hobb", "Tansy", "Dace", "Nell"];

    // How far from their place the barkeep still is behind the counter.
    const float AtCounter = 30;

    /// <summary>
    /// The owner, number 0, or the so many-th hired after them.
    /// </summary>
    sealed class Keeper(BarPlace place, int number)
    {
        public int Number => number;
        public string Tag => number == 0 ? place.OwnersTag : place.KeeperTag + number;
        public bool Made, Gone;

        /// <summary>
        /// Whether they have been behind the counter since the bar was last ready.
        /// </summary>
        public bool In;

        /// <summary>
        /// The game hour they were first missed at, moved on by every hour nobody could have seen them in; negative while they are about.
        /// </summary>
        public double Missing = -1;

        /// <summary>
        /// The game hour of the last look; negative before the first.
        /// </summary>
        public double Looked = -1;

        /// <summary>
        /// Made again, and seen, in this loaded game.
        /// </summary>
        public bool Again, Seen;

        /// <summary>
        /// The shop's restocks when last looked at, or -1.
        /// </summary>
        public int Fills = -1;
    }

    /// <summary>
    /// A party of guests: its number, how many, the game hour it leaves at, and the hour it gets up at while it has beds for the night, else -1.
    /// </summary>
    sealed record Guests(int Number, int Count, double Until, double Abed = -1);

    /// <summary>
    /// The game hours between two drinks of one guest, give or take a third.
    /// </summary>
    const double DrinkEvery = 3;

    /// <summary>
    /// The colour the game floats a shopper's price in, as its text boxes take it.
    /// </summary>
    internal const string PriceYellow = "#FFFF99";

    /// <summary>
    /// How near its seat somebody sits rather than walks there.
    /// </summary>
    const float OnSeat = 12;

    /// <summary>
    /// The game hour each one on a seat pays for a drink at. Not saved: after a load they start on another.
    /// </summary>
    readonly Dictionary<CharacterId, double> _drinks = [];

    /// <summary>
    /// The hours between two crews of mercenaries.
    /// </summary>
    const double CrewEvery = 48;

    readonly List<Guests> _parties = [];
    Keeper _keeper = new(place, 0);
    bool _note;
    /// <summary>
    /// The mercenaries at the bar, and the game hour the next ones are due at; negative before the House stands.
    /// </summary>
    Guests? _crew;
    double _crewDue = -1;
    int _crews, _crewCount;

    /// <summary>
    /// Somebody who comes with a piece of the bar and keeps to its stool: the card dealer and the arm wrestler.
    /// </summary>
    sealed class Regular(string name, string tag, string squad, string upgrade, string seat, string loss)
    {
        public string Name => name;
        public string Tag => tag + Number;
        public string Squad => squad;
        public string Upgrade => upgrade;
        public string Seat => seat;
        public string Loss => loss;

        /// <summary>
        /// The number of this one, the first being 0.
        /// </summary>
        public int Number;

        /// <summary>
        /// Whether they were sent; sent again, and seen, in this loaded game.
        /// </summary>
        public bool Sent, Again, Seen;

        /// <summary>
        /// The game hour the next one is due at, and the hour this one was first missed at, or -1.
        /// </summary>
        public double Due, Missing = -1;

        public void Set(int number, bool sent, double due, double missing) => (Number, Sent, Again, Seen, Due, Missing) = (number, sent, false, false, due, missing);

        public void Write(BinaryWriter w)
        {
            w.Write(Number);
            w.Write(Sent);
            w.Write(Due);
            w.Write(Missing);
        }

        public void Read(BinaryReader r) => Set(r.ReadInt32(), r.ReadBoolean(), r.ReadDouble(), r.ReadDouble());
    }

    readonly Regular _dealer = new("dealer", place.DealerTag, BarRecords.DealerSquad, Upgrades.Cards, BarLayout.DealerSeat,
        "The card dealer is gone. Another will hear of the empty stool soon enough.");
    readonly Regular _wrestler = new("arm wrestler", place.WrestlerTag, BarRecords.WrestlerSquad, Upgrades.Wrestling, BarLayout.WrestlerSeat,
        "The arm wrestler is gone. Another will come for the table soon enough.");
    double _next;
    int _count, _roadTry, _refusals;
    Vector3? _road;
    string _said = "";

    /// <summary>
    /// Whether the owner is no longer there to sell the bar, so that the note on its door does.
    /// </summary>
    public bool NoteUp => _note;

    /// <summary>
    /// The guests that are on a seat or on their way to one.
    /// </summary>
    public int Seated { get; private set; }

    /// <summary>
    /// How many guests the bar draws at once.
    /// </summary>
    internal static int Draws(bool house, IReadOnlySet<string> done) =>
        (house ? 6 : 2) + (!house && done.Contains(Upgrades.Table) ? 1 : 0) + (!done.Contains(Upgrades.Benches) ? 0 : house ? 1 : 2)
        + (done.Contains(Upgrades.Upstairs) ? 2 : 0) + (done.Contains(Upgrades.Canopy) ? 1 : 0);

    /// <summary>
    /// The game hours to the next party: a sign and lamp posts bring them sooner.
    /// </summary>
    internal static double Wait(BarState books) => 3.0 - (books.Done.Contains(Upgrades.Sign) ? 1 : 0) - (books.Done.Contains(Upgrades.LampPosts) ? 0.5 : 0);

    public void Step(World world, BarSite bar, BuildSite site, BarState books)
    {
        var post = BarSite.Out(site, place.Shape.Post);
        StepKeeper(world, bar, site, books, post);
        StepGuests(world, bar, site, books, post);
        StepCrew(world, bar, site, books, post);
        StepRegular(_dealer, world, bar, site, books, post);
        StepRegular(_wrestler, world, bar, site, books, post);
        StepBouncer(world, bar, site, books, post);
        StepLookout(world, bar, site, books, post);
        StepFavours(world, bar, site, books, post);
    }

    void Once(string line)
    {
        if (line == _said) return;
        _said = line;
        log(line);
    }

    #region The barkeep

    /// <summary>
    /// Sees to Halen, or to the one hired after: their squad, whether they are still about, and where they stand.
    /// </summary>
    void StepKeeper(World world, BarSite bar, BuildSite site, BarState books, Vector3 post)
    {
        _barkeep = _outside = -1;
        if (_keeper.Number != books.Keepers) _keeper = new(place, books.Keepers);
        var keeper = _keeper;
        if (keeper.Gone) { books.LoseKeeper(); return; }

        var squad = Find(world, keeper.Tag);
        if (keeper.Made && squad is null)
        {
            // A save drops a squad that never loaded: it is made again, once per loaded game. One seen since and then gone was taken away.
            if (keeper.Seen || keeper.Again) { Lose(world, books, null, "is gone for good"); return; }
            log($"{keeper.Tag} is gone: made again");
            (keeper.Made, keeper.Again) = (false, true);
        }

        if (!keeper.Made)
        {
            // Halen is there from the start; the others come up the road.
            bool road = keeper.Number > 0 && _road is not null;
            if (keeper.Number > 0 && !bar.PlayerNear(world, Watched)) return;
            keeper.Made = Send(world, bar, keeper.Number == 0 ? place.OwnerSquad : place.KeeperSquad, keeper.Tag, road ? _road!.Value : post, 0, road ? 80 : 30, 0);
            squad = Find(world, keeper.Tag);
        }

        if (squad is null) return;

        Hold(world, squad);
        var slots = Loaded(world, squad);
        keeper.Seen |= slots.Count > 0;
        if (slots.Any(s => !Lives(world, s))) { Lose(world, books, squad, "is dead"); return; }

        double now = world.GameHours;
        bool about = slots.Count > 0 || bar.PlayerNear(world, Road);
        if (!about && keeper.Missing >= 0 && keeper.Looked >= 0) keeper.Missing += now - keeper.Looked;
        keeper.Looked = now;
        if (slots.Any(s => AtLarge(world.Characters.Cold(s)!) && Flat(world.Characters.Next[s].Position, site.Position) < Near)) keeper.Missing = -1;
        else if (about && keeper.Missing < 0) keeper.Missing = now;
        if (about && keeper.Missing >= 0 && now - keeper.Missing >= Patience) { Lose(world, books, squad, "is gone for good"); return; }

        if (keeper.Number == 0 && books.Stage == BarStage.ForSale)
        {
            bool up = keeper.Missing >= 0 && now - keeper.Missing >= 1;
            if (up && !_note) world.Post($"{place.Owner} is gone. A note on the bar's door still names the price.");
            _note = up;
        }

        _barkeep = slots.Count > 0 ? slots[0] : -1;
        // Still out there once the bar opens, or newly hired: on the way in to the counter.
        keeper.In = bar.Ready && (keeper.In || _barkeep >= 0 && Floor(world, site, place.Shape.Barkeep(books.Stage == BarStage.House)) is { } inside
            && Vector3.Distance(world.Characters.Next[_barkeep].Position, inside) < AtCounter);
        _outside = keeper.In ? -1 : _barkeep;
        foreach (int slot in slots)
        {
            // The game gives a restocked shop 3,000 cats or more. A barkeep has pocket money, so nobody sells a day's loot here.
            if (world.Squads.Find(world.Characters.Cold(slot)!.SquadId) is { Shop: { } shop } till && shop.Fills != keeper.Fills)
            {
                if (keeper.Fills >= 0 || till.Money >= 3000)
                {
                    till.Money = Pocket;
                    // The House keeps twice as much behind the counter, and more kinds.
                    if (books.Stage == BarStage.House)
                    {
                        foreach (var item in shop.Stock.Items) item.Quantity *= 2;
                        foreach (var (good, count) in place.HouseGoods)
                            if (data.Items.Create(good, count) is { } more) shop.Stock.Add(more);
                    }
                }

                keeper.Fills = shop.Fills;
            }

            if (keeper.Number > 0) world.Characters.Cold(slot)!.Name = Names[(keeper.Number - 1) % Names.Length];
            bool house = books.Stage == BarStage.House;
            if (!bar.Ready) GoTo(world, slot, Danger(world, site) && Ground(world, site, place.Shape.Cover) is { } cover ? cover : post);
            else if (Floor(world, site, place.Shape.Barkeep(house)) is { } counter) GoTo(world, slot, counter, 8);
            Look(world, slot, site, bar.Ready ? place.Shape.BarkeepYaw(house) : 0);
        }
    }

    /// <summary>
    /// Has the barkeep's shop restock now, not at the day's end.
    /// </summary>
    public void Restock(World world)
    {
        if (Find(world, _keeper.Tag) is { SquadId: >= 0 and var squad } && world.Squads.Find(squad)?.Shop is { } shop) shop.NextRestockTick = world.Tick;
    }

    /// <summary>
    /// The barkeep is no more: the squad is the game's to clear away, and the ledger offers to hire another.
    /// </summary>
    void Lose(World world, BarState books, Platoon? squad, string how)
    {
        if (squad is not null)
        {
            PopulationSystem.HoldPlatoon(world, squad.Id, false);
            squad.ModTag = "";
        }

        string who = _keeper.Number == 0 ? place.Owner : "The barkeep";
        bool told = _note;
        (_keeper.Gone, _note) = (true, _keeper.Number == 0);
        log($"{_keeper.Tag} {how}");
        books.LoseKeeper();
        if (books.Stage == BarStage.ForSale && told) return;

        world.Post($"{who} {how}. " + books.Stage switch
        {
            BarStage.ForSale => "A note on the bar's door still names the price.",
            BarStage.Wreck => $"Once {place.Called} is open, its ledger can find somebody to pour.",
            _ => "The till takes half until you hire another from the ledger.",
        });
    }

    /// <summary>
    /// Whether nobody carries, cages or owns them.
    /// </summary>
    static bool AtLarge(CharacterCold cold) => cold is { IsImprisoned: false, SlaveState: 0 } && cold.CarriedBy.IsNone;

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
            if (Find(world, place.GuestTag + party.Number) is not { } squad) { _parties.RemoveAt(i); continue; }

            Hold(world, squad);
            var slots = Loaded(world, squad).Where(s => Lives(world, s)).ToList();
            if (party.Abed < 0 && bar.Ready && now < party.Until) party = TurnIn(world, bar, books, party, slots);
            if (party.Abed >= 0) party = Sleep(world, bar, site, books, party, slots);
            _parties[i] = party;
            if (party.Abed >= 0) continue;

            // The Hounds take every seat.
            bool leaves = now >= party.Until || !books.Open || _favours.Now == Errand.Feast;
            if (!leaves) { if (bar.Ready) Seat(world, bar, books, slots); }
            else if (Leave(world, site, squad, slots, party.Until, road ?? post)) _parties.RemoveAt(i);
        }

        if (_favours.Now == Errand.Feast) return;

        // Behind a locked door the bar is shut: they would only stand about in the wild.
        if (!bar.Ready || !bar.PlayerNear(world, Watched) || world.Fixtures.AllDoorsLocked(site.Id)) return;

        int room = Draws(books.Stage == BarStage.House, books.Done) - _parties.Sum(p => p.Count) + Lodgers;
        // The canopy is the mercenaries' while they are here.
        if (_crew is not null && books.Done.Contains(Upgrades.Canopy)) room--;

        // Nobody in: it has been open a while without anyone to see it, so the first ones are at the door already.
        bool first = _parties.Count == 0;
        if (room <= 0 || !first && now < _next) return;

        if (!first && road is null) return;

        var dice = new Random(_count * 7919 + 17);
        int number = _count, count = Math.Min(room, 1 + dice.Next(Party));
        if (!Send(world, bar, BarRecords.GuestSquad, place.GuestTag + number, first ? post : road!.Value, 0, first ? 40 : 80, count)) return;

        _count++;

        _parties.Add(new(number, count, now + 5 + dice.NextDouble() * 6));
        _next = now + (first ? 0.5 : Wait(books) * (0.6 + dice.NextDouble() * 0.8));
        log($"guests {number}: {count}, until hour {_parties[^1].Until:0.0}");
    }

    /// <summary>
    /// Sends a squad off up the road. True once it is gone: well away, or two hours late. With one of them lying <paramref name="dead"/> where the
    /// player might see, only when late: nobody is to vanish from under a looter.
    /// </summary>
    bool Leave(World world, BuildSite site, Platoon squad, List<int> slots, double until, Vector3 to, bool dead = false)
    {
        bool away = !dead && slots.All(s => Flat(world.Characters.Next[s].Position, site.Position) > Road - 250) || world.GameHours >= until + 2;
        if (away && population.DespawnPlatoon(world, squad.Id)) return true;

        foreach (int slot in slots)
        {
            Wake(world, slot);
            if (!Free(world, slot)) continue;
            if (world.Characters.Cold(slot)?.Running?.Row == SeatRow) TaskStart.End(world, slot, TaskEnd.Stopped);
            GoTo(world, slot, to);
        }

        return false;
    }

    /// <summary>
    /// The card dealer or the arm wrestler, once there is a table for them: they walk in, keep to their stool, and wait outside while the bar is rebuilt. One who dies, is taken away or
    /// stays lost for a day is followed by another the day after.
    /// </summary>
    void StepRegular(Regular who, World world, BarSite bar, BuildSite site, BarState books, Vector3 post)
    {
        if (!books.Done.Contains(who.Upgrade)) return;

        double now = world.GameHours;
        string tag = who.Tag;
        var squad = Find(world, tag);
        if (who.Sent && squad is null)
        {
            // As with the barkeep: a save drops a squad that never loaded.
            if (who.Seen || who.Again) { Lost("gone"); return; }
            (who.Sent, who.Again) = (false, true);
        }

        if (!who.Sent)
        {
            if (now < who.Due || !bar.Ready || !bar.PlayerNear(world, Watched)) return;
            who.Sent = Send(world, bar, who.Squad, tag, RoadEnd(world, site, post) ?? post, 0, 80, 0);
            squad = Find(world, tag);
            if (who.Sent) log($"{who.Name} {who.Number} is on the way");
        }

        if (squad is null) return;

        Hold(world, squad);
        var slots = Members(world, squad);
        if (slots.Count == 0) return;

        who.Seen = true;
        int slot = slots[0];
        if (!Lives(world, slot)) { Lost("dead"); return; }

        // The road is the way they come, so it is not lost.
        if (AtLarge(world.Characters.Cold(slot)!) && Flat(world.Characters.Next[slot].Position, site.Position) < Road + 500) who.Missing = -1;
        else if (who.Missing < 0) who.Missing = now;
        if (who.Missing >= 0 && now - who.Missing >= Patience) { Lost("taken away"); return; }
        if (!Free(world, slot)) return;

        if (!bar.Ready) { GoTo(world, slot, post, 40); return; }
        if (production is null || world.Characters.Cold(slot)!.Running?.Row == SeatRow) return;
        if (bar.Pieces.GetValueOrDefault(who.Seat) is { } stool && world.Buildings.Find(stool) is { Complete: true } && production.CanSit(world, slot, stool) == SeatAnswer.Seated)
            production.SitOn(world, slot, stool, SeatRow, TaskSource.Goal);

        void Lost(string how)
        {
            if (squad is not null)
            {
                PopulationSystem.HoldPlatoon(world, squad.Id, false);
                squad.ModTag = "";
            }

            log($"{who.Name} {who.Number} is {how}");
            world.Post(who.Loss);
            who.Set(who.Number + 1, false, now + 24, -1);
        }
    }

    /// <summary>
    /// The game's own mercenary crew, the kind that drinks in The Hub: once the House and its canopy stand one comes by every few
    /// days and drinks under the canopy for a day or so: five to seven at once are too many for the room inside.
    /// Their talk, price and contract are the game's. Once hired they are no longer ours, and go home to The Hub when the job is done.
    /// </summary>
    void StepCrew(World world, BarSite bar, BuildSite site, BarState books, Vector3 post)
    {
        if (books.Stage != BarStage.House || !books.Done.Contains(Upgrades.Canopy)) return;

        double now = world.GameHours;
        if (_crewDue < 0) _crewDue = now + 6;
        if (_crew is { } crew)
        {
            if (Find(world, place.CrewTag + crew.Number) is not { } squad) { Next(); return; }

            var board = squad.SquadId < 0 ? null : world.Squads.Find(squad.SquadId)?.Ai;
            if (board?.Contract is not null)
            {
                PopulationSystem.HoldPlatoon(world, squad.Id, false);
                squad.ModTag = "";
                // Back to what the game gives them, for when the contract is over.
                if (data.Ai.Package(BarRecords.GoHome) is { } home && data.Ai.Package(BarRecords.HangOut) is { } hang) board.ReplaceAll([new(0, home), new(1, hang)]);
                foreach (int slot in Members(world, squad))
                    if (world.Characters.Cold(slot)?.Running?.Row == SeatRow) TaskStart.End(world, slot, TaskEnd.Stopped);
                log($"mercenaries {crew.Number}: hired");
                Next();
                return;
            }

            Hold(world, squad);
            // Theirs would take them to The Hub's bar.
            if (board is not null && board.Replacement?.Id != BarRecords.StandAbout && data.Ai.Package(BarRecords.StandAbout) is { } stand) board.Replace(stand);
            var slots = Members(world, squad).Where(s => Lives(world, s)).ToList();
            _crewCount = slots.Count;
            if (now >= crew.Until || !books.Open) { if (Leave(world, site, squad, slots, crew.Until, RoadEnd(world, site, post) ?? post)) Next(); }
            else if (bar.Ready)
            {
                Seat(world, bar, books, slots, crew: true);
                for (int i = 0; i < slots.Count; i++)
                    if (world.Characters.Cold(slots[i])?.Running?.Row != SeatRow && Ground(world, site, place.Shape.Standing[i % place.Shape.Standing.Count]) is { } spot) GoTo(world, slots[i], spot, 10);
            }

            return;
        }

        if (now < _crewDue || !books.Open || !bar.Ready || !bar.PlayerNear(world, Watched) || world.Fixtures.AllDoorsLocked(site.Id)) return;
        if (RoadEnd(world, site, post) is not { } road) return;

        // Not while they would come to fight.
        int guild = data.FactionIndex(BarRecords.MercenaryGuild);
        if (guild < 0 || data.Relations.Get(guild, world.Player.Faction) <= FactionRelations.HostileThreshold) { _crewDue = now + CrewEvery; return; }
        if (!Send(world, bar, BarRecords.Mercenaries, place.CrewTag + _crews, road, 0, 80, 0, guild)) return;

        _crew = new(_crews++, 0, now + 24 + new Random(_crews * 7919 + 5).NextDouble() * 12);
        log($"mercenaries {_crew.Number}, until hour {_crew.Until:0.0}");
        world.Post($"Mercenaries are on their way to {place.Called}. Their captain is for hire.");

        void Next()
        {
            _crew = null;
            _crewCount = 0;
            _crewDue = now + CrewEvery;
        }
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
    void Seat(World world, BarSite bar, BarState books, List<int> slots, bool crew = false)
    {
        if (production is null || slots.Count == 0) return;

        var seats = place.Shape.Of(books.Stage == BarStage.House, books.Done).Where(p => p.Seat && (p.Outdoors ? crew || _crew is null : !crew))
            .Select(p => (Id: bar.Pieces.GetValueOrDefault(p.Key), Out: p.Outdoors)).Where(p => p.Id is not null && world.Buildings.Find(p.Id) is { Complete: true }).ToList();
        foreach (int slot in slots)
        {
            if (world.Characters.Cold(slot)?.Running?.Row == SeatRow) { Seated++; Drink(world, books, slot); continue; }
            if (!Free(world, slot)) continue;

            // Not the same seats every evening, and those outside once it is full inside.
            int from = (slot * 31 + _count) % Math.Max(1, seats.Count);
            string? free = seats.Skip(from).Concat(seats.Take(from)).OrderBy(p => p.Out).Select(p => p.Id).FirstOrDefault(id => production.CanSit(world, slot, id!) == SeatAnswer.Seated);
            if (free is null) { if (seats.Count > 0) Once($"a guest finds no seat: {production.CanSit(world, slot, seats[0].Id!)}"); continue; }
            if (production.SitOn(world, slot, free, SeatRow, TaskSource.Goal) == SeatAnswer.Seated) Seated++;
        }
    }

    /// <summary>
    /// What a drink costs: the day's takings shared out over what as many guests as the bar draws, and the <paramref name="crew"/> outside, drink in a
    /// day. <paramref name="dice"/>, 0 to 1, makes it a quarter more or less.
    /// </summary>
    internal static int Price(BarState books, int crew, double dice)
    {
        double drinks = (Draws(books.Stage == BarStage.House, books.Done) + crew) * 24 / DrinkEvery;
        return Math.Max(1, (int)Math.Round(books.Takings / drinks * (0.75 + dice / 2)));
    }

    /// <summary>
    /// Has somebody on a seat pay for a drink when one is due, and floats what they paid over their head as the game does a shopper's price.
    /// </summary>
    void Drink(World world, BarState books, int slot)
    {
        ref readonly var hot = ref world.Characters.Next[slot];
        if (world.Characters.Cold(slot)?.OperateSite is not { } id || world.Buildings.Find(id) is not { } seat || Flat(hot.Position, seat.Position) > OnSeat) return;

        double now = world.GameHours;
        var who = world.Characters.IdOf(slot);
        var dice = new Random(slot * 7919 + (int)(now * 60));
        if (!_drinks.TryGetValue(who, out double due))
        {
            foreach (var gone in _drinks.Where(d => d.Value < now - DrinkEvery).Select(d => d.Key).ToList()) _drinks.Remove(gone);
            _drinks[who] = now + 0.25 + dice.NextDouble();
            return;
        }

        if (now < due) return;

        _drinks[who] = now + DrinkEvery * (2 + 2 * dice.NextDouble()) / 3;
        int paid = now < books.DryUntil ? 0 : books.Drink(Price(books, _crewCount, dice.NextDouble()));
        if (paid > 0) world.Floaters?.Enqueue(new Floater(FloaterKind.Text, who, hot.Position, false, false, $"{PriceYellow}+{paid} cat{(paid == 1 ? "" : "s")}", default, default));
    }

    #endregion

    #region Squads

    static Platoon? Find(World world, string tag) => world.Platoons.All.FirstOrDefault(p => p.ModTag == tag);

    bool Send(World world, BarSite bar, string template, string tag, Vector3 at, float from, float to, int most, int faction = -1)
    {
        if (Find(world, tag) is not null) return true;

        // The game tries the same few spots each time it is asked, so after a refusal it is asked for a wider ring.
        int id = population.SpawnPlatoon(world, faction < 0 ? data.FactionIndex(BarRecords.Drifters) : faction, template, bar.TownIndex, new(at.X, at.Z), from, to + 10 * (_refusals % 20),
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
    public bool Keeps(World world, in RemovalAsk ask) => ask.Kind is RemovalKind.PlatoonDespawned or RemovalKind.PlatoonOrphaned
        && world.Platoons.Find(ask.Platoon)?.ModTag is { } tag && place.Has(tag);

    /// <summary>
    /// <see cref="CharacterHot.Alive"/> says only that the slot is taken: the dead lie in theirs.
    /// </summary>
    internal static bool Lives(World world, int slot) => world.Characters.Next[slot].Alive && world.Characters.Cold(slot)?.Medical is not { Dead: true };

    /// <summary>
    /// Whether they can be told where to go: any order would break off a fight or a flight, and one out cold or held goes nowhere.
    /// </summary>
    static bool Free(World world, int slot) => world.Characters.Cold(slot) is { InCombat: false, Fleeing: false, IsImprisoned: false } cold && CharacterFacts.Conscious(cold);

    List<int> Loaded(World world, Platoon squad) =>
        Members(world, squad).Where(i => world.Characters.Cold(i)!.RecordId is { } record && (record == place.OwnerRecord || record is BarRecords.Keeper or BarRecords.Guest)).ToList();

    static List<int> Members(World world, Platoon squad)
    {
        var slots = new List<int>();
        if (squad.SquadId < 0) return slots;

        var table = world.Characters;
        for (int i = 0; i < table.HighWater; i++)
            if (table.Next[i].Alive && table.Cold(i) is { } cold && cold.SquadId == squad.SquadId) slots.Add(i);
        return slots;
    }

    static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));

    /// <summary>
    /// Turns somebody who stands about to <paramref name="yaw"/> in the building's measure.
    /// </summary>
    static void Look(World world, int slot, BuildSite site, float yaw)
    {
        if (!Free(world, slot) || world.Characters.Next[slot].Task != (byte)CharacterTask.Idle) return;

        var way = Vector3.Transform(Vector3.Transform(Vector3.UnitZ, Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw * MathF.PI / 180)), site.Rotation);
        world.Characters.Next[slot].Yaw = MathF.Atan2(way.X, way.Z);
    }

    static void GoTo(World world, int slot, Vector3 at, float within = 25)
    {
        if (!Free(world, slot)) return;

        ref readonly var hot = ref world.Characters.Next[slot];
        if (Flat(hot.Position, at) < within && MathF.Abs(hot.Position.Y - at.Y) < 30 || hot.Task == (byte)CharacterTask.GoTo) return;
        TaskStart.Walk(world, slot, at, 0, TaskType.TravelToTargetPackage, TaskSource.Goal);
    }

    /// <summary>
    /// A spot on the ground outside; null until it can be walked.
    /// </summary>
    static Vector3? Ground(World world, BuildSite site, Vector3 local)
    {
        var at = BarSite.Out(site, local);
        return world.Walkability.AwaitsMesh(at.X, at.Z) ? null : at with { Y = world.Walkability.TerrainHeight(at.X, at.Z) };
    }

    /// <summary>
    /// A point of the building's floor; null until its inside can be walked.
    /// </summary>
    static Vector3? Floor(World world, BuildSite site, Vector3 local)
    {
        var at = BarSite.Out(site, local);
        return world.Walkability.AwaitsMesh(at.X, at.Z) ? null : world.Walkability.FloorNear(at.X, at.Z, at.Y, 25);
    }

    /// <summary>
    /// The bouncer's place, on the ground or on the deck.
    /// </summary>
    Vector3? Doorside(World world, BuildSite site) => place.Shape.Deck is { } deck ? Floor(world, site, place.Shape.Doorside with { Y = deck }) : Ground(world, site, place.Shape.Doorside);

    #endregion

    #region Saves

    public void Write(BinaryWriter w)
    {
        w.Write(_keeper.Number);
        w.Write(_keeper.Made);
        w.Write(_keeper.Gone);
        w.Write(_keeper.Missing);
        w.Write(_note);
        w.Write(_next);
        w.Write(_count);
        w.Write(_parties.Count);
        foreach (var party in _parties)
        {
            w.Write(party.Number);
            w.Write(party.Count);
            w.Write(party.Until);
            w.Write(party.Abed);
        }

        w.Write(_crewDue);
        w.Write(_crews);
        w.Write(_crew?.Until ?? -1);
        _dealer.Write(w);
        w.Write(_keeper.Fills);
        _wrestler.Write(w);
        WriteBouncer(w);
        WriteFavours(w);
        _lookout.Write(w);
    }

    public void Read(BinaryReader r, int format)
    {
        _keeper = new(place, format >= 2 ? r.ReadInt32() : 0) { Made = r.ReadBoolean(), Gone = r.ReadBoolean() };
        if (format >= 2) (_keeper.Missing, _note) = (r.ReadDouble(), r.ReadBoolean());
        else _note = _keeper.Gone;
        (_next, _count) = (r.ReadDouble(), r.ReadInt32());
        _parties.Clear();
        _drinks.Clear();
        for (int n = r.ReadInt32(); n > 0; n--) _parties.Add(new(r.ReadInt32(), r.ReadInt32(), r.ReadDouble(), format >= 13 ? r.ReadDouble() : -1));
        _up = double.MinValue;
        (_crewDue, _crews, _crew) = (-1, 0, null);
        _dealer.Set(0, false, 0, -1);
        _wrestler.Set(0, false, 0, -1);
        ReadBouncer(null);
        ReadFavours(null);
        ForgetLookout();
        if (format < 3) return;

        (_crewDue, _crews) = (r.ReadDouble(), r.ReadInt32());
        if (r.ReadDouble() is >= 0 and var until) _crew = new(_crews - 1, 0, until);
        _dealer.Read(r);
        if (format >= 4) _keeper.Fills = r.ReadInt32();
        if (format >= 5) _wrestler.Read(r);
        if (format >= 6) ReadBouncer(r);
        if (format >= 10) ReadFavours(r, format >= 11);
        if (format >= 12) _lookout.Read(r);
    }

    #endregion
}
