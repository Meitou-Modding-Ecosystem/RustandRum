using System.Collections.Concurrent;
using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Game.Ui;
using ThreeLeggedBonedog.Bar;

namespace ThreeLeggedBonedog.Ledger;

/// <summary>
/// One bar's books for the ledger to show.
/// </summary>
sealed class LedgerBook(string bar)
{
    LedgerView? _view;

    public string Bar => bar;

    /// <summary>
    /// Null before the simulation's first. Set by the simulation, read by the interface.
    /// </summary>
    public LedgerView? View { get => Volatile.Read(ref _view); set => Volatile.Write(ref _view, value); }
}

/// <summary>
/// The ledger: an open book with the bar drawn on its left page and what can be bought on its right. It lies in the overlay, laid out on a
/// sheet of <see cref="Wide"/> x <see cref="Tall"/> and scaled to the screen. It reads <see cref="View"/> and asks through <see cref="Ask"/>.
/// </summary>
public sealed class LedgerWindow(string art) : IUiExtension
{
    /// <summary>
    /// The sheet: the book is 1200 x 762 at its left, the page tabs stick out at its right.
    /// </summary>
    const float Wide = 1310, Tall = 762;

    const float Left = 56, Right = 640, PageWide = 502;

    /// <summary>
    /// How far apart the lines ruled on the pages are.
    /// </summary>
    internal const float Ruled = 34;

    /// <summary>
    /// The baseline of what is written on the page's <paramref name="line"/>th ruled line, the title's the first: just over the line, with room for the tails of its letters.
    /// </summary>
    internal static float On(int line) => 47 + Ruled * line - 6;

    static readonly Vector4 Ink = Colour(0x2b2018), Faint = Colour(0x46301c), Gone = Colour(0x4f3c20), Red = Colour(0x8a2a1c), Cream = Colour(0xead9b4);

    static readonly (string Page, string Name)[] Tabs =
        [(Upgrades.FirstPage, "The Dive"), (Upgrades.Counter, "Counter"), (Upgrades.Seating, "Seating"), (Upgrades.Outside, "Outside"), (Upgrades.Portrait, "Portrait"), (Upgrades.HousePage, "House"), (Upgrades.RoomPage, "Your room"), (Upgrades.RoofPage, "Roof")];

    static readonly (string Page, string Name) BunkTab = (Upgrades.BunkPage, "Bunkhouse");

    /// <summary>
    /// The page on the swamp's gangs, after the others.
    /// </summary>
    internal const string GangsPage = "gangs";

    readonly Letters _letters = new(art);
    readonly Dictionary<string, string> _styles = [];
    string _press = "", _pick = "", _page = Upgrades.FirstPage, _book = "stained";
    int _line;
    Look _look = LookOf(BarPlace.Hub.Key);

    /// <summary>
    /// The book's name in those of its styles, which take no slash.
    /// </summary>
    string BookStyle => _book.Replace('/', '-');

    /// <summary>
    /// How a bar's ledger looks: its books' folder in the art, the end of its styles' names, and what its first page says.
    /// </summary>
    readonly record struct Look(string Folder, string Style, string Name, string Where)
    {
        public string Say(string text) => Folder.Length > 0 ? SwampWords.Of(text) : text;
    }

    static Look LookOf(string bar) => bar == BarPlace.Rot.Key ? new("rat/", "-rat", BarPlace.Rot.Name, "In the swamp, by Rot.") : new("", "", BarPlace.Hub.Name, "Outside the Hub.");

    // The page is made again only when something on it changed: the overlay is laid out 20 times a second.
    (LedgerView? View, string Bar, string Page, string Pick, float Width, float Height) _made;
    UiNode? _node;

    public string Id => "three-legged-bonedog";

    /// <summary>
    /// Every bar's books, by <see cref="BarPlace.Key"/>.
    /// </summary>
    readonly ConcurrentDictionary<string, LedgerBook> _books = new(StringComparer.Ordinal);
    LedgerBook? _shown;

    internal LedgerBook BookOf(string bar) => _books.GetOrAdd(bar, static key => new(key));

    LedgerBook Shown => Volatile.Read(ref _shown) ?? BookOf(BarPlace.Hub.Key);

    /// <summary>
    /// The bar whose books are shown: the last opened, at first the one outside The Hub.
    /// </summary>
    public string Bar => Shown.Bar;

    /// <summary>
    /// The books shown.
    /// </summary>
    public LedgerView? View { get => Shown.View; set => Shown.View = value; }

    /// <summary>
    /// Whether the book is open. The interface's thread only.
    /// </summary>
    public bool IsOpen { get; private set; }

    /// <summary>
    /// What the player asks for, called on the interface's thread.
    /// </summary>
    public Action<LedgerAsk, string> Ask { get; set; } = (_, _) => { };

    public void Open() => (_page, _pick, IsOpen) = (Upgrades.FirstPage, "", true);

    /// <summary>
    /// Opens a bar's books.
    /// </summary>
    public void Open(string bar)
    {
        Turn(bar);
        Open();
    }

    /// <summary>
    /// Shows a bar's books from now on, without opening them.
    /// </summary>
    public void Turn(string bar) => Volatile.Write(ref _shown, BookOf(bar));

    public void Close() => IsOpen = false;

    public void Register(UiRegistration registration)
    {
        void Style(string name, Vector4 fill, Vector4? hover = null, Vector4? disabled = null) =>
            _styles[name] = registration.RegisterStyle(name, new UiStyle { Background = fill, Hover = hover, Active = hover, Disabled = disabled });

        _styles.Clear();
        _node = null;
        Style("clear", Vector4.Zero);
        Style("line", Ink);
        Style("thin", Colour(0x6d5334));
        Style("row", Vector4.Zero, Colour(0x9d8152, 0.45f));
        Style("paper-stained", Colour(0xb49b6e));
        Style("paper-tidy", Colour(0xd9c79f));
        Style("paper-leather", Colour(0xe6d7b6));
        Style("picked-stained", Colour(0x9d8152));
        Style("picked-tidy", Colour(0xc4a873));
        Style("picked-leather", Colour(0xcfb27c));
        Style("button", Colour(0x3a2417), Colour(0x573826), Colour(0x3a2417, 0.35f));
        Style("tab-on-stained", Colour(0xb89f72));
        Style("tab-on-tidy", Colour(0xd9c7a0));
        Style("tab-on-leather", Colour(0xe6d8b6));
        Style("tab-open", Colour(0x8c7349), Colour(0xa3885a));
        Style("tab-shut", Colour(0x5f4c31));
        Style("paper-rat-stained", Colour(0xa19d73));
        Style("paper-rat-tidy", Colour(0xc8c49e));
        Style("paper-rat-leather", Colour(0xdcd9b5));
        Style("picked-rat-stained", Colour(0x868557));
        Style("picked-rat-tidy", Colour(0xaaab7c));
        Style("picked-rat-leather", Colour(0xb9bb88));
        Style("button-rat", Colour(0x1f3327), Colour(0x34503e), Colour(0x1f3327, 0.35f));
        Style("tab-on-rat-stained", Colour(0xaba67c));
        Style("tab-on-rat-tidy", Colour(0xcdc9a3));
        Style("tab-on-rat-leather", Colour(0xdfdcb8));
        Style("tab-open-rat", Colour(0x737a4f), Colour(0x8a9161));
        Style("tab-shut-rat", Colour(0x474d33));

        _press = registration.RegisterAction("press", c => Press(c.Argument));
        registration.Contribute(UiSlots.Overlay, c => IsOpen && View is { } view ? Page(view, c.Viewport) : new UiNode("ledger") { Visible = false, Pickable = false });
        registration.AddKeyInput(input =>
        {
            if (!IsOpen || View is null || !input.Cancel) return false;
            Close();
            return true;
        });
    }

    void Press(string argument)
    {
        if (argument == "close") { Close(); return; }
        if (argument.StartsWith("pick:", StringComparison.Ordinal)) { _pick = argument[5..]; return; }
        if (argument.StartsWith("page:", StringComparison.Ordinal)) { (_page, _pick) = (argument[5..], ""); return; }

        if (argument == "till") Ask(LedgerAsk.EmptyTill, "");
        else if (argument == "house") Ask(LedgerAsk.House, "");
        else if (argument == "rush") Ask(LedgerAsk.Rush, "");
        else if (argument == "hire") Ask(LedgerAsk.Hire, "");
        else if (argument == "bouncer") Ask(LedgerAsk.HireBouncer, "");
        else if (argument.StartsWith("buy:", StringComparison.Ordinal)) Ask(LedgerAsk.Buy, argument[4..]);
    }

    #region The page

    UiNode Page(LedgerView view, UiRect screen)
    {
        var made = (view, Shown.Bar, _page, _pick, screen.Width, screen.Height);
        if (_node is not null && _made == made) return _node;

        float scale = Math.Min(screen.Width * 0.94f / Wide, screen.Height * 0.86f / Tall);
        var root = new UiNode("ledger")
        {
            Placement = new(Wide * scale, Tall * scale, MathF.Round((screen.Width - Wide * scale) / 2), MathF.Round((screen.Height - Tall * scale) / 2)),
            Style = _styles["clear"],
            Pickable = false,
            // Over the whole HUD: on the default layer the health panel's words and the squad's portraits draw through the book.
            Layer = UiOverlayLayer.Popup,
        };
        var sheet = new Sheet(root.Children, scale);
        _line = 0;
        _look = LookOf(Shown.Bar);
        _book = _look.Folder + view.Book;
        DrawTabs(sheet, view);
        // The book takes the pointer, so that a click on it doesn't give the squad an order behind it. Its picture is loaded the first time
        // it is opened: until then the ink stands on plain paper.
        sheet.Add(new UiNode("book") { Placement = sheet.At(0, 0, 1200, 762), Style = _styles["paper-" + BookStyle] });
        Picture(sheet, "book-" + BookStyle, "book.jpg", 0, 0, 1200, 762);
        if (!view.CanTurnTo(_page)) _page = Upgrades.FirstPage;   // a loaded game's books may be older
        bool choice = Upgrades.Slots.Contains(_page), sale = _page == Upgrades.HousePage && view.Stage != BarStage.House;
        var picked = !choice ? sale ? null : view.Picked(_pick, _page) : view.Choices.FirstOrDefault(r => r.Upgrade.Id == _pick && r.Answer != BarAnswer.AlreadyDone);
        LeftPage(sheet, view, view.Work.Length > 0 ? view.Work : sale ? BarState.RaiseHouse : picked?.Upgrade.Id ?? (_page == Upgrades.BunkPage ? Upgrades.BunkPage : ""));
        if (_page == GangsPage) GangsSheet(sheet, view);
        else if (choice) ChoicePage(sheet, view, picked);
        else if (sale) SalePage(sheet, view);
        else ListPage(sheet, view, picked);

        (_made, _node) = (made, root);
        return root;
    }

    void DrawTabs(Sheet sheet, LedgerView view)
    {
        (string Page, string Name)[] tabs = [.. Tabs, .. view.On(Upgrades.BunkPage).Any() ? [BunkTab] : ((string, string)[])[], .. view.Gangs.Count > 0 ? [(GangsPage, "The gangs")] : ((string, string)[])[]];
        // Ten of them only fit a little closer together.
        float step = tabs.Length > 9 ? 66 : 70;
        for (int i = 0; i < tabs.Length; i++)
        {
            var (page, name) = tabs[i];
            float top = 48 + i * step;
            bool on = page == _page, open = view.CanTurnTo(page);
            sheet.Add(new UiNode("tab-" + page, open ? UiNodeKind.Button : UiNodeKind.Panel)
            {
                Placement = sheet.At(1176, top, on ? 130 : 122, 58), Style = _styles[on ? "tab-on-" + BookStyle : (open ? "tab-open" : "tab-shut") + _look.Style],
                Action = open ? _press : "", Argument = open ? "page:" + page : "",
                Tooltip = _look.Say(open ? "" : page == Upgrades.BunkPage ? view.BunkTakes : page is Upgrades.RoomPage or Upgrades.RoofPage ? "Needs the House" : view.Takes(page == Upgrades.HousePage)),
            });
            Text(sheet, name, Face.Roman, 18, 1208, top + 35, on || open ? Ink : Colour(0x1f150d));
        }
    }

    void LeftPage(Sheet sheet, LedgerView view, string next)
    {
        Text(sheet, _look.Name, view.Book == "stained" ? Face.Hand : Face.Roman, view.Book == "stained" ? 31 : 30, Left, On(1), Ink);
        Picture(sheet, "bonedog", "bonedog.png", Left + PageWide - 104, 40, 104, 78);
        Text(sheet, $"{_look.Where} Day {Math.Max(1, view.Day)} since opening.", Face.Italic, 19, Left, On(2), Faint);

        Line(sheet, Left, 117, PageWide, 2);
        (string Name, string Value)[] numbers =
        [
            ("In your purse", Cats(view.Cats)), ("In the till", Cats(view.Till)),
            ("Renown", view.Stage == BarStage.House || view.Renown >= BarState.HouseRenown ? $"{view.Renown}"
                : $"{view.Renown} of {(view.Renown >= BarState.PagesRenown ? BarState.HouseRenown : BarState.PagesRenown)}"),
        ];
        for (int i = 0; i < numbers.Length; i++)
        {
            Text(sheet, numbers[i].Name, Face.Roman, 17, Left + i * 167, On(3), Faint);
            Text(sheet, numbers[i].Value, Face.Roman, 27, Left + i * 167, On(4), Ink);
        }

        Line(sheet, Left, 184, PageWide, 1);

        if (view.KeeperNote.Length > 0) Text(sheet, view.KeeperNote, Face.Italic, 19, Left, On(5), Red);
        foreach (string layer in view.Layers(next)) Picture(sheet, layer, layer + ".png", Left - 6, 236, 514, 330);

        if (next == BarState.RaiseHouse) Text(sheet, "In red: the House", Face.Italic, 19, Left, On(16), Red);
        else if (Upgrades.Find(next) is { } drawn && !(drawn.Page == Upgrades.BunkPage && view.Has(next)))
            Text(sheet, next switch
            {
                Upgrades.Junk => "In red: the junk, on its way out",
                Upgrades.Scrap => "In red: the scrap counter",
                Upgrades.Polished => "In red: the polished counter",
                _ when drawn.Slot == Upgrades.Portrait => $"In red: the {drawn.Name.ToLowerInvariant()} portrait",
                _ when drawn.Slot.Length > 0 => $"In red: the {drawn.Name.ToLowerInvariant()}",
                _ => $"In red: {char.ToLowerInvariant(drawn.Name[0])}{drawn.Name[1..]}",
            }, Face.Italic, 19, Left, On(16), Red);
        Button(sheet, "till", "Empty the till", Left, 618, view.Till > 0);
        if (view.Hire is BarAnswer.Done or BarAnswer.TooDear)
            Button(sheet, "hire", $"Hire a barkeep, {Cats(BarState.HirePrice)}", Left + PageWide, 618, view.Hire == BarAnswer.Done, fromRight: true);
        // One hire at a time on the page: somebody to pour comes first.
        else if (view.Pouring && view.Bouncer is BarAnswer.Done or BarAnswer.TooDear)
            Button(sheet, "bouncer", $"Hire a bouncer, {Cats(BarState.BouncerPrice)}", Left + PageWide, 618, view.Bouncer == BarAnswer.Done, fromRight: true);
    }

    void ListPage(Sheet sheet, LedgerView view, LedgerRow? picked)
    {
        var (title, line) = _page switch
        {
            Upgrades.HousePage => ("The House", "Two floors to fill. The bar stays open meanwhile."),
            Upgrades.RoomPage => ("Your room", "Upstairs, at the quiet end. Guests keep out."),
            Upgrades.RoofPage => ("The roof", "Up the second flight of stairs. Mind the edge."),
            Upgrades.BunkPage => ("The bunkhouse", "Next door. They pay by the night, and mostly they wake."),
            _ => ("First things", "Paid from the purse. The bar stays open meanwhile."),
        };
        Text(sheet, title, Face.Roman, 30, Right, On(1), Ink);
        Text(sheet, line, Face.Italic, 19, Right, On(2), Faint);
        Line(sheet, Right, 117, PageWide, 2);

        float top = RowsTop;
        foreach (var row in view.On(_page))
        {
            Row(sheet, view, row, row == picked, top);
            top += RowHigh;
        }

        Foot(sheet, view, picked, full: top > On(16) - Ruled);
    }

    /// <summary>
    /// The House's page before it stands: what it is and what it costs.
    /// </summary>
    void SalePage(Sheet sheet, LedgerView view)
    {
        Text(sheet, "The House", Face.Roman, 30, Right, On(1), Ink);
        Text(sheet, "The shack comes down and something better goes up.", Face.Italic, 19, Right, On(2), Faint);
        Line(sheet, Right, 117, PageWide, 2);
        Picture(sheet, "sale-house", "sale-house.png", Right, 130, 500, 240);

        float y = On(10);
        foreach (string line in (string[])["Two floors, and room for a proper crowd.", "Four times the takings of the Dive.", "A room upstairs that could be yours.", "The bar shuts for two days while it goes up."])
        {
            Text(sheet, line, Face.Roman, 20, Right, y, Faint);
            y += Ruled;
        }

        if (view.Raising) Text(sheet, "at work", Face.Hand, 28, Right, On(15), Red);
        else Text(sheet, Cats(view.Prices.House), Face.Roman, 28, Right, On(15), Ink);
        Foot(sheet, view, view.HouseNote, view.House, "house", view.Prices.House);
    }

    /// <summary>
    /// The five gangs and what they think of the bar, or the one that was picked.
    /// </summary>
    void GangsSheet(Sheet sheet, LedgerView view)
    {
        if (view.Gangs.FirstOrDefault(g => g.Name == _pick) is { } gang)
        {
            Text(sheet, gang.Name, Face.Roman, 30, Right, On(1), Ink);
            Text(sheet, gang.Standing + ".", Face.Italic, 19, Right, On(2), gang.Trouble ? Red : Faint);
            Line(sheet, Right, 117, PageWide, 2);
            float y = On(4);
            foreach (var (text, face, size) in ((string, Face, float)[])[(gang.About, Face.Roman, 21), ("They want: " + char.ToLowerInvariant(gang.Wants[0]) + gang.Wants[1..], Face.Italic, 20), (gang.Last, Face.Hand, 24)])
            {
                if (text.Length == 0) continue;
                foreach (string line in _letters.Wrap(text, face, size, PageWide))
                {
                    Text(sheet, line, face, size, Right, y, face == Face.Hand ? Red : face == Face.Italic ? Faint : Ink);
                    y += Ruled;
                }

                y += Ruled;
            }

            Button(sheet, "pick:", "All the gangs", Right, 562, true);
            Foot(sheet, view, "", null, "", 0);
            return;
        }

        Text(sheet, "The gangs", Face.Roman, 30, Right, On(1), Ink);
        Text(sheet, view.Favours is > 0 and var done ? $"Five of them. Favours done: {done}." : "Five of them. You can't please everyone.", Face.Italic, 19, Right, On(2), Faint);
        Line(sheet, Right, 117, PageWide, 2);
        float top = RowsTop;
        foreach (var g in view.Gangs)
        {
            sheet.Add(new UiNode("gang-" + g.Name.Replace(' ', '-'), UiNodeKind.Button)
            {
                Placement = sheet.At(Right - 12, top, PageWide + 24, RowHigh - 1), Style = _styles["row"], Action = _press, Argument = "pick:" + g.Name,
            });
            Text(sheet, g.Name, Face.Roman, 24, Right, top + RowFirst, Ink);
            Text(sheet, g.Standing, Face.Italic, 18, Right, top + RowFirst + Ruled, Faint);
            if (g.Trouble) Text(sheet, "trouble", Face.Hand, 23, Right + PageWide, top + RowFirst, Red, fromRight: true);
            Line(sheet, Right, top + RowHigh - 2, PageWide, 1, "thin");
            top += RowHigh;
        }

        // The button for the work under way takes the line's right half.
        if (view.Work.Length > 0) Text(sheet, view.Under, Face.Italic, 19, Right, On(15), Faint);
        Foot(sheet, view, view.Work.Length > 0 ? "" : view.Under, null, "", 0);
    }

    /// <summary>
    /// A slot's page: its two choices side by side.
    /// </summary>
    void ChoicePage(Sheet sheet, LedgerView view, LedgerRow? picked)
    {
        string stands = view.Chosen(_page);
        Text(sheet, _page switch { Upgrades.Counter => "The counter", Upgrades.Seating => "The seating", Upgrades.Portrait => "The portrait", _ => "Outside" }, Face.Roman, 30, Right, On(1), Ink);
        Text(sheet, _page == Upgrades.Outside ? "There is room out here for both." : stands.Length > 0 ? "You can change it for the price of the new one." : "Pick one. You can change it later for the price of the new one.",
            Face.Italic, 19, Right, On(2), Faint);
        Line(sheet, Right, 117, PageWide, 2);

        float x = Right;
        foreach (var row in view.Choices.Where(r => r.Upgrade.Slot == _page))
        {
            var u = row.Upgrade;
            bool done = row.Answer == BarAnswer.AlreadyDone;
            sheet.Add(new UiNode("card-" + u.Id, done ? UiNodeKind.Panel : UiNodeKind.Button)
            {
                Placement = sheet.At(x - 8, 134, 250, 392), Style = _styles[row == picked ? "picked-" + BookStyle : done ? "clear" : "row"],
                Action = done ? "" : _press, Argument = done ? "" : "pick:" + u.Id,
            });
            Picture(sheet, "choice-" + u.Id, $"choice-{u.Id}.png", x + 2, 150, 230, 160);
            Text(sheet, u.Name, Face.Roman, 27, x + 4, On(9), Ink);
            float y = On(10);
            foreach (string line in _letters.Wrap(_look.Say(u.Line), Face.Italic, 19, 230))
            {
                Text(sheet, line, Face.Italic, 19, x + 4, y, Faint);
                y += Ruled;
            }

            if (done || view.Work == u.Id) Text(sheet, done ? "paid" : "at work", Face.Hand, 26, x + 4, On(14), Red);
            else Text(sheet, Cats(u.Price), Face.Roman, 26, x + 4, On(14), Ink);
            x += 260;
        }

        Foot(sheet, view, picked);
    }

    /// <summary>
    /// The foot of the right page: what the picked thing takes, and the button that pays for it or hurries it.
    /// </summary>
    void Foot(Sheet sheet, LedgerView view, LedgerRow? picked, bool full = false)
    {
        string note = picked is null && view.Work.Length == 0 && view.Choices.Any(r => r.Upgrade.Slot == _page && r.Answer != BarAnswer.AlreadyDone) ? "Pick one to see it in the drawing." : view.Note(picked);
        Foot(sheet, view, note, picked?.Answer, "buy:" + picked?.Upgrade.Id, picked?.Upgrade.Price ?? 0, full);
    }

    void Foot(Sheet sheet, LedgerView view, string note, BarAnswer? answer, string argument, int price, bool full = false)
    {
        // Under a page full of rows the words and the button stand a line lower.
        float pay = full ? 595 : 562;
        Text(sheet, note, Face.Italic, 19, Right, On(full ? 17 : 16), Faint);
        if (view.Work.Length > 0) Button(sheet, "rush", $"Finish now, {LedgerView.Number(view.RushPrice)} cats", Right + PageWide, pay, view.Cats >= view.RushPrice, fromRight: true);
        else if (answer is not null) Button(sheet, argument, $"Pay {LedgerView.Number(price)} cats", Right + PageWide, pay, answer == BarAnswer.Done, fromRight: true);

        if (!full) Line(sheet, Right, 625, PageWide, 1, "thin");
        Text(sheet, view.Ahead, Face.Italic, 19, Right, On(18), Faint);
        Button(sheet, "close", "Close the book", Right + PageWide, 682, true, fromRight: true);
    }

    /// <summary>
    /// A row takes two ruled lines, its name on the one and the words under it on the other.
    /// </summary>
    const float RowsTop = 117, RowHigh = 2 * Ruled, RowFirst = 26;

    void Row(Sheet sheet, LedgerView view, LedgerRow row, bool picked, float top)
    {
        var u = row.Upgrade;
        bool done = row.Answer == BarAnswer.AlreadyDone, working = view.Work == u.Id;
        sheet.Add(new UiNode("row-" + u.Id, done ? UiNodeKind.Panel : UiNodeKind.Button)
        {
            Placement = sheet.At(Right - 12, top, PageWide + 24, RowHigh - 1), Style = _styles[picked && !done ? "picked-" + BookStyle : done ? "clear" : "row"],
            Action = done ? "" : _press, Argument = done ? "" : "pick:" + u.Id,
        });
        Picture(sheet, "icon-" + u.Id, $"icon-{u.Id}.png", Right, top + 6, 56, 56, done ? 0.6f : 1);
        Text(sheet, u.Name, Face.Roman, 23, Right + 76, top + RowFirst, done ? Gone : Ink);
        Text(sheet, u.Line, Face.Italic, 17, Right + 76, top + RowFirst + Ruled, done ? Gone : Faint);
        if (done || working) Text(sheet, done ? "paid" : "at work", Face.Hand, 23, Right + PageWide, top + RowFirst, Red, fromRight: true);
        else Text(sheet, Cats(u.Price), Face.Roman, 24, Right + PageWide, top + RowFirst, Ink, fromRight: true);
        Line(sheet, Right, top + RowHigh - 2, PageWide, 1, "thin");
    }

    #endregion

    #region Drawing

    /// <summary>
    /// The nodes of the page and its scale: everything is given in the sheet's own measure.
    /// </summary>
    sealed class Sheet(List<UiNode> nodes, float scale)
    {
        public List<UiNode> Nodes { get; } = nodes;
        public float Scale { get; } = scale;
        public void Add(UiNode node) => Nodes.Add(node);
        public UiPlacement At(float x, float y, float width, float height) => new(width * Scale, height * Scale, x * Scale, y * Scale);
    }

    static Vector4 Colour(uint rgb, float alpha = 1) => new((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, alpha);

    static string Cats(long cats) => LedgerView.Number(cats) + " c.";

    void Text(Sheet sheet, string text, Face face, float size, float x, float baseline, Vector4 colour, bool fromRight = false)
    {
        text = _look.Say(text);
        float s = sheet.Scale;
        if (fromRight) x -= _letters.Width(text, face, size);
        _letters.Write(sheet.Nodes, $"t{_line++}", text, face, size * s, x * s, baseline * s, colour);
    }

    void Line(Sheet sheet, float x, float y, float width, float thick, string style = "line") => sheet.Add(new UiNode($"line{_line++}")
    {
        Placement = new(width * sheet.Scale, Math.Max(1, thick * sheet.Scale), x * sheet.Scale, y * sheet.Scale), Style = _styles[style], Pickable = false,
    });

    void Picture(Sheet sheet, string id, string file, float x, float y, float width, float height, float opacity = 1) => sheet.Add(new UiNode(id, UiNodeKind.Image)
    {
        Placement = sheet.At(x, y, width, height), Image = Path.Combine(art, _book, file), Opacity = opacity,
    });

    void Button(Sheet sheet, string argument, string caption, float x, float y, bool enabled, bool fromRight = false)
    {
        float width = _letters.Width(caption, Face.Roman, 21) + 44;
        if (fromRight) x -= width;
        sheet.Add(new UiNode("button-" + argument.Replace(':', '-'), UiNodeKind.Button)
        {
            Placement = sheet.At(x, y, width, 45), Style = _styles["button" + _look.Style], Action = _press, Argument = argument, Enabled = enabled,
        });
        Text(sheet, caption, Face.Roman, 21, x + 22, y + 30, enabled ? Cream : Colour(0xead9b4, 0.6f));
    }

    #endregion
}

/// <summary>
/// What the ledger can ask the bar for.
/// </summary>
public enum LedgerAsk
{
    Buy,
    House,
    Rush,
    Hire,
    HireBouncer,
    EmptyTill,
}
