using Meitou.Modding;
using ThreeLeggedBonedog.Bar;

namespace ThreeLeggedBonedog;

/// <summary>
/// The mod's settings, shown under its row on the Settings screen's Mods page. Add the player's settings here; keep the hidden
/// <see cref="SeenVersion"/> of the What's new window (GutenStructure docs/whats-new.md).
/// </summary>
public sealed class ThreeLeggedBonedogSettings
{
    /// <summary>
    /// How many times its usual takings the bar makes, for those who want a business of it.
    /// </summary>
    [Setting("Takings (times)", Hint = "How much the bar earns. At 1 it takes a very long time to earn back what you put into it. At 5 the Dive makes about 500 cats a day and the House 2,000.",
        Min = 1, Max = BarState.MostTimes, Step = 1)]
    public int Takings { get; set; } = 1;

    /// <summary>
    /// The mod version whose What's new window the player closed ("" for none). Never shown in the menu.
    /// </summary>
    [Setting("What's new seen at", VisibleWhen = nameof(HideSeenVersion))]
    public string SeenVersion { get; set; } = "";

    /// <summary>
    /// Always false: hides <see cref="SeenVersion"/> from the settings page.
    /// </summary>
    public bool HideSeenVersion => false;
}
