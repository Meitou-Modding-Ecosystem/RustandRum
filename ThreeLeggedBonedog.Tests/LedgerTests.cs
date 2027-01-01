using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Meitou.Data.Ui;
using Meitou.Game.Ui;
using ThreeLeggedBonedog.Bar;
using ThreeLeggedBonedog.Ledger;

namespace ThreeLeggedBonedog.Tests;

/// <summary>
/// The ledger as the game's own interface host lays it out: what it says, what its buttons ask for, and that everything stays on the page.
/// </summary>
public sealed class LedgerTests : IDisposable
{
    static readonly string Art = Path.Combine(AppContext.BaseDirectory, "items", "ledger");

    readonly UiHost _host = new();
    readonly LedgerWindow _ledger = new(Art);
    readonly IDisposable _registered;
    readonly List<(LedgerAsk Ask, string Upgrade)> _asked = [];

    public LedgerTests()
    {
        _registered = _host.Register(_ledger);
        _ledger.Ask = (ask, upgrade) => _asked.Add((ask, upgrade));
        _ledger.Open();
    }

    public void Dispose() => _registered.Dispose();

    /// <summary>
    /// The books of a Dive five days old with those upgrades done.
    /// </summary>
    static LedgerView Books(long cats, double now = 24 * 6.5, string start = "", params string[] done)
    {
        var bar = new BarState();
        long free = 1_000_000;
        bar.Buy(ref free);
        bar.StartDive(ref free, 0);
        bar.Advance(24);
        foreach (string id in done)
        {
            // The choices open a while after the first things.
            if (Upgrades.Find(id)!.Slot.Length > 0) bar.Advance(Math.Max(24, now - 1));
            Assert.Equal(BarAnswer.Done, bar.Start(id, ref free, 24));
            bar.Rush(ref free, 24);
        }

        bar.Advance(now);
        if (start.Length > 0) Assert.Equal(BarAnswer.Done, start == BarState.RaiseHouse ? bar.StartHouse(ref free, now) : bar.Start(start, ref free, now));
        return LedgerView.Of(bar, cats, now);
    }

    /// <summary>
    /// The books of a House a week old with those upgrades done, the first page's and three choices among them.
    /// </summary>
    static LedgerView HouseBooks(long cats, string start = "", params string[] done)
    {
        var bar = new BarState();
        long free = 10_000_000;
        bar.Buy(ref free);
        bar.StartDive(ref free, 0);
        double now = 24 * 40;
        bar.Advance(now);
        foreach (string id in (string[])[.. AllFirst, Upgrades.Polished, Upgrades.Booths, Upgrades.Canopy, BarState.RaiseHouse, .. done])
        {
            Assert.Equal(BarAnswer.Done, id == BarState.RaiseHouse ? bar.StartHouse(ref free, now) : bar.Start(id, ref free, now));
            bar.Rush(ref free, now);
        }

        bar.EmptyTill();
        bar.Advance(now += 24 * 5);
        if (start.Length > 0) Assert.Equal(BarAnswer.Done, bar.Start(start, ref free, now));
        return LedgerView.Of(bar, cats, now);
    }

    IReadOnlyList<UiControl> Arrange(int width = 1920, int height = 1080) =>
        _host.Arrange(UiMode.Faithful, width, height, new UiBindings(), new Dictionary<string, UiRect> { [UiSlots.Overlay] = new(0, 0, width, height) });

    void Click(string name) => Assert.True(_host.Dispatch(Assert.Single(Arrange(), c => c.Name == name)));

    [Fact]
    public void Closed_it_shows_nothing()
    {
        _ledger.View = Books(5_000);
        _ledger.Close();
        Assert.Empty(Arrange());
    }

    /// <summary>
    /// On the default layer the health panel's words and the squad's portraits draw through the open book.
    /// </summary>
    [Fact]
    public void The_book_lies_over_the_whole_hud()
    {
        _ledger.View = Books(5_000);
        Assert.All(Arrange(), c => Assert.Equal(UiOverlayLayer.Popup, UiHost.LayerOf(c)));
    }

    [Fact]
    public void The_buttons_ask_for_what_they_say()
    {
        _ledger.View = Books(5_000, done: Upgrades.Junk);
        Click("row-" + Upgrades.Sign);
        Click("button-buy-" + Upgrades.Sign);
        Click("button-till");
        Assert.Equal([(LedgerAsk.Buy, Upgrades.Sign), (LedgerAsk.EmptyTill, "")], _asked);
        Click("button-close");
        Assert.False(_ledger.IsOpen);
    }

    [Fact]
    public void What_cannot_be_paid_cannot_be_pressed()
    {
        _ledger.View = Books(499);
        Assert.False(Assert.Single(Arrange(), c => c.Name == "button-buy-" + Upgrades.Junk).Enabled);
        Assert.Equal("You are 1 cat short.", _ledger.View.Note(_ledger.View.Picked("")));

        _ledger.View = Books(100_000);
        Assert.Equal("Clear out the junk first.", _ledger.View.Note(_ledger.View.Picked(Upgrades.Table)));
        Click("row-" + Upgrades.Table);
        Assert.False(Assert.Single(Arrange(), c => c.Name == "button-buy-" + Upgrades.Table).Enabled);
    }

    [Fact]
    public void The_drawing_follows_the_books()
    {
        string[] Layers() => [.. Arrange().Select(c => c.Name).Where(n => n.StartsWith("bar-", StringComparison.Ordinal))];

        _ledger.View = Books(5_000);
        Assert.Equal(["bar-shack", "bar-keeper", "bar-junk-next", "bar-counter", "bar-portrait"], Layers());
        Click("row-" + Upgrades.Lamps);
        Assert.Equal(["bar-shack", "bar-keeper", "bar-junk", "bar-lamps-next", "bar-counter", "bar-portrait"], Layers());
        _ledger.View = Books(5_000, done: [Upgrades.Junk, Upgrades.Lamps]);
        Assert.Equal(["bar-shack", "bar-keeper", "bar-lamps", "bar-table-next", "bar-counter", "bar-portrait"], Layers());
        _ledger.View = Books(5_000, done: AllFirst);
        Assert.Equal(["bar-shack", "bar-keeper", "bar-lamps", "bar-table", "bar-sign", "bar-barrels", "bar-cards", "bar-counter", "bar-portrait"], Layers());
        Assert.DoesNotContain(Arrange(), c => c.Name.StartsWith("button-buy", StringComparison.Ordinal));
    }

    [Fact]
    public void Without_a_barkeep_it_offers_to_hire_one()
    {
        var bar = new BarState();
        long free = 1_000_000;
        bar.Buy(ref free);
        bar.StartDive(ref free, 0);
        bar.Advance(24);
        Assert.DoesNotContain(Arrange(), c => c.Name == "button-hire");
        bar.LoseKeeper();
        _ledger.View = LedgerView.Of(bar, 1_499, 30);
        Assert.False(Assert.Single(Arrange(), c => c.Name == "button-hire").Enabled);
        Assert.DoesNotContain(Arrange(), c => c.Name == "bar-keeper");
        _ledger.View = LedgerView.Of(bar, 1_500, 30);
        Click("button-hire");
        Assert.Equal([(LedgerAsk.Hire, "")], _asked);
        CheckPage(1024, 768);

        bar.Hire(ref free, 30);
        _ledger.View = LedgerView.Of(bar, 1_500, 30);
        Assert.DoesNotContain(Arrange(), c => c.Name == "button-hire");
        Assert.Contains(Arrange(), c => c.Name == "bar-keeper-next");
        CheckPage(1024, 768);
        bar.Advance(54);
        _ledger.View = LedgerView.Of(bar, 1_500, 54);
        Assert.Contains(Arrange(), c => c.Name == "bar-keeper");
    }

    [Fact]
    public void A_bouncer_is_hired_from_the_first_page_once_somebody_pours()
    {
        var bar = new BarState();
        long free = 1_000_000;
        bar.Buy(ref free);
        _ledger.View = LedgerView.Of(bar, free, 0);
        Assert.DoesNotContain(Arrange(), c => c.Name == "button-bouncer");
        bar.StartDive(ref free, 0);
        bar.Advance(24);
        _ledger.View = LedgerView.Of(bar, 2_999, 24);
        Assert.False(Assert.Single(Arrange(), c => c.Name == "button-bouncer").Enabled);
        _ledger.View = LedgerView.Of(bar, 3_000, 24);
        Click("button-bouncer");
        Assert.Equal([(LedgerAsk.HireBouncer, "")], _asked);
        CheckPage(1024, 768);

        // One hire at a time on the page.
        bar.LoseKeeper();
        _ledger.View = LedgerView.Of(bar, 9_000, 24);
        Assert.DoesNotContain(Arrange(), c => c.Name == "button-bouncer");
        bar.Hire(ref free, 24);
        bar.Advance(48);
        bar.HireBouncer(ref free, 48);
        _ledger.View = LedgerView.Of(bar, 9_000, 49);
        Assert.DoesNotContain(Arrange(), c => c.Name == "button-bouncer");
        Assert.Equal("Big Gristle is on the way", _ledger.View!.KeeperNote);
        CheckPage(1024, 768);
        bar.Advance(72);
        Assert.Equal("", LedgerView.Of(bar, 9_000, 72).KeeperNote);
    }

    [Fact]
    public void While_the_work_goes_on_it_offers_to_finish()
    {
        _ledger.View = Books(5_000, start: Upgrades.Lamps);
        Assert.Equal("The work is under way. 9 hours to go.", _ledger.View.Note(null));
        Click("button-rush");
        Assert.Equal([(LedgerAsk.Rush, "")], _asked);
    }

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    [InlineData(3440, 1440)]
    [InlineData(1024, 768)]
    public void Everything_stays_on_its_page(int width, int height)
    {
        foreach (var view in new[] { Books(5_000), Books(12_345_678, 24 * 400, "", Upgrades.Junk), Books(0), Books(5_000, start: Upgrades.Lamps) })
        {
            _ledger.View = view;
            CheckPage(width, height);
        }

        _ledger.View = Books(12_345_678, 24 * 400, "", [.. AllFirst, Upgrades.Scrap, Upgrades.Booths, Upgrades.Canopy]);
        foreach (var choice in Upgrades.Choices)
        {
            Click("tab-" + choice.Slot);
            CheckPage(width, height);
            if (_ledger.View.Has(choice.Id) || _ledger.View.Chosen(choice.Slot) == choice.Id) continue;
            Click("card-" + choice.Id);
            CheckPage(width, height);
        }
    }

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    [InlineData(1024, 768)]
    public void The_houses_pages_stay_on_the_page_too(int width, int height)
    {
        foreach (var view in new[] { Books(99, 24 * 40), Books(12_345_678, 24 * 40, BarState.RaiseHouse), HouseBooks(0), HouseBooks(12_345_678, Upgrades.Room), HouseBooks(5_000, "", [.. AllHouse, .. AllRoom]) })
        {
            _ledger.View = view;
            Click("tab-house");
            CheckPage(width, height);
            if (view.Stage != BarStage.House) continue;
            Click("tab-room");
            CheckPage(width, height);
        }
    }

    [Fact]
    public void The_house_is_sold_on_its_page_once_the_bar_is_known()
    {
        _ledger.View = Books(80_000, 24 * 13);
        Assert.Equal("", Assert.Single(Arrange(), c => c.Name == "tab-house").Action);
        Assert.Equal("One more renown opens the House.", (_ledger.View with { Tidy = true }).Ahead);

        _ledger.View = Books(74_999, 24 * 40);
        Click("tab-house");
        Assert.Equal("You are 1 cat short.", _ledger.View.HouseNote);
        Assert.False(Assert.Single(Arrange(), c => c.Name == "button-house").Enabled);

        _ledger.View = Books(75_000, 24 * 40, "", Upgrades.Lamps);
        Assert.Contains(Arrange(), c => c.Name == "house-next");
        Assert.Contains(Arrange(), c => c.Name == "house-lamps");
        Assert.DoesNotContain(Arrange(), c => c.Name is "bar-shack" or "bar-lamps");
        Click("button-house");
        Assert.Equal([(LedgerAsk.House, "")], _asked);
        Click("tab-first");
        Assert.Contains(Arrange(), c => c.Name == "bar-shack");
        Assert.Equal("", Assert.Single(Arrange(), c => c.Name == "tab-room").Action);

        _ledger.View = Books(75_000, 24 * 40, BarState.RaiseHouse);
        Assert.Equal("The work is under way. 48 hours to go.", _ledger.View.HouseNote);
        Assert.Equal("The bar is shut until the House is done.", _ledger.View.Ahead);
        Click("tab-house");
        Click("button-rush");
        Assert.Equal((LedgerAsk.Rush, ""), _asked[^1]);
    }

    [Fact]
    public void The_house_brings_the_leather_book_its_upgrades_and_the_room()
    {
        _ledger.View = HouseBooks(50_000);
        Assert.Contains(Arrange(), c => c.Name == "book-leather");
        Click("tab-house");
        Assert.Contains(Arrange(), c => c.Name == "house");
        Click("row-" + Upgrades.Boards);
        Assert.Contains(Arrange(), c => c.Name == "bar-boards-next");
        Click("button-buy-" + Upgrades.Boards);
        Assert.Equal([(LedgerAsk.Buy, Upgrades.Boards)], _asked);

        Click("tab-room");
        Click("row-" + Upgrades.Safe);
        Assert.Equal("A room of your own first.", _ledger.View.Note(_ledger.View.Picked(Upgrades.Safe, Upgrades.RoomPage)));
        Assert.False(Assert.Single(Arrange(), c => c.Name == "button-buy-" + Upgrades.Safe).Enabled);
        Assert.Equal("Ready in 18 hours.", _ledger.View.Note(_ledger.View.Picked("", Upgrades.RoomPage)));

        // An older game loaded with the book on a page that isn't open in it.
        _ledger.View = Books(5_000);
        Assert.Contains(Arrange(), c => c.Name == "row-junk");
    }

    [Fact]
    public void Every_picture_a_page_asks_for_is_there()
    {
        var views = new List<LedgerView> { Books(5_000), Books(90_000, 24 * 40, "", AllFirst), Books(90_000, 24 * 40, BarState.RaiseHouse, [.. AllFirst, Upgrades.Scrap, Upgrades.Benches, Upgrades.LampPosts]) };
        views.Add(HouseBooks(50_000));
        views.Add(HouseBooks(50_000, "", [.. AllHouse, .. AllRoom]));
        views.AddRange(((string[])[.. AllHouse, Upgrades.Room]).Select(id => HouseBooks(50_000, id)));
        views.AddRange(AllRoom[1..].Select(id => HouseBooks(50_000, id, Upgrades.Room)));
        foreach (var view in views)
        {
            _ledger.View = view;
            foreach (string page in (string[])[Upgrades.FirstPage, .. Upgrades.Slots, Upgrades.HousePage, Upgrades.RoomPage, Upgrades.RoofPage])
            {
                if (!view.CanTurnTo(page)) continue;
                Click("tab-" + page);
                foreach (var picture in Arrange().SelectMany(c => c.Properties).Where(p => p.Key == "ImageTexture" && p.Value is { Length: > 0 }))
                    Assert.True(File.Exists(picture.Value!.Replace("file:", "", StringComparison.Ordinal)), picture.Value);
            }
        }
    }

    static FavourBook Told()
    {
        var favours = new FavourBook();
        favours.Begin(Errand.Table, 1);
        favours.Answer(Reply.Yes, 1);
        return favours;
    }

    static LedgerView WithGangs(LedgerView view, FavourBook favours) => view with { Gangs = GangPages.Of(favours), Under = GangPages.Under(favours), Free = true };

    /// <summary>
    /// The swamp's first page, its watch post bought or not, and its lookout lost.
    /// </summary>
    static LedgerView Swamp(bool watched, bool lost = false, string start = "")
    {
        var bar = BarStateTests.Dive();
        bar.Favours = 0;
        long free = 1_000_000;
        if (watched)
        {
            Assert.Equal(BarAnswer.Done, bar.Start(Upgrades.Watch, ref free, 24));
            bar.Rush(ref free, 24);
        }

        if (lost) bar.LoseLookout();
        if (start.Length > 0) Assert.Equal(BarAnswer.Done, bar.Start(start, ref free, 24));
        return LedgerView.Of(bar, 9_000, 26);
    }

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    [InlineData(1024, 768)]
    public void The_inns_page_has_room_for_the_better_crossbow(int width, int height)
    {
        _ledger.Turn("rot");
        foreach (bool watched in (bool[])[false, true])
        {
            var bar = BarStateTests.KnownDive();
            bar.Favours = 99;
            (long free, double now) = (1_000_000, 24 * 40);
            bar.Advance(now);
            bar.StartHouse(ref free, now);
            bar.Rush(ref free, now);
            if (watched)
            {
                bar.Start(Upgrades.Watch, ref free, now);
                bar.Rush(ref free, now);
            }

            _ledger.View = LedgerView.Of(bar, 9_000, now, true);
            Arrange(width, height);
            Click("tab-" + Upgrades.HousePage);
            CheckPage(width, height);
            var row = Arrange(width, height).Single(c => c.Name == "row-" + Upgrades.WatchCrossbow);
            if (row.Action.Length > 0) Click(row.Name);
            CheckPage(width, height);
            Assert.Equal(7, Arrange(width, height).Count(c => c.Name.StartsWith("row-", StringComparison.Ordinal)));
            Assert.All(Arrange(width, height).SelectMany(c => c.Properties).Where(p => p.Key == "ImageTexture" && p.Value is { Length: > 0 }),
                p => Assert.True(File.Exists(p.Value!.Replace("file:", "", StringComparison.Ordinal)), p.Value));
            if (!watched) Assert.Equal("A watch post first.", _ledger.View.Note(_ledger.View.On(Upgrades.HousePage).Single(r => r.Upgrade.Id == Upgrades.WatchCrossbow)));
        }
    }

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    [InlineData(1024, 768)]
    public void The_swamps_first_page_has_room_for_the_watch_post(int width, int height)
    {
        _ledger.Turn("rot");
        (LedgerView View, string Row)[] pages = [(Swamp(false), Upgrades.Watch), (Swamp(true), Upgrades.Watch), (Swamp(true, lost: true), Upgrades.Lookout), (Swamp(true, true, Upgrades.Lookout), Upgrades.Lookout)];
        foreach (var (view, row) in pages)
        {
            _ledger.View = view;
            CheckPage(width, height);
            // What stands or is on its way can't be picked.
            if (Arrange(width, height).Single(c => c.Name == "row-" + row).Action.Length > 0) Click("row-" + row);
            CheckPage(width, height);
            var all = Arrange(width, height);
            Assert.Equal(7, all.Count(c => c.Name.StartsWith("row-", StringComparison.Ordinal)));
            var pictures = all.SelectMany(c => c.Properties).Where(p => p.Key == "ImageTexture" && p.Value is { Length: > 0 }).Select(p => p.Value!).ToArray();
            Assert.Contains(pictures, p => p.EndsWith($"icon-{row}.png", StringComparison.Ordinal));
            Assert.All(pictures, p => Assert.True(File.Exists(p.Replace("file:", "", StringComparison.Ordinal)), p));
        }
    }

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    [InlineData(1024, 768)]
    public void The_gangs_have_a_page_each(int width, int height)
    {
        _ledger.View = Books(5_000);
        Assert.DoesNotContain(Arrange(), c => c.Name == "tab-gangs");

        _ledger.View = WithGangs(Books(5_000), Told());
        Click("tab-gangs");
        CheckPage(width, height);
        foreach (var gang in _ledger.View.Gangs)
        {
            Click("gang-" + gang.Name.Replace(' ', '-'));
            CheckPage(width, height);
            var all = Arrange(width, height);
            float back = all.Single(c => c.Name == "button-pick-").Bounds.Y;
            // The words end above the button.
            var book = all.Single(c => c.Name == "book").Bounds;
            float scale = book.Width / 1200;
            Assert.DoesNotContain(all, c => c.Name.StartsWith('t') && c.Name.Contains('-') && char.IsDigit(c.Name[1]) && c.Bounds.X > book.X + 600 * scale && c.Bounds.X < book.X + 1150 * scale
                && c.Bounds.Y < back && c.Bounds.Y + c.Bounds.Height > back);
            Click("button-pick-");
        }
    }

    void CheckPage(int width, int height)
    {
        {
            var all = Arrange(width, height);
            var book = Assert.Single(all, c => c.Name == "book").Bounds;
            Assert.True(book.X >= 0 && book.Y >= 0 && all.Max(c => c.Bounds.X + c.Bounds.Width) <= width && book.Y + book.Height <= height);

            // A line of writing starts at its page's margin and ends before the page does; the tabs' lie outside the book.
            float scale = book.Width / 1200, middle = book.X + book.Width / 2;
            foreach (var line in all.Where(c => c.Name.StartsWith('t') && c.Name.Contains('-') && char.IsDigit(c.Name[1])).GroupBy(c => c.Name[..c.Name.IndexOf('-')]))
            {
                float from = line.Min(c => c.Bounds.X), to = line.Max(c => c.Bounds.X + c.Bounds.Width);
                if (from > book.X + 1176 * scale) continue;
                bool left = from < middle;
                Assert.True(to <= book.X + (left ? 566 : 1150) * scale, $"{line.Key} ends at {(to - book.X) / scale:0}");
            }
        }
    }

    [Fact]
    public void Every_word_can_be_written_in_the_ledgers_letters()
    {
        var letters = new Letters(Art);
        Assert.All(GangPages.Of(Told()), g => Assert.True(letters.Has(g.Name) && letters.Has(g.About) && letters.Has(g.Wants) && letters.Has(g.Last) && letters.Has(g.Standing)));
        Assert.All(Upgrades.Listed.Concat(Upgrades.Choices), u => Assert.True(letters.Has(u.Name) && letters.Has(u.Line)));

        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
            Assert.True(letters.Has(LedgerView.Number(1_234_567)));
        }
        finally { CultureInfo.CurrentCulture = before; }
    }

    static readonly string[] AllFirst = [.. BarStateTests.ForTheHub.Select(u => u.Id)], AllHouse = [.. BarStateTests.HubsHouse.Select(u => u.Id)],
        AllRoom = [.. Upgrades.OwnRoom.Select(u => u.Id)];

    [Fact]
    public void The_other_pages_open_with_renown()
    {
        _ledger.View = Books(5_000, 24 * 5);
        Assert.Equal("", Assert.Single(Arrange(), c => c.Name == "tab-counter").Action);

        _ledger.View = Books(5_000, 24 * 10);
        Click("tab-counter");
        Assert.DoesNotContain(Arrange(), c => c.Name.StartsWith("button-buy", StringComparison.Ordinal));
        Click("card-" + Upgrades.Scrap);
        Assert.Contains(Arrange(), c => c.Name == "bar-counter-scrap-next");
        Assert.DoesNotContain(Arrange(), c => c.Name == "bar-counter");
        Click("button-buy-" + Upgrades.Scrap);
        Assert.Equal([(LedgerAsk.Buy, Upgrades.Scrap)], _asked);
        Click("tab-first");
        Assert.Contains(Arrange(), c => c.Name == "row-junk");
        Assert.Equal("", Assert.Single(Arrange(), c => c.Name == "tab-house").Action);
    }

    [Fact]
    public void What_stands_cannot_be_bought_again_and_benches_take_the_tables_place()
    {
        _ledger.View = Books(50_000, 24 * 10, "", [.. AllFirst, Upgrades.Benches]);
        Click("tab-seating");
        var all = Arrange();
        Assert.Contains(all, c => c.Name == "bar-seating-benches");
        Assert.DoesNotContain(all, c => c.Name == "bar-table");
        Assert.Equal("", Assert.Single(all, c => c.Name == "card-" + Upgrades.Benches).Action);
        Assert.Equal("Ready in 9 hours. The old one goes.", _ledger.View.Note(_ledger.View.Choices.Single(r => r.Upgrade.Id == Upgrades.Booths)));
        Click("card-" + Upgrades.Booths);
        Assert.DoesNotContain(Arrange(), c => c.Name == "bar-seating-benches");
        Assert.Contains(Arrange(), c => c.Name == "bar-seating-booths-next");
    }

    [Fact]
    public void The_book_changes_once_every_page_of_choices_is_done()
    {
        _ledger.View = Books(50_000, 24 * 10, "", [.. AllFirst, Upgrades.Scrap, Upgrades.Booths, Upgrades.Canopy]);
        Assert.Contains(Arrange(), c => c.Name == "book-stained");
        _ledger.View = Books(50_000, 24 * 10, "", [.. AllFirst, Upgrades.Scrap, Upgrades.Booths, Upgrades.Canopy, Upgrades.Plain]);
        Assert.Contains(Arrange(), c => c.Name == "book-tidy");
    }

    [Theory]
    [InlineData("stained")]
    [InlineData("tidy")]
    [InlineData("leather")]
    public void Every_picture_is_there(string book)
    {
        var files = BarStateTests.ForTheHub.SelectMany(u => new[] { $"bar-{u.Id}.png", $"bar-{u.Id}-next.png", $"icon-{u.Id}.png" })
            .Concat(Upgrades.Choices.SelectMany(u => new[] { $"bar-{u.Id}.png", $"bar-{u.Id}-next.png", $"choice-{u.Id}.png" }))
            .Concat(["bar-shack.png", "bar-counter.png", "book.jpg"]);
        Assert.All(files, f => Assert.True(File.Exists(Path.Combine(Art, book, f)), f));
    }

    /// <summary>
    /// With LEDGER_PREVIEW naming a folder, writes the laid out pages there for tools/LedgerArt/preview.js to draw, of the bar LEDGER_PREVIEW_BAR names. Otherwise does nothing.
    /// </summary>
    [Fact]
    public void Preview()
    {
        if (Environment.GetEnvironmentVariable("LEDGER_PREVIEW") is not { Length: > 0 } folder) return;
        if (Environment.GetEnvironmentVariable("LEDGER_PREVIEW_BAR") is { Length: > 0 } bar) _ledger.Turn(bar);

        void Save(string name, LedgerView view, string pick = "", string tab = "")
        {
            _ledger.View = view;
            if (tab.Length > 0) Click("tab-" + tab);
            if (pick.Length > 0) Click((Upgrades.Slots.Contains(tab) ? "card-" : "row-") + pick);
            var page = Arrange().Select(c => new
            {
                c.Name, c.Bounds.X, c.Bounds.Y, W = c.Bounds.Width, H = c.Bounds.Height, c.Enabled, Properties = c.Properties.ToDictionary(p => p.Key, p => p.Value),
                Fill = new[] { c.Background.X, c.Background.Y, c.Background.Z, c.Background.W },
            });
            File.WriteAllText(Path.Combine(folder, name + ".json"), JsonSerializer.Serialize(page));
        }

        Save("first-day", Books(1_300, 26));
        Save("no-keeper", Books(14_200, 24 * 6.5, "", Upgrades.Junk) with { Pouring = false, Hire = BarAnswer.Done });
        Save("keeper-coming", HouseBooks(14_200) with { Pouring = false, Hire = BarAnswer.Busy });
        Save("two-done", Books(14_200, 24 * 6.5, "", Upgrades.Junk, Upgrades.Lamps));
        Save("counter", Books(24_300, 24 * 9, "", AllFirst), Upgrades.Polished, Upgrades.Counter);
        Save("seating", Books(24_300, 24 * 12, "", [.. AllFirst, Upgrades.Scrap]), Upgrades.Booths, Upgrades.Seating);
        Save("portrait", Books(38_400, 24 * 19, "", [.. AllFirst, Upgrades.Polished, Upgrades.Booths]), Upgrades.Framed, Upgrades.Portrait);
        Save("tidy-outside", Books(38_400, 24 * 19, "", [.. AllFirst, Upgrades.Polished, Upgrades.Benches, Upgrades.LampPosts, Upgrades.Plain]), Upgrades.Canopy, Upgrades.Outside);
        Save("outside-both", Books(38_400, 24 * 19, "", [.. AllFirst, Upgrades.Polished, Upgrades.Benches, Upgrades.LampPosts, Upgrades.Canopy, Upgrades.Plain]), tab: Upgrades.Outside);
        Save("tidy-first", Books(38_400, 24 * 19, "", [.. AllFirst, Upgrades.Polished, Upgrades.Booths, Upgrades.Canopy, Upgrades.Framed]), tab: "first");
        Save("house-sale", Books(81_250, 24 * 41, "", [.. AllFirst, Upgrades.Polished, Upgrades.Booths, Upgrades.Canopy]), tab: Upgrades.HousePage);
        Save("house-first", HouseBooks(26_700, "", Upgrades.Fans, Upgrades.TopShelf), Upgrades.Upstairs, Upgrades.HousePage);
        Save("room", HouseBooks(31_900, "", [.. AllHouse, Upgrades.Room, Upgrades.Beds]), Upgrades.Safe, Upgrades.RoomPage);
        Save("roof", HouseBooks(48_000, "", [.. AllHouse, .. AllRoom, Upgrades.Crossbow, Upgrades.Chairs]), Upgrades.SecondCrossbow, Upgrades.RoofPage);
        Save("watch", WithGangs(Swamp(false), Told()), Upgrades.Watch);
        Save("lookout-lost", WithGangs(Swamp(true, lost: true), Told()), Upgrades.Lookout);
        Save("gangs", WithGangs(Books(14_200, 24 * 6.5, "", Upgrades.Junk), Told()), tab: "gangs");
        Save("short-of-favours", WithGangs(Books(14_200, 24 * 6.5, "", Upgrades.Junk), Told()) with { Favours = 0 });
        foreach (string gang in (string[])["The Hounds", "The Blackshifters", "The Grayflayers", "The Stone Rats", "The Twinblades"])
        {
            Save("gang-" + gang[4..].Replace(' ', '-'), WithGangs(Books(14_200, 24 * 6.5, "", Upgrades.Junk), Told()), tab: "gangs");
            Click("gang-" + gang.Replace(' ', '-'));
            Save("gang-" + gang[4..].Replace(' ', '-'), _ledger.View!);
            Click("button-pick-");
        }
        Save("room-all", HouseBooks(48_000, "", [.. AllHouse, .. AllRoom]), tab: Upgrades.RoomPage);
    }
}
