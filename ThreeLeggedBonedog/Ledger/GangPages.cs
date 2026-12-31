using ThreeLeggedBonedog.Bar;

namespace ThreeLeggedBonedog.Ledger;

/// <summary>
/// A gang's page in the ledger.
/// </summary>
public sealed record GangPage(string Name, string Standing, string About, string Wants, string Last, bool Trouble);

/// <summary>
/// What the swamp's ledger says of the gangs. Who they are is the game's own: its people's words on them and the wiki's pages (docs/swamp-bar.md).
/// </summary>
static class GangPages
{
    static readonly (Gang Gang, string Name, string About, string Wants)[] Gangs =
    [
        (Gang.Hounds, "The Hounds", "The top dogs. They grow most of the hemp there is, make hashish of it, which all three nations ban. Big Grim runs them from Shark. "
            + "Some say she is mad, and it got them to the top all the same. Rot is theirs, so they are your neighbours.", "A drink, a favour, and for you to remember whose swamp it is."),
        (Gang.Blackshifters, "The Blackshifters", "Hivers without a hive. They run the casinos in Shark and Mud Town, and lend cats to anyone who loses in them. Big Darkbrow sees that it is paid back. "
            + "Plenty of people call their games crooked. They say it on the way out.", "A card table with a dealer at it, and you looking the other way."),
        (Gang.Grayflayers, "The Grayflayers", "Raids, heists and quiet jobs, for people who pay well. They keep to themselves, and are said to steal only from the bad. "
            + "Big Gray leads them from a village of their own, and their smugglers turn up wherever nobody asks questions.", "Somewhere nobody looks."),
        (Gang.StoneRats, "The Stone Rats", "Thugs, with a protection racket. They beat cats out of honest businesses, and yours will do. Big Al leads them. "
            + "They won't touch what belongs to the Hounds, which is the cleverest thing about them.", "Your cats."),
        (Gang.Twinblades, "The Twinblades", "Scorchlanders out of Mud Town, and the smallest of the five. They kidnap people for ransom. When nobody pays, they take the organs instead. "
            + "Big Fang leads them. Count your guests at closing time.", "Your guests."),
    ];

    public static IReadOnlyList<GangPage> Of(FavourBook book) => [.. Gangs.Select(g => new GangPage(g.Name, g.Gang > Gang.Grayflayers && book.Standing(g.Gang) == 0 ? "Nobody's friends" : Word(book.Standing(g.Gang)),
        g.About, g.Wants, book.Last(g.Gang), g.Gang > Gang.Grayflayers))];

    internal static string Word(int standing) => standing switch
    {
        <= -4 => "They spit when they say your name",
        <= -2 => "They have it in for you",
        -1 => "They are not impressed",
        0 => "They don't know you",
        1 or 2 => "They know your name",
        3 or 4 => "They like it here",
        _ => "They call you a friend",
    };

    /// <summary>
    /// The line on the favour under way; "" for none.
    /// </summary>
    public static string Under(FavourBook book) => book.Now switch
    {
        Errand.Parcel => "A Grayflayer is here for a quiet word.",
        Errand.Table => "Hounds, and they look thirsty.",
        Errand.Cards => "A Blackshifter has an offer.",
        Errand.Game => "The Blackshifters have the card table.",
        Errand.Sore => "Somebody lost at cards, and wants a word.",
        Errand.Hide => "A drifter needs somewhere to sit.",
        Errand.Hidden or Errand.Dawn => "Somebody at your tables would rather not be found.",
        Errand.Hunt => "The Twinblades are counting your guests.",
        Errand.Dues => "Two Stone Rats want protection money.",
        Errand.Lean => "Two Stone Rats are standing about. Nobody pays.",
        Errand.Seek => "A Hound is asking after a parcel.",
        Errand.Collect or Errand.Empty => "A Grayflayer is back for a parcel.",
        Errand.Feast => "The Hounds are drinking for nothing.",
        Errand.Held when book.Spot >= 0 => $"A parcel, {Places[book.Spot]}. It gets fetched.",
        Errand.Held => "A Grayflayer will be back for a parcel.",
        _ => "",
    };

    /// <summary>
    /// The hiding places, in the order of <see cref="BarShape.Hides"/>.
    /// </summary>
    internal static readonly string[] Places = ["behind the counter", "in the far corner", "by the door"];
}
