using System.Numerics;
using Meitou.Game.Ui;
using Meitou.Simulation;
using ThreeLeggedBonedog.Ledger;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// The bars' lines in each one's building's panel: the note on the door, the repairs, the ledger; and the ledger's row in the right-click menu.
/// </summary>
sealed class BarPanel(Func<IEnumerable<BarSystem>> bars, Action<BarOrder, string> ask, Action<IReadOnlyList<CharacterId>, string> read) : IUiExtension
{
    public string Id => "three-legged-bonedog-panel";

    public void Register(UiRegistration registration)
    {
        registration.AddBuildingActions(context =>
        {
            if (At(context.Building.SiteId) is not { Sign: { } sign, View: { } view, Place.Key: var key }) return [];

            return Lines(view, sign.NoteUp).Select(l => new UiBuildingAction(l.Caption, l.Tip, () =>
            {
                if (l.Order is { } order) ask(order, key);
                else read([], key);
            }) { Priority = 10 });
        });
        registration.AddMenuVerbs(context => At(context.Target.Id) is { View.Stage: BarStage.Dive or BarStage.House, Place.Key: var key }
            ? [new UiMenuVerb(Read, () => read(context.Selected, key))] : []);
        // As the game marks a Lone Shack; from the start, for the bar is easily missed behind its hill.
        // Only on the closest zoom: further out it would cover the town.
        registration.AddMapMarkers(_ =>
        {
            var markers = new List<UiMapMarker>();
            foreach (var bar in bars())
                if (bar is { Sign: { } sign, View: { } view })
                    markers.Add(new(new(sign.At.X, sign.At.Z), "SmallPlace", view.Stage == BarStage.ForSale ? NoOnes : Yours, view.Stage is BarStage.Dive or BarStage.House ? bar.Place.Name : "Wrecked Bar", FromLevel: 2));
            return markers;
        });
    }

    BarSystem? At(string? site) => bars().FirstOrDefault(b => b.Sign?.Has(site) == true);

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
