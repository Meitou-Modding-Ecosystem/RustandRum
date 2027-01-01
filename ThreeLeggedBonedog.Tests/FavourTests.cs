using ThreeLeggedBonedog.Bar;
using ThreeLeggedBonedog.Ledger;

namespace ThreeLeggedBonedog.Tests;

/// <summary>
/// The favours the swamp's gangs ask: what each answer does, what a day of free drinks costs, and that saves keep it.
/// </summary>
public sealed class FavourTests
{
    static FavourBook Asked(Errand errand, double now = 100)
    {
        var book = new FavourBook();
        Assert.Null(book.Due(now - 6));
        if (errand == Errand.Table)
        {
            Assert.Equal(Errand.Parcel, book.Due(now));
            book.Begin(Errand.Parcel, now);
            book.Over(now);
            now += FavourBook.Between;
        }

        Assert.Equal(errand, book.Due(now));
        book.Begin(errand, now);
        return book;
    }

    static (int Hounds, int Grayflayers) Standing(FavourBook book) => (book.Standing(Gang.Hounds), book.Standing(Gang.Grayflayers));

    [Fact]
    public void A_parcel_kept_pleases_the_Grayflayers_and_pays()
    {
        var book = Asked(Errand.Parcel);
        Assert.Equal(0, book.Answer(Reply.Second, 100));
        Assert.Equal((Errand.Held, 1), (book.Now, book.Spot));
        Assert.Null(book.Due(119));
        // However late the player comes home, the Hound is first.
        Assert.Equal(Errand.Seek, book.Due(200));
        book.Begin(Errand.Seek, 200);
        Assert.False(book.Searched(0));
        Assert.Null(book.Due(211));
        Assert.Equal(Errand.Collect, book.Due(212));
        book.Begin(Errand.Collect, 212);
        Assert.Equal(FavourBook.ParcelPay, book.Answer(Reply.Take, 212));
        Assert.Equal((0, 2), Standing(book));
        Assert.Equal((Errand.None, -1), (book.Now, book.Spot));
        Assert.Null(book.Due(212 + FavourBook.Between - 1));
        Assert.Equal(Errand.Table, book.Due(212 + FavourBook.Between));
    }

    [Theory]
    [InlineData(true, 2, -2)]
    [InlineData(false, -2, -1)]
    public void A_parcel_given_back_or_found_is_gone_when_the_Grayflayer_comes(bool given, int hounds, int grayflayers)
    {
        var book = Asked(Errand.Parcel);
        book.Answer(Reply.Third, 100);
        book.Begin(Errand.Seek, 120);
        if (given) Assert.Equal(0, book.Answer(Reply.HandOver, 120));
        else Assert.True(book.Searched(2));
        Assert.Equal((hounds, grayflayers), Standing(book));
        Assert.Equal(Errand.Empty, book.Due(148));
        book.Begin(Errand.Empty, 148);
        Assert.Null(book.Answer(Reply.Take, 148));
        book.Over(148);
        Assert.Equal(Errand.None, book.Now);
    }

    [Fact]
    public void The_Hounds_drink_for_nothing_or_are_told_to_pay()
    {
        var book = Asked(Errand.Table);
        Assert.Null(book.Answer(Reply.HandOver, 140));
        book.Answer(Reply.Yes, 140);
        Assert.Equal((Errand.Feast, 140 + FavourBook.Free), (book.Now, book.DryUntil));
        book.Drunk(148);
        Assert.Equal((2, 0), Standing(book));

        book = Asked(Errand.Table);
        book.Answer(Reply.No, 140);
        Assert.Equal((-1, 0), Standing(book));
        Assert.Equal(double.MinValue, book.DryUntil);
    }

    static FavourBook AtCards()
    {
        var book = new FavourBook();
        double now = 100;
        book.Due(now - 6);
        foreach (var errand in (Errand[])[Errand.Parcel, Errand.Table, Errand.Cards])
        {
            Assert.Equal(errand, book.Due(now, cards: true));
            book.Begin(errand, now);
            if (errand != Errand.Cards) book.Over(now);
            now += FavourBook.Between;
        }

        return book;
    }

    [Theory]
    [InlineData(Reply.Refund, -FavourBook.Loss, 1, 0)]
    [InlineData(Reply.Shrug, 0, 2, -1)]
    [InlineData(Reply.Expel, 0, -2, 1)]
    public void A_crooked_game_leaves_somebody_cross(object reply, int cats, int blackshifters, int grayflayers)
    {
        var book = AtCards();
        Assert.Equal(0, book.Answer(Reply.Yes, 180));
        Assert.Null(book.Answer((Reply)reply, 180));
        book.Fleeced(184);
        Assert.Equal(cats, book.Answer((Reply)reply, 184));
        Assert.Equal((blackshifters, grayflayers), (book.Standing(Gang.Blackshifters), book.Standing(Gang.Grayflayers)));
        Assert.Equal((Errand.None, 184 + FavourBook.Between), (book.Now, book.Next));
        // Without a dealer at a card table they don't come.
        Assert.Equal([Errand.Parcel, Errand.Table, Errand.Hide, Errand.Dues, Errand.Parcel], Asked());
    }

    static List<Errand> Asked()
    {
        var book = new FavourBook();
        book.Due(94);
        List<Errand> asked = [];
        for (double now = 100; now < 600; now += 100) { asked.Add(book.Due(now)!.Value); book.Begin(asked[^1], now); book.Over(now); }
        return asked;
    }

    static FavourBook At(Errand wanted, double now)
    {
        var book = new FavourBook();
        book.Due(now - 1000);
        for (int i = 0; i < 5; i++)
        {
            double then = now - 900 + i * 100;
            var errand = book.Due(then)!.Value;
            if (errand == wanted) { book.Begin(errand, now); return book; }
            book.Begin(errand, then);
            book.Over(then);
        }

        throw new InvalidOperationException($"{wanted} never comes round");
    }

    [Theory]
    [InlineData(14, 23)] // Asked in the afternoon: they come at eleven.
    [InlineData(21, 23)]
    [InlineData(1, 3)] // At night already: two hours on.
    [InlineData(5, 23)]
    public void The_Twinblades_come_by_night(double asked, double come)
    {
        double now = 2400 + asked;
        var book = At(Errand.Hide, now);
        Assert.Equal(0, book.Answer(Reply.Yes, now));
        double at = come > asked ? 2400 + come : 2424 + come;
        Assert.Null(book.Due(at - 0.1));
        Assert.Equal(Errand.Hunt, book.Due(at));
        // Away that night, the player finds them come the next, and not at noon.
        Assert.Null(book.Due(2424 + 12));
        Assert.Equal(Errand.Hunt, book.Due(2424 + 23));
        Assert.False(book.Rises(2424 + 12));

        book.Begin(Errand.Hunt, at);
        Assert.Null(book.Answer(Reply.Take, at));
        book.Counted();
        Assert.Null(book.Due(at + 1));
        Assert.False(book.Rises(at + 1));
        double dawn = Math.Ceiling((at + 2 - 6) / 24) * 24 + 6;
        Assert.False(book.Rises(dawn - 0.1));
        Assert.True(book.Rises(dawn));
        Assert.Equal(FavourBook.Thanks, book.Answer(Reply.Take, dawn));
        Assert.Equal(Errand.None, book.Now);
    }

    [Fact]
    public void The_drifter_is_sold_or_stood_up_for()
    {
        double now = 2414;
        var sold = At(Errand.Hide, now);
        sold.Answer(Reply.Yes, now);
        sold.Begin(Errand.Hunt, now + 9);
        Assert.Equal(FavourBook.Bounty, sold.Answer(Reply.Give, now + 9));
        Assert.Equal((2, Errand.None), (sold.Standing(Gang.Twinblades), sold.Now));

        var kept = At(Errand.Hide, now);
        kept.Answer(Reply.Yes, now);
        kept.Begin(Errand.Hunt, now + 9);
        kept.Lost(now + 9);
        Assert.Equal(Errand.Hunt, kept.Due(now + 33));
        kept.Begin(Errand.Hunt, now + 33);
        kept.Answer(Reply.Defy, now + 33);
        Assert.Equal((-2, Errand.Hidden), (kept.Standing(Gang.Twinblades), kept.Now));
        Assert.Equal(0, kept.Answer(Reply.No, now) ?? 0);
    }

    [Theory]
    [InlineData(Reply.Pay, -FavourBook.Dues, 2)]
    [InlineData(Reply.Grim, 0, 0)]
    [InlineData(Reply.Him, 0, -1)]
    public void The_Stone_Rats_are_paid_or_sent_off(object reply, int cats, int standing)
    {
        foreach (bool after in (bool[])[false, true])
        {
            var book = At(Errand.Dues, 2400);
            if (after)
            {
                Assert.Equal(0, book.Answer(Reply.Refuse, 2400));
                Assert.Equal((Errand.Lean, 2400 + FavourBook.Leans), (book.Now, book.DryUntil));
            }

            Assert.Equal(cats, book.Answer((Reply)reply, 2401));
            Assert.Equal((standing - (after ? 1 : 0), Errand.None), (book.Standing(Gang.StoneRats), book.Now));
            // Once they are gone people pay again.
            Assert.True(book.DryUntil <= 2401);
        }

        var bored = At(Errand.Dues, 2400);
        bored.Answer(Reply.Bluff, 2400);
        bored.Bored(2406);
        Assert.Equal((-2, Errand.None), (bored.Standing(Gang.StoneRats), bored.Now));
    }

    [Fact]
    public void The_bar_in_the_swamp_needs_favours_as_well_as_renown()
    {
        long cats = 1_000_000;
        var hub = BarStateTests.Dive();
        hub.Give(BarState.HouseRenown);
        Assert.Equal((BarAnswer.Done, BarAnswer.Done), (hub.CanStart(Upgrades.LampPosts, cats), hub.CanStartHouse(cats)));

        var bar = BarStateTests.Dive();
        bar.Favours = 0;
        Assert.Equal("5 more renown and one favour for the gangs open the next four pages.", View().Ahead);
        bar.Give(BarState.PagesRenown);
        Assert.Equal(BarAnswer.NeedsFavours, bar.CanStart(Upgrades.LampPosts, cats));
        // What is on the first page is for renown and cats alone.
        Assert.Equal(BarAnswer.Done, bar.CanStart(Upgrades.Junk, cats));
        Assert.Equal((false, "One favour for the gangs opens the next four pages.", "Needs 5 renown and one favour for the gangs"), (View().PagesOpen, View().Ahead, View().Takes(false)));
        bar.Favours = 1;
        Assert.Equal((true, BarAnswer.Done), (View().PagesOpen, bar.CanStart(Upgrades.LampPosts, cats)));
        bar.Give(BarState.HouseRenown - BarState.PagesRenown);
        Assert.Equal(BarAnswer.NeedsFavours, bar.CanStartHouse(cats));
        Assert.Equal("Two favours for the gangs open the House.", (View() with { Tidy = true }).Ahead);
        Assert.False(View().CanTurnTo(Upgrades.HousePage));
        bar.Favours = 3;
        Assert.Equal((BarAnswer.Done, "The House is yours to build."), (bar.CanStartHouse(cats), View().Ahead));

        Ledger.LedgerView View() => Ledger.LedgerView.Of(bar, cats, 24);
    }

    [Fact]
    public void Turning_everybody_down_never_ends_the_favours()
    {
        var book = new FavourBook();
        double now = 100;
        var asked = new List<Errand>();
        for (int i = 0; i < 20; i++)
        {
            double from = now;
            Errand? due;
            while ((due = book.Due(now, cards: true)) is null) Assert.True(++now - from < 48, "nobody comes any more");
            asked.Add(due.Value);
            book.Begin(due.Value, now);
            // Turned down, not spoken to, or gone for: another comes all the same.
            if (i < 5) book.Answer(due == Errand.Dues ? Reply.Refuse : Reply.No, now);
            else if (i < 10) book.Over(now += 8);
            else book.Attacked(now);
            if (book.Now == Errand.Lean) book.Attacked(now);
        }

        Assert.Equal(0, book.Done);
        Assert.Equal(asked.Take(5), asked.Skip(5).Take(5));
        Assert.Equal(asked.Take(5), asked.Skip(15));
        Assert.Equal(5, asked.Distinct().Count());
        // And one at last seen through still counts.
        while (book.Due(now, cards: true) is null) now++;
        book.Begin(Errand.Dues, now);
        book.Answer(Reply.Pay, now);
        Assert.Equal(1, book.Done);
    }

    [Fact]
    public void A_favour_seen_through_never_comes_back_and_one_turned_down_does()
    {
        var book = new FavourBook();
        double now = 100;
        Errand? Next()
        {
            for (int i = 0; i < 200; i++, now++) if (book.Due(now, cards: true) is { } due) return due;
            return null;
        }

        // The Hounds get it back, and the Grayflayer still comes to find nothing.
        Assert.Equal(Errand.Parcel, Next());
        book.Begin(Errand.Parcel, now);
        book.Answer(Reply.First, now);
        Assert.Equal(Errand.Seek, Next());
        book.Begin(Errand.Seek, now);
        book.Answer(Reply.HandOver, now);
        Assert.True(book.Finished(Errand.Parcel));
        Assert.Equal(Errand.Empty, Next());
        book.Begin(Errand.Empty, now);
        book.Over(now);

        Assert.Equal(Errand.Table, Next());
        book.Begin(Errand.Table, now);
        book.Answer(Reply.No, now);
        Assert.False(book.Finished(Errand.Table));
        Assert.Equal(Errand.Cards, Next());
        book.Begin(Errand.Cards, now);
        book.Answer(Reply.Yes, now);
        book.Fleeced(now);
        book.Answer(Reply.Shrug, now);
        Assert.Equal(Errand.Hide, Next());
        book.Begin(Errand.Hide, now);
        book.Answer(Reply.Yes, now);
        Assert.Equal(Errand.Hunt, Next());
        book.Begin(Errand.Hunt, now);
        book.Answer(Reply.Give, now);
        Assert.Equal(Errand.Dues, Next());
        book.Begin(Errand.Dues, now);
        book.Answer(Reply.Pay, now);

        // Only the Hounds were turned down, and a save knows it.
        using var stream = new MemoryStream();
        book.Write(new BinaryWriter(stream));
        stream.Position = 0;
        book = FavourBook.Read(new BinaryReader(stream));
        Assert.Equal(Errand.Table, Next());
        book.Begin(Errand.Table, now);
        book.Answer(Reply.Yes, now);
        book.Drunk(now + 8);
        Assert.Equal(5, book.Done);
        now += 8;
        Assert.Null(Next());
        book.Hurry(now);
        Assert.Null(book.Due(now, cards: true));
    }

    [Fact]
    public void A_favour_counts_once_it_is_seen_through()
    {
        var no = At(Errand.Hide, 2400);
        no.Answer(Reply.No, 2400);
        Assert.Equal(0, no.Done);

        // The parcel counts once, whoever gets it.
        var kept = new FavourBook();
        kept.Begin(Errand.Parcel, 100);
        kept.Answer(Reply.First, 100);
        Assert.Equal(0, kept.Done);
        kept.Begin(Errand.Seek, 130);
        kept.Answer(Reply.HandOver, 130);
        kept.Begin(Errand.Empty, 160);
        kept.Over(160);
        Assert.Equal(1, kept.Done);

        var feast = At(Errand.Table, 2400);
        feast.Answer(Reply.Yes, 2400);
        feast.Drunk(2408);
        var cards = AtCards();
        cards.Answer(Reply.Yes, 180);
        cards.Fleeced(184);
        cards.Answer(Reply.Expel, 184);
        var rats = At(Errand.Dues, 2400);
        rats.Answer(Reply.Refuse, 2400);
        Assert.Equal(0, rats.Done);
        rats.Bored(2406);
        Assert.Equal((1, 1, 1), (feast.Done, cards.Done, rats.Done));

        using var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true)) rats.Write(w);
        stream.Position = 0;
        Assert.Equal(1, FavourBook.Read(new BinaryReader(stream)).Done);
    }

    [Fact]
    public void Renown_falls_but_not_below_what_was_needed()
    {
        var bar = BarStateTests.Dive();
        bar.Give(3);
        bar.Lose(2);
        Assert.Equal(1, bar.Renown);
        bar.Lose(2);
        Assert.Equal(0, bar.Renown);
        bar.Give(BarState.PagesRenown);
        long cats = 100_000;
        Assert.Equal(BarAnswer.Done, bar.Start(Upgrades.LampPosts, ref cats, 24));
        bar.Lose(2);
        Assert.Equal(BarState.PagesRenown, bar.Renown);

        Assert.Equal(150, bar.Skim(150));
        Assert.Equal(0, bar.Today);
        while (bar.Skim(150) > 0) { }
        Assert.Equal(bar.Takings * BarState.TillDays, bar.Till);
    }

    [Fact]
    public void A_visitor_who_is_lost_leaves_nothing_stuck()
    {
        foreach (var errand in (Errand[])[Errand.Parcel, Errand.Table])
        {
            var book = Asked(errand);
            book.Attacked(140);
            Assert.Equal(Errand.None, book.Now);
            Assert.NotNull(book.Due(140 + FavourBook.Between));
        }

        // One the swamp got is followed by another for the same thing.
        foreach (var errand in (Errand[])[Errand.Parcel, Errand.Table])
        {
            var book = Asked(errand);
            book.Lost(140);
            Assert.Null(book.Due(145));
            Assert.Equal(errand, book.Due(146));
        }

        var sought = Asked(Errand.Parcel);
        sought.Answer(Reply.First, 100);
        sought.Begin(Errand.Seek, 120);
        sought.Lost(121);
        Assert.Equal(Errand.Seek, sought.Due(127));

        var held = Asked(Errand.Parcel);
        held.Answer(Reply.First, 100);
        held.Begin(Errand.Seek, 120);
        held.Over(121);
        held.Begin(Errand.Collect, 148);
        held.Over(149);
        Assert.Equal((Errand.Held, 0), (held.Now, held.Spot));
        Assert.Equal(Errand.Collect, held.Due(161));
    }

    [Theory]
    [InlineData(48, 100, 100)]
    [InlineData(54, 125, 100)]
    [InlineData(60, 150, 100)]
    public void A_day_of_free_drinks_costs_a_days_takings(double begins, int firstDay, int all)
    {
        // Opened at 24 for 100 a day: without the Hounds there would be 300 by the hour 96.
        var bar = BarStateTests.Dive();
        bar.Advance(48);
        (bar.DryFrom, bar.DryUntil) = (begins, begins + FavourBook.Free);
        bar.Advance(72);
        Assert.Equal(firstDay, bar.Till);
        bar.Advance(96);
        Assert.Equal(300 - all, bar.Till);
    }

    /// <summary>
    /// The Stone Rats lean for six hours at most, and cost that much of the day, however late in it they came.
    /// </summary>
    [Theory]
    [InlineData(48, 54, 175)]
    [InlineData(66, 72, 175)]
    [InlineData(66, 69, 188)]
    public void Leaning_costs_the_hours_they_lean(double from, double until, int till)
    {
        var bar = BarStateTests.Dive();
        bar.Advance(48);
        (bar.DryFrom, bar.DryUntil) = (from, until);
        bar.Advance(72);
        Assert.InRange(bar.Till, till - 1, till);
    }

    [Fact]
    public void Saves_keep_it()
    {
        var book = Asked(Errand.Table);
        book.Answer(Reply.Yes, 140);
        var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true)) book.Write(w);
        stream.Position = 0;
        var read = FavourBook.Read(new BinaryReader(stream));
        Assert.Equal(stream.Length, stream.Position);
        Assert.Equal((book.Now, book.Visitor, book.Asked, book.Until, book.Next, book.DryUntil, book.Spot), (read.Now, read.Visitor, read.Asked, read.Until, read.Next, read.DryUntil, read.Spot));
        Assert.Equal(GangPages.Of(book), GangPages.Of(read));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_parcel_and_the_visitor_have_room(bool second)
    {
        var shape = BarPlace.Rot.Shape;
        var hides = shape.Hides(second);
        Assert.Equal((FavourBook.Places, FavourBook.Places), (hides.Count, GangPages.Places.Length));
        Assert.Empty(BarPlace.Hub.Shape.Hides(second));
        Assert.True(BarPlace.Rot.Has(BarPlace.Rot.FavourTag + 3));
        Assert.True(BarPlace.Rot.FavourTag.Length >= 8);
        string[][] all = [[.. Upgrades.Listed.Concat(Upgrades.Choices).Select(u => u.Id)], [.. Upgrades.Listed.Concat(Upgrades.Choices).Where(u => u.Id != Upgrades.Benches).Select(u => u.Id)], []];
        foreach (string[] done in all)
            foreach (var piece in shape.Of(second, done.ToHashSet()).Where(p => p is { Floor: 0, On: Rests.Floor, Lift: 0 } && p.Record != BarRecords.Rug))
            {
                foreach (var (x, z, _) in hides)
                    Assert.True(MathF.Abs(piece.X - x) >= 5 || MathF.Abs(piece.Z - z) >= 5, $"the parcel at {x}, {z} is in {piece.Key}");
                if (piece.Key is not ("card-table" or BarLayout.DealerSeat) && shape.Of(second, done.ToHashSet()).FirstOrDefault(p => p.Key == "card-table") is { } cards)
                    foreach (var (x, z) in ((float, float)[])[(cards.X, cards.Z - 13), (cards.X + 14, cards.Z - 7)])
                        Assert.True(MathF.Abs(piece.X - x) >= 7 || MathF.Abs(piece.Z - z) >= 7, $"at the card table somebody stands in {piece.Key}");
                foreach (var stand in shape.Crowd(second).Append(shape.Visitor(second)))
                    Assert.True(MathF.Abs(piece.X - stand.X) >= 7 || MathF.Abs(piece.Z - stand.Z) >= 7, $"somebody stands at {stand} in {piece.Key}");
            }
    }
}
