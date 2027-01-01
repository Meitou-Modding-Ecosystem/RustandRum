using ThreeLeggedBonedog.Bar;

namespace ThreeLeggedBonedog.Tests;

/// <summary>
/// The bar's books: prices, building work, days of business and saves.
/// </summary>
public sealed class BarStateTests
{
    /// <summary>
    /// A Dive open since game hour 24.
    /// </summary>
    internal static BarState Dive()
    {
        var bar = new BarState();
        long cats = BarState.WreckPrice + BarState.DivePrice;
        Assert.Equal(BarAnswer.Done, bar.Buy(ref cats));
        Assert.Equal(BarAnswer.Done, bar.StartDive(ref cats, 0));
        Assert.Equal(0, cats);
        Assert.Equal([BarState.RaiseDive], bar.Advance(24));
        return bar;
    }

    [Fact]
    public void A_wreck_is_bought_then_raised_and_opens()
    {
        var bar = new BarState();
        long cats = 2_499;
        Assert.Equal(BarAnswer.TooDear, bar.Buy(ref cats));
        Assert.Equal(2_499, cats);

        cats = 12_500;
        bar.Buy(ref cats);
        bar.StartDive(ref cats, 5);
        Assert.False(bar.Open);
        Assert.Equal(0.5, bar.WorkShare(17));
        Assert.Empty(bar.Advance(28.9));
        bar.Advance(29);
        Assert.True(bar.Open);
        Assert.Equal((0, 1, 2), (bar.Day(29) - 1, bar.Day(52.9), bar.Day(53)));
    }

    [Fact]
    public void Without_a_barkeep_the_till_takes_half_until_one_is_hired()
    {
        var bar = Dive();
        long cats = 1_499;
        Assert.Equal(BarAnswer.NotNow, bar.Hire(ref cats, 24));
        bar.LoseKeeper();
        bar.Advance(48);
        Assert.Equal(50, bar.Till);
        Assert.Equal(BarAnswer.TooDear, bar.Hire(ref cats, 48));
        cats = 3_000;
        Assert.Equal(BarAnswer.Done, bar.Hire(ref cats, 50));
        Assert.Equal(BarAnswer.Busy, bar.Hire(ref cats, 50));
        Assert.Equal(1_500, cats);

        // Saved on the way, and come while nobody looked: the day at 72 is a half one, the one at 96 is whole.
        using var saved = new MemoryStream();
        bar.Write(saved);
        saved.Position = 0;
        bar = BarState.Read(saved);
        Assert.Equal([BarState.NewKeeper], bar.Advance(96));
        Assert.Equal((200, 1, true), (bar.Till, bar.Keepers, bar.Pouring));
        bar.LoseKeeper();
        Assert.Equal(BarAnswer.Done, bar.Hire(ref cats, 97));
        bar.Advance(121);
        Assert.Equal(2, bar.Keepers);
    }

    /// <summary>
    /// The first version's books had no barkeep in them: Halen is there.
    /// </summary>
    [Fact]
    public void Books_saved_before_there_were_barkeeps_still_open()
    {
        using var saved = new MemoryStream();
        Dive().Write(saved);
        byte[] old = saved.ToArray()[..^13];
        old[0] = 1;
        var bar = BarState.Read(new MemoryStream(old));
        Assert.Equal((BarStage.Dive, true, 0, -1.0), (bar.Stage, bar.Pouring, bar.Keepers, bar.KeeperAt));
    }

    [Fact]
    public void A_bouncer_is_hired_comes_in_a_day_and_can_be_replaced()
    {
        long cats = 2_999;
        Assert.Equal(BarAnswer.NotNow, new BarState().HireBouncer(ref cats, 0));
        var bar = Dive();
        Assert.Equal(BarAnswer.TooDear, bar.HireBouncer(ref cats, 24));
        cats = 7_000;
        Assert.Equal(BarAnswer.Done, bar.HireBouncer(ref cats, 25));
        Assert.Equal(BarAnswer.Busy, bar.HireBouncer(ref cats, 26));
        Assert.Equal(4_000, cats);

        // Saved on the way.
        using var saved = new MemoryStream();
        bar.Write(saved);
        saved.Position = 0;
        bar = BarState.Read(saved);
        Assert.Empty(bar.Advance(47));
        Assert.False(bar.Guarded);
        Assert.Contains(BarState.NewBouncer, bar.Advance(49));
        Assert.Equal((true, 1), (bar.Guarded, bar.Bouncers));
        Assert.Equal(BarAnswer.AlreadyDone, bar.HireBouncer(ref cats, 50));

        bar.LoseBouncer();
        Assert.Equal(BarAnswer.Done, bar.HireBouncer(ref cats, 51));
        bar.Advance(75);
        Assert.Equal((true, 2, 1_000), (bar.Guarded, bar.Bouncers, cats));
    }

    /// <summary>
    /// 0.3.0's books had no bouncer in them.
    /// </summary>
    [Fact]
    public void Books_saved_before_there_were_bouncers_still_open()
    {
        using var saved = new MemoryStream();
        Dive().Write(saved);
        byte[] old = saved.ToArray()[..^13];
        old[0] = 3;
        var bar = BarState.Read(new MemoryStream(old));
        Assert.Equal((BarStage.Dive, true, false, 0, -1.0), (bar.Stage, bar.Pouring, bar.Guarded, bar.Bouncers, bar.BouncerAt));
    }

    [Fact]
    public void An_upgrade_is_paid_once_takes_its_hours_and_adds_renown()
    {
        var bar = Dive();
        long cats = 5_000;
        Assert.Equal(BarAnswer.Done, bar.Start(Upgrades.Lamps, ref cats, 24));
        Assert.Equal(4_000, cats);
        Assert.Equal(BarAnswer.Busy, bar.Start(Upgrades.Sign, ref cats, 25));
        Assert.Empty(bar.Done);
        Assert.Equal([Upgrades.Lamps], bar.Advance(36));
        Assert.Equal(1, bar.Renown);
        Assert.Equal(BarAnswer.AlreadyDone, bar.Start(Upgrades.Lamps, ref cats, 36));
        Assert.Equal(4_000, cats);
    }

    [Fact]
    public void Refusals_cost_nothing()
    {
        var bar = Dive();
        long cats = 799;
        Assert.Equal(BarAnswer.NeedsAnother, bar.Start(Upgrades.Table, ref cats, 24));
        Assert.Equal(BarAnswer.TooDear, bar.Start(Upgrades.Lamps, ref cats, 24));
        Assert.Equal(BarAnswer.NotNow, bar.Start("no such thing", ref cats, 24));
        Assert.Equal(BarAnswer.NotNow, bar.Rush(ref cats, 24));
        Assert.Equal(BarAnswer.NeedsRenown, bar.StartHouse(ref cats, 24));
        Assert.Equal(799, cats);
        Assert.Equal(BarAnswer.NotNow, new BarState().Start(Upgrades.Lamps, ref cats, 0));
    }

    [Fact]
    public void Rushing_costs_the_price_again_and_finishes_now()
    {
        var bar = Dive();
        long cats = 2_000;
        bar.Start(Upgrades.Lamps, ref cats, 24);
        Assert.Equal(BarAnswer.Done, bar.Rush(ref cats, 25));
        Assert.Equal(0, cats);
        Assert.Contains(Upgrades.Lamps, bar.Done);
        Assert.False(bar.Working);
    }

    [Fact]
    public void The_till_fills_for_a_week_and_is_emptied_by_hand()
    {
        var bar = Dive();
        bar.Advance(24 + 24 * 3);
        Assert.Equal((300, 3), (bar.Till, bar.Renown));
        bar.Advance(24 + 24 * 30);
        Assert.Equal((700, 30), (bar.Till, bar.Renown));
        Assert.Equal(700, bar.EmptyTill());
        Assert.Equal(0, bar.Till);
    }

    [Fact]
    public void Drinks_are_part_of_the_days_takings_and_never_on_top()
    {
        var bar = Dive();
        bar.Advance(30);
        Assert.Equal((8, 8), (bar.Drink(8), bar.Till));
        Assert.Equal(8, bar.EmptyTill());

        // Half the day on, saved and loaded.
        using var saved = new MemoryStream();
        bar.Write(saved);
        saved.Position = 0;
        bar = BarState.Read(saved);
        bar.Advance(48);
        Assert.Equal((92, 0), (bar.Till, bar.Today));

        // A thirsty day stops at its takings, and the next begins anew.
        for (int i = 0; i < 30; i++) bar.Drink(8);
        Assert.Equal((192, 0), (bar.Till, bar.Drink(8)));
        bar.Advance(72);
        Assert.Equal((192, 8), (bar.Till, bar.Drink(8)));
    }

    [Fact]
    public void Nobody_pays_into_a_full_till_or_a_shut_bar()
    {
        var bar = new BarState();
        Assert.Equal(0, bar.Drink(8));
        bar = Dive();
        bar.Advance(24 + 24 * 30);
        Assert.Equal((0, 700), (bar.Drink(8), bar.Till));

        bar.EmptyTill();
        bar.Drink(8);
        long cats = BarState.HousePrice;
        double now = 24 + 24 * 30 + 1;
        bar.StartHouse(ref cats, now);
        Assert.Equal(0, bar.Drink(8));
        // The day before is not held against the House's first.
        bar.Advance(now + 48);
        Assert.Equal((8, 0), (bar.Till, bar.Today));
    }

    [Fact]
    public void Losing_the_barkeep_halfway_takes_nothing_back()
    {
        var bar = Dive();
        for (int i = 0; i < 10; i++) bar.Drink(8);
        bar.LoseKeeper();
        Assert.Equal(0, bar.Drink(8));
        bar.Advance(48);
        Assert.Equal(80, bar.Till);
        Assert.Equal(8, bar.Drink(8));
    }

    [Fact]
    public void A_full_bar_drinks_about_a_days_takings()
    {
        var bar = Dive();
        // Two guests, eight drinks each.
        Assert.Equal((5, 6, 8), (BarPeople.Price(bar, 0, 0), BarPeople.Price(bar, 0, 0.5), BarPeople.Price(bar, 0, 1)));
        Assert.True(BarPeople.Price(bar, 6, 0.5) < 3);
        Assert.Equal(1, BarPeople.Price(bar, 100, 0));
    }

    [Fact]
    public void The_setting_turns_the_takings_up_and_never_takes_from_the_till()
    {
        var bar = Dive();
        bar.Times = 5;
        Assert.Equal(500, bar.Takings);
        Assert.Equal(31, BarPeople.Price(bar, 0, 0.5));
        bar.Advance(24 + 24 * 30);
        Assert.Equal(3_500, bar.Till);
        bar.LoseKeeper();
        Assert.Equal(250, bar.Takings);

        bar.Times = 1;
        Assert.Equal(0, bar.Drink(8));
        bar.Advance(24 + 24 * 31);
        Assert.Equal(3_500, bar.Till);

        bar.Times = 99;
        Assert.Equal(BarState.MostTimes, bar.Times);
        bar.Times = 0;
        Assert.Equal(1, bar.Times);
    }

    [Fact]
    public void One_long_step_gives_what_many_small_ones_do()
    {
        BarState Run(double step)
        {
            var bar = Dive();
            long cats = 10_000;
            bar.Start(Upgrades.Barrels, ref cats, 30);
            for (double at = 30; at < 100; at += step) bar.Advance(at);
            bar.Advance(100);
            return bar;
        }

        BarState slow = Run(0.25), fast = Run(1000);
        Assert.Equal((slow.Till, slow.Renown, slow.NextDay), (fast.Till, fast.Renown, fast.NextDay));
        Assert.Equal(315, fast.Till);
    }

    [Fact]
    public void Nobody_drinks_while_the_house_goes_up()
    {
        var bar = Dive();
        bar.Advance(24 + 24 * 30);
        long cats = BarState.HousePrice;
        int till = bar.Till, renown = bar.Renown;
        double now = 24 + 24 * 30 + 1;
        Assert.Equal(BarAnswer.Done, bar.StartHouse(ref cats, now));
        Assert.False(bar.Open);
        bar.Advance(now + 47);
        Assert.Equal((till, renown), (bar.Till, bar.Renown));
        bar.Advance(now + 48);
        Assert.Equal((BarStage.House, true, 400), (bar.Stage, bar.Open, bar.Takings));
    }

    [Fact]
    public void A_save_keeps_everything_even_work_half_done()
    {
        var bar = Dive();
        long cats = 10_000;
        bar.Start(Upgrades.Lamps, ref cats, 24);
        bar.Advance(24 + 24 * 2);
        bar.Start(Upgrades.Sign, ref cats, 73);

        var stream = new MemoryStream();
        bar.Write(stream);
        long length = stream.Length;
        stream.Position = 0;
        var read = BarState.Read(stream);
        Assert.Equal(length, stream.Position);
        Assert.Equal((bar.Stage, bar.Work, bar.WorkFrom, bar.WorkUntil, bar.Renown, bar.Till, bar.OpenedAt, bar.NextDay),
            (read.Stage, read.Work, read.WorkFrom, read.WorkUntil, read.Renown, read.Till, read.OpenedAt, read.NextDay));
        Assert.Equal(bar.Done, read.Done);
        Assert.Equal([Upgrades.Sign], read.Advance(85));
    }

    [Fact]
    public void A_newer_save_is_refused_not_misread()
    {
        var stream = new MemoryStream(BitConverter.GetBytes(99));
        Assert.Throws<InvalidDataException>(() => BarState.Read(stream));
    }

    [Fact]
    public void Everything_sold_first_costs_what_the_design_says()
    {
        Assert.All(Upgrades.First, u => Assert.InRange(u.Price, 500, 3_000));
        Assert.Equal(Upgrades.First.Count, Upgrades.First.Select(u => u.Id).Distinct().Count());
        Assert.All(Upgrades.First.Where(u => u.After.Length > 0), u => Assert.NotNull(Upgrades.Find(u.After)));
    }

    /// <summary>
    /// A Dive with everything on the first page done and renown enough for the choices, at game hour <see cref="Known"/>.
    /// </summary>
    internal static BarState KnownDive()
    {
        var bar = Dive();
        long cats = 8_000;
        foreach (var u in ForTheHub)
        {
            Assert.Equal(BarAnswer.Done, bar.Start(u.Id, ref cats, 24));
            bar.Advance(24);
            long rush = u.Price;
            bar.Rush(ref rush, 24);
        }

        bar.Advance(Known);
        return bar;
    }

    const double Known = 24 + 24 * 5 + 1;

    /// <summary>
    /// The first page of a bar that isn't in the gangs' way.
    /// </summary>
    internal static Upgrade[] ForTheHub { get; } = [.. Upgrades.First.Where(u => new BarState().Sells(u.Id))];

    /// <summary>
    /// The House's page of the same bar.
    /// </summary>
    internal static Upgrade[] HubsHouse { get; } = [.. Upgrades.House.Where(u => new BarState().Sells(u.Id))];

    [Fact]
    public void The_better_crossbow_waits_for_the_inn_and_the_watch_post_and_outlives_the_lookout()
    {
        long cats = 1_000_000;
        Assert.False(new BarState().Sells(Upgrades.WatchCrossbow));
        var bar = KnownDive();
        bar.Favours = 99;
        Assert.Equal(BarAnswer.NotNow, bar.CanStart(Upgrades.WatchCrossbow, cats));
        double now = 24 * 40;
        bar.Advance(now);
        Assert.Equal(BarAnswer.Done, bar.StartHouse(ref cats, now));
        bar.Rush(ref cats, now);
        Assert.Equal(BarAnswer.NeedsAnother, bar.CanStart(Upgrades.WatchCrossbow, cats));
        bar.Start(Upgrades.Watch, ref cats, now);
        bar.Rush(ref cats, now);

        (long had, int renown) = (cats, bar.Renown);
        Assert.Equal((BarAnswer.TooDear, BarAnswer.Done), (bar.CanStart(Upgrades.WatchCrossbow, 7_999), bar.Start(Upgrades.WatchCrossbow, ref cats, now)));
        Assert.Equal(8_000, had - cats);
        bar.Rush(ref cats, now);
        bar.LoseLookout();
        Assert.Equal((renown, true, true), (bar.Renown, bar.Done.Contains(Upgrades.WatchCrossbow), bar.Sells(Upgrades.WatchCrossbow)));
    }

    [Fact]
    public void The_watch_post_is_for_the_swamp_and_a_lost_lookout_is_paid_for_again()
    {
        long cats = 50_000;
        Assert.Equal(0, Upgrades.Find(Upgrades.Lookout)!.Renown);
        Assert.Equal((BarAnswer.NotNow, 6), (Dive().CanStart(Upgrades.Watch, cats), ForTheHub.Length));

        var bar = Dive();
        bar.Favours = 0;
        Assert.Equal((BarAnswer.Done, BarAnswer.NotNow), (bar.CanStart(Upgrades.Watch, cats), bar.CanStart(Upgrades.Lookout, cats)));
        for (int lost = 0; lost < 2; lost++)
        {
            string id = lost == 0 ? Upgrades.Watch : Upgrades.Lookout;
            long had = cats;
            Assert.Equal(BarAnswer.Done, bar.Start(id, ref cats, 24));
            Assert.Equal(Upgrades.Find(id)!.Price, had - cats);
            bar.Advance(48);
            Assert.Equal((false, false, true), (bar.Unwatched, bar.Sells(Upgrades.Lookout), bar.Sells(Upgrades.Watch)));

            bar.LoseLookout();
            using var stream = new MemoryStream();
            bar.Write(stream);
            stream.Position = 0;
            bar = BarState.Read(stream);
            bar.Favours = 0;
            Assert.Equal((true, true, false), (bar.Unwatched, bar.Done.Contains(Upgrades.Watch), bar.Sells(Upgrades.Watch)));
        }
    }

    /// <summary>
    /// Nobody is left with nothing to buy: everything open adds enough renown for the next pages, without a day gone by.
    /// </summary>
    [Fact]
    public void Buying_everything_open_opens_what_comes_next()
    {
        int first = ForTheHub.Sum(u => u.Renown);
        Assert.InRange(first, BarState.PagesRenown, int.MaxValue);
        Assert.InRange(first + Upgrades.Slots.Sum(s => Upgrades.For(s).Min(u => u.Renown)), BarState.HouseRenown, int.MaxValue);
    }

    [Fact]
    public void Choices_wait_for_renown_and_the_seating_for_a_table()
    {
        var bar = Dive();
        long cats = 50_000;
        Assert.Equal(BarAnswer.NeedsRenown, bar.CanStart(Upgrades.Scrap, cats));
        bar.Advance(24 + 24 * 8);
        Assert.Equal(BarAnswer.Done, bar.CanStart(Upgrades.Scrap, cats));
        Assert.Equal(BarAnswer.NeedsAnother, bar.CanStart(Upgrades.Benches, cats));
        Assert.Equal(BarAnswer.Done, KnownDive().CanStart(Upgrades.Benches, cats));
    }

    [Fact]
    public void A_slot_holds_one_choice_and_a_swap_adds_no_renown()
    {
        var bar = KnownDive();
        long cats = 50_000;
        int renown = bar.Renown;
        Assert.Equal(105, bar.Takings);
        bar.Start(Upgrades.Scrap, ref cats, Known);
        bar.Rush(ref cats, Known);
        Assert.Equal((Upgrades.Scrap, renown + 2), (bar.Chosen(Upgrades.Counter), bar.Renown));

        bar.Start(Upgrades.Polished, ref cats, Known);
        Assert.Equal(Upgrades.Scrap, bar.Chosen(Upgrades.Counter));
        bar.Rush(ref cats, Known);
        Assert.Equal((Upgrades.Polished, renown + 2, 115), (bar.Chosen(Upgrades.Counter), bar.Renown, bar.Takings));
        Assert.DoesNotContain(Upgrades.Scrap, bar.Done);
        Assert.Equal(50_000 - 2 * 4_000 - 2 * 7_000, cats);
    }

    [Fact]
    public void Outside_has_room_for_both()
    {
        var bar = KnownDive();
        long cats = 50_000;
        int renown = bar.Renown;
        foreach (string id in (string[])[Upgrades.Canopy, Upgrades.LampPosts])
        {
            bar.Start(id, ref cats, Known);
            Assert.Contains(id, bar.Coming);
            Assert.All(bar.Done, d => Assert.Contains(d, bar.Coming));
            bar.Rush(ref cats, Known);
        }

        Assert.Equal(renown + 4, bar.Renown);
        Assert.Superset(new HashSet<string> { Upgrades.Canopy, Upgrades.LampPosts }, bar.Done.ToHashSet());
        Assert.All(Upgrades.For(Upgrades.Outside), u => Assert.Equal(BarAnswer.AlreadyDone, bar.CanStart(u.Id, cats)));
    }

    [Fact]
    public void The_book_is_tidy_once_every_slot_has_something()
    {
        var bar = KnownDive();
        long cats = 100_000;
        foreach (string slot in Upgrades.Slots)
        {
            Assert.False(bar.Tidy);
            bar.Start(Upgrades.For(slot).First().Id, ref cats, Known);
            bar.Rush(ref cats, Known);
        }

        Assert.True(bar.Tidy);
        Assert.All(Upgrades.Slots, slot => Assert.Equal(2, Upgrades.For(slot).Count()));
    }

    [Fact]
    public void The_houses_upgrades_wait_for_it_and_the_rooms_for_the_room()
    {
        var bar = KnownDive();
        long cats = 1_000_000;
        Assert.All(Upgrades.House.Concat(Upgrades.OwnRoom), u => Assert.Equal(BarAnswer.NotNow, bar.CanStart(u.Id, cats)));
        Assert.All(Upgrades.Roof, u => Assert.Equal(BarAnswer.NotNow, bar.CanStart(u.Id, cats)));
        double now = 24 * 40;
        bar.Advance(now);
        Assert.Equal(BarAnswer.Done, bar.CanStartHouse(cats));
        Assert.Equal(BarAnswer.TooDear, bar.CanStartHouse(74_999));
        bar.StartHouse(ref cats, now);
        Assert.Equal((BarAnswer.Busy, BarAnswer.NotNow), (bar.CanStartHouse(cats), bar.CanStart(Upgrades.Fans, cats)));
        bar.Rush(ref cats, now);
        Assert.Equal(1_000_000 - 2 * 75_000, cats);

        int renown = bar.Renown;
        Assert.All(Upgrades.OwnRoom.Skip(1), u => Assert.Equal(BarAnswer.NeedsAnother, bar.CanStart(u.Id, cats)));
        foreach (var u in Upgrades.OwnRoom.Concat(HubsHouse).Concat(Upgrades.Roof))
        {
            Assert.Equal(BarAnswer.Done, bar.Start(u.Id, ref cats, now));
            bar.Rush(ref cats, now);
        }

        // The room and the roof are nobody else's business; the first page's barrels and the top shelf fill the till.
        Assert.Equal((renown + 2 * HubsHouse.Length, 460), (bar.Renown, bar.Takings));
        Assert.All(Upgrades.House.Concat(Upgrades.OwnRoom), u => Assert.InRange(u.Price, 4_000, 15_000));
        Assert.Equal(Upgrades.Listed.Count + Upgrades.Choices.Count, Upgrades.Listed.Concat(Upgrades.Choices).Select(u => u.Id).Distinct().Count());
    }
}
