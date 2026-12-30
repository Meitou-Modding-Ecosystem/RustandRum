namespace ThreeLeggedBonedog.Ledger;

/// <summary>
/// The ledger's words in the swamp, where the Dive is the Bar, the House is the Inn and there is a deck in place of a roof.
/// </summary>
static class SwampWords
{
    static readonly Dictionary<string, string> Lines = new(StringComparer.Ordinal)
    {
        ["Roof"] = "Deck",
        ["The roof"] = "The deck",
        ["Up the second flight of stairs. Mind the edge."] = "All the way round. Mind the gaps.",
        ["The shack comes down and something better goes up."] = "The roof comes off and goes back on a floor higher.",
        ["In red: the canopy"] = "In red: the terrace",
        ["Canopy"] = "Terrace",
        ["Shade, and more seats. Once the House stands, mercenaries like to drink here."] = "Tables under the sheet. Once the Inn stands, mercenaries like to drink here.",
        ["She sat for it. She could hardly do much else."] = "It sat very still for it. It had drowned.",
        ["A crossbow over the door"] = "A crossbow by the steps",
        ["In red: a crossbow over the door"] = "In red: a crossbow by the steps",
        ["Two of them, and all that rock to look at"] = "Two of them, and all that mud to look at",
    };

    /// <summary>
    /// <paramref name="text"/> of the Hub's ledger as the swamp's has it.
    /// </summary>
    public static string Of(string text) => Lines.TryGetValue(text, out string? line) ? line
        : text.Replace("House", "Inn", StringComparison.Ordinal).Replace("Dive", "Bar", StringComparison.Ordinal);
}
