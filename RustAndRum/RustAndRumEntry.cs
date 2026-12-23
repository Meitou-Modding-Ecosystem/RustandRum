using GutenStructure.WhatsNew;
using Meitou.Modding;

namespace RustAndRum;

/// <summary>
/// The mod's entry, named by "entry" in meitou.json: registers what the mod adds (engine docs/modding.md "Registration surface").
/// </summary>
public sealed class RustAndRumEntry : IMod
{
    /// <summary>
    /// The mod's manifest id.
    /// </summary>
    public const string Id = "rustandrum.mod";

    public void Initialize(ModContext context)
    {
        WhatsNewWindow.Add(context, context.AddSettings(new RustAndRumSettings()));
        context.Log("loaded");
    }
}
