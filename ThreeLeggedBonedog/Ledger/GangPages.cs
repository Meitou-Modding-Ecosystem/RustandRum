using ThreeLeggedBonedog.Bar;

namespace ThreeLeggedBonedog.Ledger;

/// <summary>
/// A gang's page in the ledger.
/// </summary>
public sealed record GangPage(string Name, string Standing, string About, string Wants, string Last, bool Trouble);

/// <summary>
/// A favour the player has agreed to, as another mod's list of jobs shows it.
/// </summary>
public sealed record GangJob(string Title, string Giver, string Objective, string Reward);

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
        Errand.Bale => "Two Stone Rats are asking about a bed.",
        Errand.Dozing => "One of them is asleep in bed one.",
        Errand.Who => "A Hound is missing a bale.",
        Errand.Up => "One of them slept here, and is up.",
        Errand.Mattress => "A Grayflayer is asking about the beds.",
        Errand.Stuffed or Errand.Found => "There's a crate under bed one. It gets fetched.",
        Errand.Fetch => "A Grayflayer is back for a crate.",
        Errand.Credit => "A drifter wants a bed, and to pay later.",
        Errand.Abed => "Bed one pays in the morning.",
        Errand.Slips => "Bed one is not paying in the morning.",
        Errand.Away => "Bed one left early. Somebody will ask.",
        Errand.Debt => "A Blackshifter is looking for somebody.",
        Errand.Seek => "A Hound is asking after a parcel.",
        Errand.Collect or Errand.Empty => "A Grayflayer is back for a parcel.",
        Errand.Feast => "The Hounds are drinking for nothing.",
        Errand.Held when book.Spot >= 0 => $"A parcel, {Places[book.Spot]}. It gets fetched.",
        Errand.Held => "A Grayflayer will be back for a parcel.",
        _ => "",
    };

    /// <summary>
    /// The favour under way as a job, once the player has said yes to it or has it on their hands; null for none.
    /// </summary>
    public static GangJob? Job(FavourBook book) => book.Now switch
    {
        Errand.Held or Errand.Seek or Errand.Collect or Errand.Empty => new("A parcel for the Grayflayers", "The Grayflayers",
            book.Spot < 0 ? "They will be back for it, and you haven't got it."
            : book.Now == Errand.Collect ? "They are here for it. Give it back."
            : book.Sought ? $"It is {Places[book.Spot]}. Keep it there until they come back for it."
            : $"It is {Places[book.Spot]}. Keep it there for two days. The Hounds may come asking.", book.Spot < 0 ? "" : $"{FavourBook.ParcelPay:N0} cats"),
        Errand.Feast => new("Drinks for the Hounds", "The Hounds", "Let them drink. Nobody else pays today either.", "The Hounds' good opinion"),
        Errand.Game => new("A friendly game of cards", "The Blackshifters", "Let them play, and look the other way.", "A cut of every round"),
        Errand.Sore => new("A friendly game of cards", "The Blackshifters", "Somebody lost, and wants a word with you.", ""),
        Errand.Hidden or Errand.Hunt => new("Somebody at your tables", "a drifter", book.Sought && book.Now == Errand.Hidden ? "The Twinblades have been. Let them sit until morning."
            : "Let them sit with the others until morning. The Twinblades come at night.", "Whatever they have on them"),
        Errand.Dawn => new("Somebody at your tables", "a drifter", "It is morning, and they want to thank you.", "Whatever they have on them"),
        Errand.Stuffed or Errand.Found or Errand.Fetch => new("Under the mattress", "The Grayflayers",
            book.Now == Errand.Fetch ? "They are here for the crate. Give it back."
            : book.Now == Errand.Found ? "Somebody found the crate in their bed, and wants a word."
            : book.Mentioned ? "It is under bed one. Keep it there until they come back for it."
            : "It is under bed one. Keep it there overnight, whoever sleeps on it.", $"{FavourBook.CratePay:N0} cats"),
        Errand.Dozing or Errand.Who or Errand.Up => new("Somebody's sleeping it off", "The Stone Rats",
            book.Now == Errand.Who ? "A Hound is asking who is in bed one."
            : book.Now == Errand.Up ? "He is up. Have a word before he goes."
            : book.Mentioned ? "He gets up in the morning."
            : "He has bed one for two nights. Fill the others, in case somebody looks.", $"{FavourBook.LieDown:N0} cats"),
        Errand.Abed or Errand.Slips => new("Gone by morning", "a drifter", book.Now == Errand.Slips ? "They are leaving, by the bunkhouse steps. Have a word before the boots are on."
            : "Bed one pays in the morning. See that it is still there.", "The price of a bed"),
        Errand.Away or Errand.Debt => new("Gone by morning", "a drifter", book.Now == Errand.Debt ? "A Blackshifter wants to know which way they went." : "Bed one left early. Somebody will be asking.", ""),
        Errand.Lean => new("Two Stone Rats", "The Stone Rats", $"Pay them {FavourBook.Dues:N0} cats, find somebody they are afraid of, or wait until they get bored. Nobody pays for a drink next to them.", ""),
        _ => null,
    };

    /// <summary>
    /// The hiding places, in the order of <see cref="BarShape.Hides"/>.
    /// </summary>
    internal static readonly string[] Places = ["behind the counter", "in the far corner", "by the door"];
}
