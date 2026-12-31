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
        Assert.Equal(Errand.Table, AskedThrice().Due(1000));
    }

    static FavourBook AskedThrice()
    {
        var book = new FavourBook();
        foreach (double now in (double[])[100, 200, 300]) { book.Due(now - 6); book.Begin(book.Due(now + 6)!.Value, now + 6); book.Over(now + 6); }
        return book;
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
        bar.DryUntil = begins + FavourBook.Free;
        bar.Advance(72);
        Assert.Equal(firstDay, bar.Till);
        bar.Advance(96);
        Assert.Equal(300 - all, bar.Till);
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
