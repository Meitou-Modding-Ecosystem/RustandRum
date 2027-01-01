using ThreeLeggedBonedog.Bar;
using ThreeLeggedBonedog.Ledger;

namespace ThreeLeggedBonedog.Tests;

/// <summary>
/// The two favours with the bunkhouse in them: a crate somebody sleeps on, and somebody who leaves before paying.
/// </summary>
public sealed class BedFavourTests
{
    const double Evening = 2400 + 19;

    static FavourBook Begun(Errand errand, double now = Evening)
    {
        var book = new FavourBook();
        book.Begin(errand, now);
        return book;
    }

    static FavourBook Again(FavourBook book)
    {
        using var stream = new MemoryStream();
        book.Write(new BinaryWriter(stream));
        stream.Position = 0;
        return FavourBook.Read(new BinaryReader(stream));
    }

    [Fact]
    public void They_are_asked_only_with_beds_and_credit_only_in_the_evening()
    {
        var book = new FavourBook();
        book.Due(0);
        book.Begin(Errand.Dues, 100);
        book.Answer(Reply.Pay, 100);
        double noon = 2400 + 12;
        Assert.Equal(Errand.Parcel, book.Due(noon, cards: true));
        Assert.Equal(Errand.Mattress, book.Due(noon, cards: true, beds: true));
        book.Begin(Errand.Mattress, noon);
        book.Answer(Reply.No, noon);
        Assert.Equal(-1, book.Standing(Gang.Grayflayers));
        Assert.Equal(Errand.Bale, book.Due(noon + 24, beds: true));
        Assert.Equal(Errand.Credit, book.Due(noon + 24 + 7, beds: true));
    }

    [Theory]
    [InlineData(20, 0)]
    [InlineData(21, -FavourBook.Breakfast)]
    public void The_crate_is_slept_on_and_fetched(int told, int costs)
    {
        var book = Begun(Errand.Mattress);
        Assert.Equal(0, book.Answer(Reply.Yes, Evening));
        Assert.True(book.Crate && book.Sleeps);
        Assert.Equal(2400 + 21, book.SeekAt);
        Assert.True(book.KeepsBed(2400 + 19));
        var early = Begun(Errand.Mattress, 2402);
        early.Answer(Reply.Yes, 2402);
        Assert.False(early.KeepsBed(2403));   // others still lie in it
        Assert.False(book.Wakes(Evening + 40));   // nobody has slept on it yet
        book.TurnsIn(2400 + 22);
        book = Again(book);
        Assert.False(book.Wakes(2400 + 29));
        Assert.True(book.Wakes(2400 + 30));
        Assert.Equal(Errand.Found, book.Now);
        Assert.Equal(costs, book.Answer((Reply)told, 2430));
        Assert.True(book.Crate && !book.Sleeps);
        Assert.False(book.Wakes(2500));
        Assert.Null(book.Due(2435, beds: true));
        book = Again(book);
        Assert.Equal(Errand.Fetch, book.Due(2436, beds: true));
        book.Begin(Errand.Fetch, 2436);
        Assert.Equal(FavourBook.CratePay, book.Answer(Reply.Take, 2436));
        Assert.Equal((Errand.None, 2, 1, false), (book.Now, book.Standing(Gang.Grayflayers), book.Done, book.Crate));
        Assert.True(book.Finished(Errand.Mattress));
    }

    [Fact]
    public void A_crate_given_away_is_no_favour()
    {
        var book = Begun(Errand.Mattress);
        book.Answer(Reply.Yes, Evening);
        book.TurnsIn(Evening + 3);
        book.Wakes(2430);
        Assert.Equal(0, book.Answer(Reply.Perk, 2430));
        Assert.Equal((Errand.None, -2, 0, false), (book.Now, book.Standing(Gang.Grayflayers), book.Done, book.Finished(Errand.Mattress)));
    }

    [Fact]
    public void Whoever_was_to_sleep_on_it_is_replaced()
    {
        var book = Begun(Errand.Mattress);
        book.Answer(Reply.Yes, Evening);
        book.TurnsIn(2422);
        book.Missing(2425, false);
        Assert.Equal((Errand.Stuffed, false, 2431), (book.Now, book.Sought, book.SeekAt));
        book.TurnsIn(2431);
        book.Missing(2432, true);
        Assert.Equal(Errand.Fetch, book.Due(2438, beds: true));
        book.Begin(Errand.Fetch, 2438);
        book.Lost(2439);
        Assert.Equal(Errand.Fetch, book.Due(2445, beds: true));
        book.Begin(Errand.Fetch, 2445);
        book.Attacked(2446);
        Assert.Equal((Errand.None, -3, false), (book.Now, book.Standing(Gang.Grayflayers), book.Crate));
    }

    [Theory]
    [InlineData(25, FavourBook.Tip, 2)]
    [InlineData(26, 0, -1)]
    [InlineData(27, -FavourBook.Debt, 1)]
    public void Somebody_leaves_in_the_night_and_a_Blackshifter_asks(int told, int cats, int standing)
    {
        foreach (var said in (Reply?[])[null, Reply.Charge, Reply.LetGo])
        {
            var book = Begun(Errand.Credit);
            Assert.Equal(0, book.Answer(Reply.Yes, Evening));
            Assert.Equal((Errand.Abed, 2428), (book.Now, book.CollectAt));
            Assert.False(book.Wakes(2427));
            book = Again(book);
            Assert.True(book.Wakes(2428));
            if (said is { } word) Assert.Equal(word == Reply.Charge ? FavourBook.Boot : 0, book.Answer(word, 2428));
            else book.Slipped(2429);
            Assert.Equal(Errand.Away, book.Now);
            Assert.Null(book.Due(2432, beds: true));
            Assert.Equal(Errand.Debt, book.Due(2434, beds: true));
            book.Begin(Errand.Debt, 2434);
            book.Lost(2434);
            Assert.Equal(Errand.Debt, book.Due(2440, beds: true));
            book.Begin(Errand.Debt, 2440);
            Assert.Equal(cats, book.Answer((Reply)told, 2440));
            Assert.Equal((Errand.None, standing, 1), (book.Now, book.Standing(Gang.Blackshifters), book.Done));
        }
    }

    [Fact]
    public void The_drifter_is_nobodys()
    {
        var book = Begun(Errand.Credit);
        book.Attacked(Evening);
        Assert.Equal((Errand.None, 0), (book.Now, book.Standing(Gang.Blackshifters)));
        book = Begun(Errand.Credit);
        book.Answer(Reply.Yes, Evening);
        book.Missing(Evening + 1, true);
        Assert.Equal(Errand.Away, book.Now);
    }

    static FavourBook Asleep()
    {
        var book = Begun(Errand.Bale);
        Assert.Equal(0, book.Answer(Reply.Yes, Evening));
        Assert.True(book.Sleeps && book.KeepsBed(Evening));
        book.TurnsIn(Evening + 1);
        book.TurnsIn(Evening + 20);   // and stays there
        return Again(book);
    }

    [Theory]
    [InlineData(28, FavourBook.Pointed, 2, -2)]
    [InlineData(29, -FavourBook.Bale, 2, 0)]
    public void A_Hound_asks_on_the_second_night(int told, int cats, int hounds, int rats)
    {
        var book = Asleep();
        Assert.Equal(2448.5, book.SeekAt);   // half past twelve, a night on
        Assert.False(book.Wakes(2440));
        Assert.Null(book.Due(2448, beds: true));
        Assert.Equal(Errand.Who, book.Due(2448.5, beds: true));
        book.Begin(Errand.Who, 2448.5);
        Assert.False(book.Wakes(2460));
        Assert.Equal(Gang.Hounds, book.Theirs);
        Assert.Equal(cats, book.Answer((Reply)told, 2449));
        Assert.Equal((hounds, rats), (book.Standing(Gang.Hounds), book.Standing(Gang.StoneRats)));
        Assert.Equal(told == 28, book.Finished(Errand.Bale));
        Assert.Equal(told == 28 ? Errand.None : Errand.Dozing, book.Now);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(FavourBook.Lumps)]
    [InlineData(7)]
    public void The_Hound_can_only_tell_him_from_a_few(int others)
    {
        foreach (var said in (Reply[])[Reply.Take, Reply.Keep])
        {
            var book = Asleep();
            book.Begin(Errand.Who, 2448.5);
            bool found = book.Looked(others, 2449);
            Assert.Equal(others < FavourBook.Lumps, found);
            if (found)
            {
                Assert.Equal((Errand.None, -1, -1, 0), (book.Now, book.Standing(Gang.Hounds), book.Standing(Gang.StoneRats), book.Done));
                continue;
            }

            book = Again(book);
            Assert.Null(book.Due(2450, beds: true));
            Assert.False(book.Wakes(2454));
            Assert.True(book.Wakes(2455));
            Assert.Equal(Errand.Up, book.Now);
            Assert.Equal(said == Reply.Take ? FavourBook.LieDown : 0, book.Answer(said, 2455));
            Assert.Equal((Errand.None, said == Reply.Take ? 2 : 3, 1), (book.Now, book.Standing(Gang.StoneRats), book.Done));
        }
    }

    [Fact]
    public void Nothing_that_happens_to_the_Stone_Rat_or_the_Hound_gets_stuck()
    {
        var book = Begun(Errand.Bale);
        book.Answer(Reply.Yes, Evening);
        book.Missing(Evening + 1, false);   // lost on the road: another
        Assert.Equal((Errand.Dozing, Evening + 7), (book.Now, book.SeekAt));
        book = Asleep();
        book.Missing(2430, true);
        Assert.Equal((Errand.None, -3), (book.Now, book.Standing(Gang.StoneRats)));

        book = Asleep();
        book.Begin(Errand.Who, 2449);
        book.Lost(2449);
        // Not by day, when the beds are empty.
        Assert.Null(book.Due(2455, beds: true));
        Assert.Equal(Errand.Who, book.Due(2472.5, beds: true));
        book.Begin(Errand.Who, 2455);
        book.Attacked(2455);
        Assert.Equal((Errand.Dozing, -3), (book.Now, book.Standing(Gang.Hounds)));
        Assert.True(book.Wakes(2480));
        book = Asleep();
        book.Begin(Errand.Who, 2449);
        book.Missing(2449, false);
        Assert.Equal((Errand.None, -1), (book.Now, book.Standing(Gang.StoneRats)));
    }

    [Fact]
    public void The_ledger_has_a_line_for_every_step()
    {
        foreach (var errand in Enum.GetValues<Errand>().Where(e => e >= Errand.Mattress))
        {
            var book = Begun(errand);
            Assert.NotEqual("", GangPages.Under(book));
            Assert.Equal(errand is Errand.Mattress or Errand.Credit or Errand.Bale, GangPages.Job(book) is null);
        }
    }
}
