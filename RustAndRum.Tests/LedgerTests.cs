using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Meitou.Data.Ui;
using Meitou.Game.Ui;
using RustAndRum.Bar;
using RustAndRum.Ledger;

namespace RustAndRum.Tests;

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
        Assert.Equal(["bar-shack", "bar-junk-next", "bar-counter"], Layers());
        Click("row-" + Upgrades.Lamps);
        Assert.Equal(["bar-shack", "bar-junk", "bar-lamps-next", "bar-counter"], Layers());
        _ledger.View = Books(5_000, done: [Upgrades.Junk, Upgrades.Lamps]);
        Assert.Equal(["bar-shack", "bar-lamps", "bar-table-next", "bar-counter"], Layers());
        _ledger.View = Books(5_000, done: [.. Upgrades.First.Select(u => u.Id)]);
        Assert.Equal(["bar-shack", "bar-lamps", "bar-table", "bar-sign", "bar-barrels", "bar-counter"], Layers());
        Assert.DoesNotContain(Arrange(), c => c.Name.StartsWith("button-buy", StringComparison.Ordinal));
    }

    [Fact]
    public void While_the_crew_works_it_offers_to_finish()
    {
        _ledger.View = Books(5_000, start: Upgrades.Lamps);
        Assert.Equal("The crew is at it. 12 hours to go.", _ledger.View.Note(null));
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
        Assert.All(Upgrades.First.Concat(Upgrades.Choices), u => Assert.True(letters.Has(u.Name) && letters.Has(u.Line)));

        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
            Assert.True(letters.Has(LedgerView.Number(1_234_567)));
        }
        finally { CultureInfo.CurrentCulture = before; }
    }

    static readonly string[] AllFirst = [.. Upgrades.First.Select(u => u.Id)];

    [Fact]
    public void The_other_pages_open_with_renown()
    {
        _ledger.View = Books(5_000);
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
        Assert.Equal("Ready in half a day. The old one goes.", _ledger.View.Note(_ledger.View.Choices.Single(r => r.Upgrade.Id == Upgrades.Booths)));
        Click("card-" + Upgrades.Booths);
        Assert.DoesNotContain(Arrange(), c => c.Name == "bar-seating-benches");
        Assert.Contains(Arrange(), c => c.Name == "bar-seating-booths-next");
    }

    [Fact]
    public void The_book_changes_once_the_three_pages_are_done()
    {
        _ledger.View = Books(50_000, 24 * 10, "", [.. AllFirst, Upgrades.Scrap, Upgrades.Booths]);
        Assert.Contains(Arrange(), c => c.Name == "book-stained");
        _ledger.View = Books(50_000, 24 * 10, "", [.. AllFirst, Upgrades.Scrap, Upgrades.Booths, Upgrades.Canopy]);
        Assert.Contains(Arrange(), c => c.Name == "book-tidy");
    }

    [Theory]
    [InlineData("stained")]
    [InlineData("tidy")]
    public void Every_picture_is_there(string book)
    {
        var files = Upgrades.First.SelectMany(u => new[] { $"bar-{u.Id}.png", $"bar-{u.Id}-next.png", $"icon-{u.Id}.png" })
            .Concat(Upgrades.Choices.SelectMany(u => new[] { $"bar-{u.Id}.png", $"bar-{u.Id}-next.png", $"choice-{u.Id}.png" }))
            .Concat(["bar-shack.png", "bar-counter.png", "book.jpg"]);
        Assert.All(files, f => Assert.True(File.Exists(Path.Combine(Art, book, f)), f));
    }

    /// <summary>
    /// With LEDGER_PREVIEW naming a folder, writes the laid out pages there for tools/LedgerArt/preview.js to draw. Otherwise does nothing.
    /// </summary>
    [Fact]
    public void Preview()
    {
        if (Environment.GetEnvironmentVariable("LEDGER_PREVIEW") is not { Length: > 0 } folder) return;

        void Save(string name, LedgerView view, string pick = "", string tab = "")
        {
            _ledger.View = view;
            if (tab.Length > 0) Click("tab-" + tab);
            if (pick.Length > 0) Click((tab.Length > 0 ? "card-" : "row-") + pick);
            var page = Arrange().Select(c => new
            {
                c.Name, c.Bounds.X, c.Bounds.Y, W = c.Bounds.Width, H = c.Bounds.Height, c.Enabled, Properties = c.Properties.ToDictionary(p => p.Key, p => p.Value),
                Fill = new[] { c.Background.X, c.Background.Y, c.Background.Z, c.Background.W },
            });
            File.WriteAllText(Path.Combine(folder, name + ".json"), JsonSerializer.Serialize(page));
        }

        Save("first-day", Books(1_300, 26));
        Save("two-done", Books(14_200, 24 * 6.5, "", Upgrades.Junk, Upgrades.Lamps));
        Save("counter", Books(24_300, 24 * 9, "", AllFirst), Upgrades.Polished, Upgrades.Counter);
        Save("seating", Books(24_300, 24 * 12, "", [.. AllFirst, Upgrades.Scrap]), Upgrades.Booths, Upgrades.Seating);
        Save("tidy-outside", Books(38_400, 24 * 19, "", [.. AllFirst, Upgrades.Polished, Upgrades.Benches, Upgrades.LampPosts]), Upgrades.Canopy, Upgrades.Outside);
        Save("tidy-first", Books(38_400, 24 * 19, "", [.. AllFirst, Upgrades.Polished, Upgrades.Booths, Upgrades.Canopy]), tab: "first");
    }
}
