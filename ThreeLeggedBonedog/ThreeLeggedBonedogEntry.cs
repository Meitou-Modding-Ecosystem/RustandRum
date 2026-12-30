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

    BarSystem? _bar;

    public void EditData(ModDataContext context) => BarRecords.Edit(context);

    public void Initialize(ModContext context)
    {
        var settings = new ThreeLeggedBonedogSettings();
        WhatsNewWindow.Add(context, context.AddSettings(settings));

        var ledger = new LedgerWindow(Path.Combine(context.Folder, "items", "ledger"));
        context.AddSystem("bar", c =>
        {
            // A new world: the last one's books are no longer true.
            ledger.Close();
            ledger.View = null;
            // By now every mod is loaded, whatever their order.
            bool wrestles = Minigames.Host(BarRecords.Wrestler, context.Log);
            return _bar = new BarSystem(ledger, context.Log, c.Data, c.Find<ConstructionSystem>(), c.Find<PopulationSystem>(), c.Find<ProductionSystem>(), context.Enqueue) { Wrestles = wrestles, Times = () => settings.Takings };
        }, SystemAnchor.End);
        context.AddUi(ledger);
        // Tick 0 is long run, so an order applies at the next tick.
        void Order(BarOrder order, string upgrade = "") => context.Enqueue(new BarCommand(order, upgrade) { Tick = 0 });
        context.AddUi(new BarPanel(ledger, () => _bar?.Sign, order => Order(order), who => context.Enqueue(new ReadLedger(who) { Tick = 0 })));
        context.AddDialogueCondition(BarRecords.ForSale, check => check.Matches(check.World.SystemOf<BarSystem>()?.ForSale == true));
        context.AddDialogueCondition(BarRecords.Pouring, check => check.Matches(check.World.SystemOf<BarSystem>()?.Pouring == true));
        context.AddDialogueCondition(BarRecords.Wrestles, check => check.Matches(check.World.SystemOf<BarSystem>()?.Wrestles == true));
        context.AddDialogueCondition(BarRecords.HouseUp, check => check.Matches(check.World.SystemOf<BarSystem>()?.HouseUp == true));
        context.AddDialogueCondition(BarRecords.Guarded, check => check.Matches(check.World.SystemOf<BarSystem>()?.Guarded == true));
        context.AddDialogueCondition(BarRecords.Unguarded, check => check.Matches(check.World.SystemOf<BarSystem>()?.Unguarded == true));
        context.AddDialogueCondition(BarRecords.Replaced, check => check.Matches(check.World.SystemOf<BarSystem>()?.Replaced == true));
        context.AddDialogueEffect(BarRecords.Sold, act => act.World.SystemOf<BarSystem>()?.Sell(act.World));
        context.AddPlacementRule(new PlacementRule { Refuse = Refuse });
        AddTestRows(context, ledger, Order);
        context.Log("loaded");
    }

    /// <summary>
    /// Only the ledger decorates the bar.
    /// </summary>
    string? Refuse(PlacementAsk ask)
    {
        if (_bar?.Sign is not { } bar) return null;
        if (ask.Parent == bar.Site) return "The bar is furnished from its ledger";

        var away = ask.Position - bar.At;
        return ask.Parent is null && away.X * away.X + away.Z * away.Z < Yard * Yard ? "Too close to the bar" : null;
    }

    /// <summary>
    /// The F10 rows the bar is tested with.
    /// </summary>
    static void AddTestRows(ModContext context, LedgerWindow ledger, Action<BarOrder, string> order)
    {
        void Order(BarOrder what, string upgrade = "") => order(what, upgrade);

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
    }
}
