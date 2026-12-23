using RustAndRum.Bar;

namespace RustAndRum.Tests;

/// <summary>
/// The bar's books: prices, building work, days of business and saves.
/// </summary>
public sealed class BarStateTests
{
    /// <summary>
    /// A Dive open since game hour 24.
    /// </summary>
    static BarState Dive()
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
    public void An_upgrade_is_paid_once_takes_half_a_day_and_adds_renown()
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
        Assert.All(Upgrades.First, u => Assert.InRange(u.Price, 500, 1_500));
        Assert.Equal(Upgrades.First.Count, Upgrades.First.Select(u => u.Id).Distinct().Count());
        Assert.All(Upgrades.First.Where(u => u.After.Length > 0), u => Assert.NotNull(Upgrades.Find(u.After)));
    }
}
