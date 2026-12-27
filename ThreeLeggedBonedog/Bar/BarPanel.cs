using System.Numerics;
using Meitou.Game.Ui;
using Meitou.Simulation;
using ThreeLeggedBonedog.Ledger;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// The bar's lines in its building's panel: the note on the door, the repairs, the ledger; and the ledger's row in the right-click menu.
/// </summary>
sealed class BarPanel(LedgerWindow ledger, Func<BarSign?> sign, Action<BarOrder> ask, Action<IReadOnlyList<CharacterId>> read) : IUiExtension
{
    public string Id => "three-legged-bonedog-panel";

    public void Register(UiRegistration registration)
    {
        registration.AddBuildingActions(context =>
        {
            if (sign() is not { } bar || !bar.Has(context.Building.SiteId) || ledger.View is not { } view) return [];

            return Lines(view, bar.NoteUp).Select(l => new UiBuildingAction(l.Caption, l.Tip, () =>
            {
                if (l.Order is { } order) ask(order);
                else read([]);
            }) { Priority = 10 });
        });
        registration.AddMenuVerbs(context => sign() is { } bar && bar.Has(context.Target.Id) && ledger.View is { Stage: BarStage.Dive or BarStage.House }
            ? [new UiMenuVerb(Read, () => read(context.Selected))] : []);
        // As the game marks a Lone Shack; from the start, for the bar is easily missed behind its hill.
        // Only on the closest zoom: further out it would cover The Hub.
        registration.AddMapMarkers(_ => sign() is { } bar && ledger.View is { } view
            ? [new UiMapMarker(new(bar.At.X, bar.At.Z), "SmallPlace", view.Stage == BarStage.ForSale ? NoOnes : Yours, view.Stage is BarStage.Dive or BarStage.House ? "The Three-Legged Bonedog" : "Wrecked Bar", FromLevel: 2)] : []);
    }

    const string Read = "Read the ledger";

    /// <summary>
    /// The game's own tints for a neutral place and one of the player's.
    /// </summary>
    static readonly Vector4 NoOnes = new(.875f, .875f, .875f, 1), Yours = new(.553f, .804f, 1, 1);

    /// <summary>
    /// The lines for the bar as it is; one without an order sends somebody to the ledger, once there is one.
    /// </summary>
    internal static IEnumerable<(string Caption, string Tip, BarOrder? Order)> Lines(LedgerView view, bool noteUp) => view.Stage switch
    {
        BarStage.ForSale when noteUp => [($"Buy the bar ({BarState.WreckPrice:N0} cats)", "The note on the door still names the price.", BarOrder.Wreck)],
        BarStage.ForSale => [],
        BarStage.Wreck when view.Work.Length == 0 => [($"Repair the bar ({BarState.DivePrice:N0} cats)", "The bar is up and open a day later. Nobody has to help.", BarOrder.Dive)],
        BarStage.Wreck =>
        [
            ($"Opens in {view.Wait}", "The repairs go on by themselves, day and night.", null),
            ($"Finish it now ({view.RushPrice:N0} cats)", "The full price again, and the bar opens at once.", BarOrder.Rush),
        ],
        _ => [(Read, "Sends whoever is nearest to the counter. The till is in it, and what the place could do with.", null)],
    };
}
