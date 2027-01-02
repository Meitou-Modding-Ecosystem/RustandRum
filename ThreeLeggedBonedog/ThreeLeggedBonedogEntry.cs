using GutenStructure.WhatsNew;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;
using ThreeLeggedBonedog.Bar;
using ThreeLeggedBonedog.Ledger;

namespace ThreeLeggedBonedog;

/// <summary>
/// The mod's entry, named by "entry" in meitou.json: registers what the mod adds (engine docs/modding.md "Registration surface").
/// </summary>
public sealed class ThreeLeggedBonedogEntry : IMod, IModDataPhase
{
    /// <summary>
    /// The mod's manifest id.
    /// </summary>
    public const string Id = "threeleggedbonedog.mod";

    /// <summary>
    /// The ground kept clear round the bar for what the ledger puts outside.
    /// </summary>
    const float Yard = 320;

    readonly BarSystem?[] _bars = new BarSystem?[BarPlace.All.Count];

    IEnumerable<BarSystem> Bars => _bars.OfType<BarSystem>();

    public void EditData(ModDataContext context) => BarRecords.Edit(context);

    public void Initialize(ModContext context)
    {
        var settings = new ThreeLeggedBonedogSettings();
        WhatsNewWindow.Add(context, context.AddSettings(settings));

        var ledger = new LedgerWindow(Path.Combine(context.Folder, "items", "ledger"));
        bool wrestles = false;
        for (int i = 0; i < BarPlace.All.Count; i++)
        {
            int number = i;
            var place = BarPlace.All[i];
            context.AddSystem(place.System, c =>
            {
                // A new world: the last one's books are no longer true.
                ledger.Close();
                ledger.BookOf(place.Key).View = null;
                // By now every mod is loaded, whatever their order.
                if (number == 0) wrestles = Minigames.Host(BarRecords.Wrestler, context.Log);
                return _bars[number] = new BarSystem(ledger, context.Log, c.Data, c.Find<ConstructionSystem>(), c.Find<PopulationSystem>(), c.Find<ProductionSystem>(), context.Enqueue, place, context.Maps) { Wrestles = wrestles, Times = () => settings.Takings };
            }, SystemAnchor.End);
        }

        context.AddUi(ledger);
        context.AddFrame(_ => DrawBoards(context));
        // Tick 0 is long run, so an order applies at the next tick.
        void Order(BarOrder order, string upgrade, string bar) => context.Enqueue(new BarCommand(order, upgrade, bar) { Tick = 0 });
        context.AddUi(new BarPanel(() => Bars, (order, bar) => Order(order, "", bar), (who, bar) => context.Enqueue(new ReadLedger(who, bar) { Tick = 0 })));
        context.AddDialogueCondition(BarRecords.ForSale, check => check.Matches(BarSystem.Of(check.World, check.Speaker)?.ForSale == true));
        context.AddDialogueCondition(BarRecords.Pouring, check => check.Matches(BarSystem.Of(check.World, check.Speaker)?.Pouring == true));
        context.AddDialogueCondition(BarRecords.Wrestles, check => check.Matches(BarSystem.Of(check.World, check.Speaker)?.Wrestles == true));
        context.AddDialogueCondition(BarRecords.HouseUp, check => check.Matches(BarSystem.Of(check.World, check.Speaker)?.HouseUp == true));
        context.AddDialogueCondition(BarRecords.Guarded, check => check.Matches(BarSystem.Of(check.World, check.Speaker)?.Guarded == true));
        context.AddDialogueCondition(BarRecords.Unguarded, check => check.Matches(BarSystem.Of(check.World, check.Speaker)?.Unguarded == true));
        context.AddDialogueCondition(BarRecords.Replaced, check => check.Matches(BarSystem.Of(check.World, check.Speaker)?.Replaced == true));
        context.AddDialogueCondition(BarRecords.Errand, check => check.Compare(BarSystem.Of(check.World, check.Speaker)?.ErrandNow ?? 0));
        context.AddDialogueCondition(BarRecords.Known, check => check.Matches(BarSystem.Of(check.World, check.Speaker)?.Known == true));
        context.AddDialogueCondition(BarRecords.Minded, check => check.Matches(BarSystem.Of(check.World, check.Speaker)?.Minded(check.World) == true));
        context.AddDialogueEffect(BarRecords.Told, act => BarSystem.Of(act.World, act.Speaker)?.Tell(act.World, act.Effect.Value));
        context.AddDialogueEffect(BarRecords.Sold, act => BarSystem.Of(act.World, act.Speaker)?.Sell(act.World));
        context.AddPlacementRule(new PlacementRule { Refuse = Refuse });
        AddTestRows(context, ledger, Order);
        context.Log("loaded");
    }

    /// <summary>
    /// The boards on the tracks to a bar: the swamp's own, and only to look at, so that nobody trips over them and no save holds them.
    /// </summary>
    void DrawBoards(ModContext context)
    {
        foreach (var bar in Bars)
        {
            if (bar.Site?.Boards is not { } boards) continue;

            for (int i = 0; i < boards.Count; i++) context.Meshes.DrawBuilding($"board-{bar.Place.Key}-{i}", BarRecords.Walkboard, boards[i]);
        }
    }

    /// <summary>
    /// Only its ledger decorates a bar.
    /// </summary>
    string? Refuse(PlacementAsk ask)
    {
        foreach (var system in Bars)
        {
            if (system.Sign is not { } bar) continue;
            if (ask.Parent is { Length: > 0 } on && (on == bar.Site || on == bar.Bunk || on == bar.Tower)) return "The bar is furnished from its ledger";

            var away = ask.Position - bar.At;
            if (ask.Parent is null && away.X * away.X + away.Z * away.Z < Yard * Yard) return "Too close to the bar";
        }

        return null;
    }

    /// <summary>
    /// The F10 rows the bar is tested with.
    /// </summary>
    static void AddTestRows(ModContext context, LedgerWindow ledger, Action<BarOrder, string, string> order)
    {
        void Order(BarOrder what, string upgrade = "") => order(what, upgrade, ledger.Bar);

        ledger.Ask = (ask, upgrade) => Order(ask switch
        {
            LedgerAsk.Buy => BarOrder.Buy,
            LedgerAsk.House => BarOrder.House,
            LedgerAsk.Rush => BarOrder.Rush,
            LedgerAsk.Hire => BarOrder.Hire,
            LedgerAsk.HireBouncer => BarOrder.HireBouncer,
            _ => BarOrder.EmptyTill,
        }, upgrade);
        context.AddDebugCommand("The Three-Legged Bonedog: open the ledger", _ =>
        {
            if (ledger.View is not { Stage: BarStage.Dive or BarStage.House }) return "The bar isn't open yet: use the row that opens the Dive";
            ledger.Open();
            return "Opened";
        });
        context.AddDebugCommand("The Three-Legged Bonedog: open the Dive, free", _ => { Order(BarOrder.OpenDive); return "Asked"; });
        context.AddDebugCommand("The Three-Legged Bonedog: finish the work now, free", _ => { Order(BarOrder.Finish); return "Asked"; });
        context.AddDebugCommand("The Three-Legged Bonedog: renown enough for the House", _ => { Order(BarOrder.Renown); return "Asked"; });
        context.AddDebugCommand("The Three-Legged Bonedog: give 100,000 cats", _ => { Order(BarOrder.Cats); return "Asked"; });
        context.AddDebugCommand("The Three-Legged Bonedog: the bouncer now, free", _ => { Order(BarOrder.BouncerNow); return "Asked"; });
        if (BarPlace.All.Count > 1)
            context.AddDebugCommand("The Three-Legged Bonedog: these rows and the ledger for the next bar", _ =>
            {
                int now = BarPlace.All.ToList().FindIndex(b => b.Key == ledger.Bar);
                var next = BarPlace.All[(now + 1) % BarPlace.All.Count];
                ledger.Turn(next.Key);
                return next.Name;
            });
        if (BarPlace.All.Count > 1) context.AddDebugCommand("The Three-Legged Bonedog: the gangs' next visitor now", _ => { Order(BarOrder.Favour); return "Asked"; });
    }
}
