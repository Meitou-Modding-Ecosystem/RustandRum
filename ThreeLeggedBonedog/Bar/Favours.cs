namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// The gangs of the swamp. The first three can be pleased.
/// </summary>
enum Gang
{
    Hounds,
    Blackshifters,
    Grayflayers,
    StoneRats,
    Twinblades,
}

/// <summary>
/// What a gang's visitor is there for. The numbers are what the talk asks for (<see cref="BarRecords.Errand"/>), and in saves.
/// </summary>
enum Errand
{
    None = 0,

    /// <summary>
    /// A Grayflayer has a parcel to hide.
    /// </summary>
    Parcel = 1,

    /// <summary>
    /// A Hound is looking for it.
    /// </summary>
    Seek = 2,

    /// <summary>
    /// A Grayflayer is back for it, and it is there, or it isn't.
    /// </summary>
    Collect = 3,
    Empty = 4,

    /// <summary>
    /// Hounds want to drink for nothing, and do.
    /// </summary>
    Table = 5,
    Feast = 6,

    /// <summary>
    /// Whoever it was has had an answer and is on the way out.
    /// </summary>
    Going = 7,

    /// <summary>
    /// The parcel is hidden, or was handed over, and nobody is here about it.
    /// </summary>
    Held = 8,

    /// <summary>
    /// A Blackshifter wants the card table for a night, the game is on, and somebody has lost at it.
    /// </summary>
    Cards = 9,
    Game = 10,
    Sore = 11,

    /// <summary>
    /// A drifter wants somewhere to sit where the Twinblades won't look, sits there, is looked for, and says thank you in the morning.
    /// </summary>
    Hide = 12,
    Hidden = 13,
    Hunt = 14,
    Dawn = 15,

    /// <summary>
    /// The Stone Rats want protection money, and stand about until they get it.
    /// </summary>
    Dues = 16,
    Lean = 17,

    /// <summary>
    /// A Grayflayer has a crate for under a bed, it is there and somebody sleeps on it, who has found it, and the Grayflayer is back for it.
    /// </summary>
    Mattress = 18,
    Stuffed = 19,
    Found = 20,
    Fetch = 21,

    /// <summary>
    /// A drifter wants a bed and to pay in the morning, sleeps in it, creeps out before then, is gone, and a Blackshifter asks where to.
    /// </summary>
    Credit = 22,
    Abed = 23,
    Slips = 24,
    Away = 25,
    Debt = 26,

    /// <summary>
    /// Two Stone Rats want one of theirs put to bed, he sleeps there for two nights, a Hound asks after a bale, and he is up again.
    /// </summary>
    Bale = 27,
    Dozing = 28,
    Who = 29,
    Up = 30,
}

/// <summary>
/// What the player tells a visitor. The numbers are the talk's (<see cref="BarRecords.Reply"/>).
/// </summary>
enum Reply
{
    No = 1,

    /// <summary>
    /// Where to put the parcel: the shape's hiding places in order.
    /// </summary>
    First = 2,
    Second = 3,
    Third = 4,
    HandOver = 5,
    Deny = 6,
    Take = 7,
    Yes = 8,

    /// <summary>
    /// What the loser at the card table is told.
    /// </summary>
    Refund = 9,
    Shrug = 10,
    Expel = 11,

    /// <summary>
    /// What the Twinblades are told besides <see cref="Deny"/>, and the drifter who would pay.
    /// </summary>
    Give = 12,
    Defy = 13,
    Keep = 14,

    /// <summary>
    /// What the Stone Rats are told: cats, no, the Hounds' name in good standing with them and without, and the bouncer's.
    /// </summary>
    Pay = 15,
    Refuse = 16,
    Grim = 17,
    Bluff = 18,
    Him = 19,

    /// <summary>
    /// What whoever found the crate in their bed is told: it's the pillow, breakfast is free, and they can have it.
    /// </summary>
    Pillow = 20,
    Hush = 21,
    Perk = 22,

    /// <summary>
    /// What the drifter with their boots in their hand is told, and the Blackshifter after them.
    /// </summary>
    Charge = 23,
    LetGo = 24,
    Tell = 25,
    Never = 26,
    Cover = 27,

    /// <summary>
    /// What the Hound after a bale is told, besides that there are only guests in there: which bed, or that the player pays for it.
    /// </summary>
    Point = 28,
    Square = 29,
}

/// <summary>
/// The favours the swamp's gangs ask of the bar, one at a time, and what they think of it. It never touches the game's own relations. No engine types.
/// </summary>
sealed class FavourBook
{
    public const int Most = 5, ParcelPay = 1_000, KeptRenown = 3, FeastRenown = 3, Places = 3, Rounds = 4, Cut = 150, Loss = 500, CrookedRenown = 2, Bounty = 1_500, SoldRenown = 3, Thanks = 300, SavedRenown = 3, Dues = 1_500,
        CratePay = 1_200, Breakfast = 200, Boot = 60, Tip = 400, Debt = 800, ToldRenown = 2,
        LieDown = 900, Pointed = 500, Bale = 1_000;

    /// <summary>
    /// How many others have to lie in the beds for a Hound not to tell which of them is the Stone Rat.
    /// </summary>
    public const int Lumps = 2;

    /// <summary>
    /// The game hours: an offer stands, a parcel is kept, the Hounds stay, they drink for nothing, between two favours, until another comes for one lost on the way, a night's cards, and the Stone Rats stand about.
    /// </summary>
    public const double Waits = 8, Keeps = 48, Stays = 8, Free = 24, Between = 24, Again = 6, Plays = 10, Leans = 6;

    /// <summary>
    /// The favours in the order they come round; the cards only once there is a table for them, the last three a bunkhouse. One seen through never comes back.
    /// </summary>
    static readonly Errand[] Round = [Errand.Parcel, Errand.Table, Errand.Cards, Errand.Hide, Errand.Dues, Errand.Mattress, Errand.Credit, Errand.Bale];

    readonly int[] _standing = new int[5];
    readonly string[] _last = ["", "", "", "", ""];

    public Errand Now { get; private set; }

    /// <summary>
    /// The number of the visitor, for their squad's tag, and which favour of the round is next.
    /// </summary>
    public int Visitor { get; private set; }
    public int Asked { get; private set; }

    /// <summary>
    /// The game hour the visitor gives up at, the next favour is due at (negative before the bar is open), and the seeker and the collector come at.
    /// </summary>
    public double Until { get; private set; }
    public double Next { get; private set; } = -1;
    public double SeekAt { get; private set; }
    public double CollectAt { get; private set; }

    /// <summary>
    /// Where the parcel is hidden, or -1; whether its owners came, and whether a guest has spoken of them.
    /// </summary>
    public int Spot { get; private set; } = -1;
    public bool Sought { get; private set; }
    public bool Mentioned { get; set; }

    /// <summary>
    /// The favours seen through, whichever gang was pleased with it: one refused, or cut short, is none. The bar needs some to grow.
    /// </summary>
    public int Done { get; private set; }

    /// <summary>
    /// The favours of the round seen through, a bit for each.
    /// </summary>
    int _finished;

    /// <summary>
    /// Whether <paramref name="errand"/> has been seen through, and so is never asked again.
    /// </summary>
    public bool Finished(Errand errand) => (_finished & 1 << Turn(errand)) != 0;

    /// <summary>
    /// The place in the round of the favour <paramref name="errand"/> is a part of.
    /// </summary>
    static int Turn(Errand errand) => Array.IndexOf(Round, errand switch
    {
        Errand.Feast => Errand.Table,
        Errand.Game or Errand.Sore => Errand.Cards,
        Errand.Hidden or Errand.Hunt or Errand.Dawn => Errand.Hide,
        Errand.Lean => Errand.Dues,
        Errand.Stuffed or Errand.Found or Errand.Fetch => Errand.Mattress,
        Errand.Abed or Errand.Slips or Errand.Away or Errand.Debt => Errand.Credit,
        Errand.Dozing or Errand.Who or Errand.Up => Errand.Bale,
        Errand.Seek or Errand.Held or Errand.Collect or Errand.Empty => Errand.Parcel,
        _ => errand,
    });

    /// <summary>
    /// The game hour until which nothing is paid at the bar.
    /// </summary>
    public double DryUntil { get; private set; } = double.MinValue;

    /// <summary>
    /// And since when.
    /// </summary>
    public double DryFrom { get; private set; } = double.MinValue;

    public int Standing(Gang gang) => _standing[(int)gang];
    public string Last(Gang gang) => _last[(int)gang];

    void Change(Gang gang, int by, string why)
    {
        _standing[(int)gang] = Math.Clamp(_standing[(int)gang] + by, -Most, Most);
        _last[(int)gang] = why;
    }

    /// <summary>
    /// What the next visitor would come for at game hour <paramref name="now"/>; null for nobody. Asked only while the player is there to see it.
    /// </summary>
    /// <param name="cards">Whether there is a card table with its dealer at it.</param>
    /// <param name="beds">Whether there is a bunkhouse to sleep in.</param>
    public Errand? Due(double now, bool cards = false, bool beds = false)
    {
        if (Now == Errand.Stuffed) return Mentioned && now >= CollectAt ? Errand.Fetch : null;
        if (Now == Errand.Away) return now >= CollectAt ? Errand.Debt : null;
        if (Now == Errand.Dozing)
            // By day the beds are empty and there is no lying to him. After three nights nobody waited up for, any hour will do.
            return Sought && !Mentioned && now >= SeekAt && (now % 24 < 5 || now > SeekAt + 72) ? Errand.Who : null;
        if (Now == Errand.Held)
            // However long the player was away, the owners look for it before it is fetched.
            return !Sought && Spot >= 0 ? now >= SeekAt ? Errand.Seek : null : now >= CollectAt ? Spot >= 0 ? Errand.Collect : Errand.Empty : null;
        if (Now == Errand.Hidden) return !Sought && now >= SeekAt && (Night(now) || now < SeekAt + 1) ? Errand.Hunt : null;
        if (Now != Errand.None) return null;
        if (Next < 0) Next = now + 6;
        if (now < Next) return null;
        for (int i = 0; i < Round.Length; i++)
            if (Round[(Asked + i) % Round.Length] is var next && !Finished(next) && (next != Errand.Cards || cards) && (next is not (Errand.Mattress or Errand.Bale) || beds)
                && (next != Errand.Credit || beds && now % 24 is >= 18 and < 23)) return next;
        return null;
    }

    /// <summary>
    /// The Twinblades come by night, and never when somebody sits down with them on their heels already.
    /// </summary>
    static bool Night(double now) => now % 24 is >= 22 or < 4;
    static double Following(double from, double hour) => from + (hour - from % 24 + 24) % 24;

    /// <summary>
    /// The visitor for <paramref name="errand"/> is on the way.
    /// </summary>
    public void Begin(Errand errand, double now)
    {
        if (Array.IndexOf(Round, errand) is >= 0 and var turn) Asked = turn + 1;
        if (errand == Errand.Hunt) (Sought, CollectAt) = (true, Following(now + 2, 6));
        if (errand == Errand.Seek) (Sought, CollectAt) = (true, Math.Max(CollectAt, now + 12));
        (Now, Until) = (errand, now + Waits);
        Visitor++;
    }

    /// <summary>
    /// What the visitor is told. Returns the cats they pay, or less than nothing for what they are paid; null for an answer to nothing they asked.
    /// </summary>
    public int? Answer(Reply reply, double now)
    {
        switch (Now, reply)
        {
            case (Errand.Parcel, Reply.No):
                Change(Gang.Grayflayers, -1, "You wouldn't hide their parcel.");
                Rest(now);
                return 0;
            case (Errand.Parcel, Reply.First or Reply.Second or Reply.Third):
                (Spot, Now, Sought, Mentioned, SeekAt, CollectAt) = (reply - Reply.First, Errand.Held, false, false, now + 20, now + Keeps);
                _last[(int)Gang.Grayflayers] = "Their parcel is in your bar.";
                return 0;
            case (Errand.Seek, Reply.HandOver):
                Change(Gang.Hounds, 2, "You gave them their parcel back.");
                Change(Gang.Grayflayers, -2, "You gave their parcel to the Hounds.");
                Count();
                (Spot, Now) = (-1, Errand.Held);
                return 0;
            case (Errand.Collect, Reply.Take):
                Change(Gang.Grayflayers, 2, "You kept their parcel for them.");
                Spot = -1;
                Kept(now);
                return ParcelPay;
            case (Errand.Table, Reply.No):
                Change(Gang.Hounds, -1, "You asked them to pay for a drink.");
                Rest(now);
                return 0;
            case (Errand.Table, Reply.Yes):
                (Now, Until, DryFrom, DryUntil) = (Errand.Feast, now + Stays, now, now + Free);
                _last[(int)Gang.Hounds] = "They are drinking your bar dry.";
                return 0;
            case (Errand.Cards, Reply.No):
                Change(Gang.Blackshifters, -1, "You wanted an honest game.");
                Rest(now);
                return 0;
            case (Errand.Cards, Reply.Yes):
                (Now, Until) = (Errand.Game, now + Plays);
                _last[(int)Gang.Blackshifters] = "They have your card table for the night.";
                return 0;
            case (Errand.Sore, Reply.Refund):
                Change(Gang.Blackshifters, 1, "They had a good night, and you paid for it.");
                _last[(int)Gang.Grayflayers] = "You gave one of them his cats back.";
                Kept(now);
                return -Loss;
            case (Errand.Sore, Reply.Shrug):
                Change(Gang.Blackshifters, 2, "They had a very good night at your table.");
                Change(Gang.Grayflayers, -1, "One of them was fleeced at your table.");
                Kept(now);
                return 0;
            case (Errand.Sore, Reply.Expel):
                Change(Gang.Blackshifters, -2, "You threw their man out.");
                Change(Gang.Grayflayers, 1, "You threw out the man who fleeced one of them.");
                Kept(now);
                return 0;
            case (Errand.Hide, Reply.No):
                Rest(now);
                return 0;
            case (Errand.Hide, Reply.Yes):
                (Now, Sought, SeekAt) = (Errand.Hidden, false, Night(now + 2) ? now + 2 : Following(now + 2, 23));
                return 0;
            case (Errand.Hunt, Reply.Give):
                Change(Gang.Twinblades, 2, "You sold them somebody at your tables.");
                Kept(now);
                return Bounty;
            case (Errand.Hunt, Reply.Defy):
                Change(Gang.Twinblades, -2, "You wouldn't let them take anyone from your bar.");
                Now = Errand.Hidden;
                return 0;
            case (Errand.Dawn, Reply.Take or Reply.Keep):
                Kept(now);
                return reply == Reply.Take ? Thanks : 0;
            case (Errand.Dues or Errand.Lean, Reply.Pay):
                Change(Gang.StoneRats, 2, "You paid. They think you are very clever.");
                Kept(now);
                return -Dues;
            case (Errand.Dues, Reply.Refuse or Reply.Bluff):
                Change(Gang.StoneRats, -1, reply == Reply.Refuse ? "You said no. They had to have it explained." : "You used Big Grim's name, and she doesn't know yours.");
                (Now, Until, DryFrom, DryUntil) = (Errand.Lean, now + Leans, now, now + Leans);
                return 0;
            case (Errand.Dues or Errand.Lean, Reply.Grim):
                _last[(int)Gang.StoneRats] = "They thought you were the Hounds'. They left quickly.";
                Kept(now);
                return 0;
            case (Errand.Dues or Errand.Lean, Reply.Him):
                Change(Gang.StoneRats, -1, "You have their Plank.");
                Kept(now);
                return 0;
            case (Errand.Mattress, Reply.No):
                Change(Gang.Grayflayers, -1, "You wouldn't put their crate under a bed.");
                Rest(now);
                return 0;
            case (Errand.Mattress, Reply.Yes):
                (Now, Sought, Mentioned, SeekAt) = (Errand.Stuffed, false, false, Following(now + 1, 21));
                _last[(int)Gang.Grayflayers] = "Their crate is under one of your beds.";
                return 0;
            case (Errand.Found, Reply.Pillow or Reply.Hush):
                (Now, Mentioned, CollectAt) = (Errand.Stuffed, true, now + Again);
                return reply == Reply.Hush ? -Breakfast : 0;
            case (Errand.Found, Reply.Perk):
                Change(Gang.Grayflayers, -2, "You gave their crate to somebody who slept on it.");
                Rest(now);
                return 0;
            case (Errand.Fetch, Reply.Take):
                Change(Gang.Grayflayers, 2, "You let somebody sleep on their crate, and said nothing.");
                Kept(now);
                return CratePay;
            case (Errand.Credit, Reply.No):
                Rest(now);
                return 0;
            case (Errand.Credit, Reply.Yes):
                (Now, CollectAt) = (Errand.Abed, Following(now + 2, 4));
                return 0;
            case (Errand.Slips, Reply.Charge or Reply.LetGo):
                Slipped(now);
                return reply == Reply.Charge ? Boot : 0;
            case (Errand.Debt, Reply.Tell):
                Change(Gang.Blackshifters, 2, "You told them which way somebody went.");
                Kept(now);
                return Tip;
            case (Errand.Debt, Reply.Never):
                Change(Gang.Blackshifters, -1, "Somebody slept in your bed, and you never saw them.");
                Kept(now);
                return 0;
            case (Errand.Debt, Reply.Cover):
                Change(Gang.Blackshifters, 1, "You paid what somebody else owed them.");
                Kept(now);
                return -Debt;
            case (Errand.Bale, Reply.No):
                Change(Gang.StoneRats, -1, "You had beds, and wouldn't lend them one.");
                Rest(now);
                return 0;
            case (Errand.Bale, Reply.Yes):
                (Now, Sought, Mentioned, SeekAt) = (Errand.Dozing, false, false, now + 0.3);
                _last[(int)Gang.StoneRats] = "One of them is asleep in your bunkhouse.";
                return 0;
            case (Errand.Who, Reply.Point):
                Change(Gang.Hounds, 2, "You told them which bed.");
                Change(Gang.StoneRats, -2, "You told the Hounds which bed.");
                Kept(now);
                return Pointed;
            case (Errand.Who, Reply.Square):
                Change(Gang.Hounds, 2, "You paid for a bale you never saw.");
                Undisturbed(now);
                return -Bale;
            case (Errand.Up, Reply.Take or Reply.Keep):
                Change(Gang.StoneRats, reply == Reply.Keep ? 3 : 2, "You put one of them to bed, and never said.");
                Kept(now);
                return reply == Reply.Keep ? 0 : LieDown;
            default:
                return null;
        }
    }

    /// <summary>
    /// Whether somebody is here for a bed: on the way to it, in it, or up again with something still to say.
    /// </summary>
    public bool Sleeps => Now is Errand.Found or Errand.Abed or Errand.Slips or Errand.Dozing or Errand.Who or Errand.Up || Now == Errand.Stuffed && !Mentioned;

    /// <summary>
    /// Whether the first bed is kept for them: from the evening they come, as others may still lie in it until then.
    /// </summary>
    public bool KeepsBed(double now) => Now is Errand.Abed or Errand.Dozing or Errand.Who || Now == Errand.Stuffed && !Mentioned && (Sought || now >= SeekAt - 3);

    /// <summary>
    /// Whether the crate is under the bed.
    /// </summary>
    public bool Crate => Now is Errand.Stuffed or Errand.Found or Errand.Fetch;

    /// <summary>
    /// Whoever rented the bed with the crate under it goes to sleep.
    /// </summary>
    public void TurnsIn(double now)
    {
        if (Now == Errand.Stuffed && !Sought) (Sought, CollectAt) = (true, Following(now + 2, 6));
        // The Hound comes on the second night, when everybody else is in bed too.
        else if (Now == Errand.Dozing && !Sought) (Sought, SeekAt) = (true, Following(now + 20, 0.5));
    }

    /// <summary>
    /// It is time to get up: to ask about a crate, or to be off before anybody asks for cats.
    /// </summary>
    public bool Wakes(double now)
    {
        if (!Sleeps || Now == Errand.Stuffed && !Sought || Now == Errand.Dozing && !Mentioned || Now is Errand.Found or Errand.Slips or Errand.Who or Errand.Up || now < CollectAt) return false;

        (Now, Until) = Now == Errand.Stuffed ? (Errand.Found, now + Waits) : Now == Errand.Dozing ? (Errand.Up, now + Waits) : (Errand.Slips, now + 1);
        return true;
    }

    /// <summary>
    /// The Hound is done, and the Stone Rat sleeps on until the morning.
    /// </summary>
    void Undisturbed(double now) => (Now, Mentioned, CollectAt) = (Errand.Dozing, true, Following(now + 2, 7));

    /// <summary>
    /// The Hound has been along the beds.
    /// </summary>
    /// <param name="others">How many others lie in them.</param>
    /// <returns>Whether he found his Stone Rat.</returns>
    public bool Looked(int others, double now)
    {
        if (others >= Lumps) { Undisturbed(now); return false; }

        Change(Gang.Hounds, -1, "Their Stone Rat was in your bed, and you never told them.");
        Change(Gang.StoneRats, -1, "The Hounds found him in your bed.");
        Rest(now);
        return true;
    }

    /// <summary>
    /// The drifter is off. Somebody will be asking.
    /// </summary>
    public void Slipped(double now) => (Now, CollectAt) = (Errand.Away, now + 5);

    /// <summary>
    /// Whoever slept here is gone before their time: lost on the way, or the player's people went for them.
    /// </summary>
    public void Missing(double now, bool struck)
    {
        if (Now == Errand.Found || Now == Errand.Stuffed && struck) (Now, Mentioned, CollectAt) = (Errand.Stuffed, true, now + Again);
        else if (Now == Errand.Stuffed) (Sought, SeekAt) = (false, now + Again);
        else if (Now is Errand.Abed or Errand.Slips) Slipped(now);
        else if (Now == Errand.Dozing && !Sought && !struck) SeekAt = now + Again;
        else if (Now is Errand.Dozing or Errand.Who or Errand.Up)
        {
            Change(Gang.StoneRats, struck ? -3 : -1, struck ? "You drew a blade on one of them in bed." : "They left you one of theirs, and you lost him.");
            Rest(now);
        }
    }

    /// <summary>
    /// The seeker has looked in one of the hiding places. Whether the parcel was there.
    /// </summary>
    public bool Searched(int place)
    {
        Now = Errand.Held;
        if (place != Spot) { _last[(int)Gang.Hounds] = "They looked for a parcel here, and found none."; return false; }

        Change(Gang.Hounds, -2, "They found a parcel here, and you never told them.");
        Change(Gang.Grayflayers, -1, "The Hounds found their parcel.");
        Spot = -1;
        return true;
    }

    /// <summary>
    /// The Twinblades have looked at everyone who sits there, and found nobody they knew.
    /// </summary>
    public void Counted()
    {
        _last[(int)Gang.Twinblades] = "They counted your guests, and left with none.";
        Now = Errand.Hidden;
    }

    /// <summary>
    /// It is morning, and the drifter gets up.
    /// </summary>
    public bool Rises(double now)
    {
        if (Now != Errand.Hidden || !Sought || now < CollectAt) return false;

        (Now, Until) = (Errand.Dawn, now + Waits);
        return true;
    }

    /// <summary>
    /// The drifter is gone before the thanks.
    /// </summary>
    public void Vanished(double now) => Rest(now);

    /// <summary>
    /// The Stone Rats have stood there long enough.
    /// </summary>
    public void Bored(double now)
    {
        Change(Gang.StoneRats, -1, "They stood in your bar for hours, and got nothing.");
        Kept(now);
    }

    /// <summary>
    /// The Hounds have drunk enough.
    /// </summary>
    public void Drunk(double now)
    {
        Change(Gang.Hounds, 2, "They drank here for nothing, and enjoyed it.");
        Kept(now);
    }

    /// <summary>
    /// Somebody has lost all he had at the card table.
    /// </summary>
    public void Fleeced(double now) => (Now, Until) = (Errand.Sore, now + 4);

    /// <summary>
    /// The game is over, and nobody was there to lose at it.
    /// </summary>
    public void Quiet(double now)
    {
        Change(Gang.Blackshifters, 1, "You lent them your table. It was a slow night.");
        Kept(now);
    }

    /// <summary>
    /// The visitor's time is up, or they are gone, and it is nobody's fault.
    /// </summary>
    public void Over(double now)
    {
        if (Now == Errand.Seek) Now = Errand.Held;
        else if (Now == Errand.Hunt) Now = Errand.Hidden;
        // The parcel is fetched another time.
        else if (Now == Errand.Collect) (Now, CollectAt) = (Errand.Held, now + 12);
        else if (Now == Errand.Fetch) (Now, CollectAt) = (Errand.Stuffed, now + 12);
        else if (Now == Errand.Debt) (Now, CollectAt) = (Errand.Away, now + 12);
        else if (Now == Errand.Who) (Now, SeekAt) = (Errand.Dozing, now + 12);
        else Rest(now);
    }

    /// <summary>
    /// The swamp got the visitor: another is sent for the same thing before long.
    /// </summary>
    public void Lost(double now)
    {
        if (Now == Errand.Seek) (Now, Sought, SeekAt) = (Errand.Held, false, now + Again);
        else if (Now is Errand.Collect or Errand.Empty) (Now, CollectAt) = (Errand.Held, now + Again);
        else if (Now == Errand.Fetch) (Now, CollectAt) = (Errand.Stuffed, now + Again);
        else if (Now == Errand.Debt) (Now, CollectAt) = (Errand.Away, now + Again);
        else if (Now == Errand.Who) (Now, SeekAt) = (Errand.Dozing, now + Again);
        else if (Now == Errand.Hunt) (Now, Sought, SeekAt) = (Errand.Hidden, false, now + Again);
        else if (Array.IndexOf(Round, Now) is >= 0 and var turn) (Now, Asked, Next) = (Errand.None, turn, now + Again);
        else Over(now);
    }

    /// <summary>
    /// The player's people went for the visitor.
    /// </summary>
    public void Attacked(double now)
    {
        if (Now is not (Errand.Hide or Errand.Credit)) Change(Theirs, -3, "You drew a blade on them.");
        if (Now == Errand.Hunt) { Now = Errand.Hidden; return; }
        if (Now == Errand.Who) { Undisturbed(now); return; }
        if (Now == Errand.Seek) { Now = Errand.Held; return; }

        Spot = -1;
        Rest(now);
    }

    /// <summary>
    /// The player's people went for the one at the card table.
    /// </summary>
    public void AttackedLoser(double now)
    {
        Change(Gang.Grayflayers, -3, "He lost his cats, and then you drew a blade on him.");
        Rest(now);
    }

    /// <summary>
    /// The gang whose visitor is here.
    /// </summary>
    public Gang Theirs => Now switch
    {
        Errand.Seek or Errand.Table or Errand.Feast or Errand.Who => Gang.Hounds,
        Errand.Cards or Errand.Game or Errand.Sore or Errand.Credit or Errand.Abed or Errand.Slips or Errand.Away or Errand.Debt => Gang.Blackshifters,
        Errand.Hide or Errand.Hidden or Errand.Hunt or Errand.Dawn => Gang.Twinblades,
        Errand.Dues or Errand.Lean or Errand.Bale or Errand.Dozing or Errand.Up => Gang.StoneRats,
        _ => Gang.Grayflayers,
    };

    void Kept(double now)
    {
        Count();
        Rest(now);
    }

    void Count()
    {
        Done++;
        _finished |= 1 << Turn(Now);
    }

    /// <summary>
    /// Favours nobody did: for the F10 menu.
    /// </summary>
    internal void Give(int favours) => Done += favours;

    void Rest(double now)
    {
        // With them out of the way people pay again.
        if (Now == Errand.Lean) DryUntil = now;
        (Now, Next) = (Errand.None, now + Between);
    }

    /// <summary>
    /// Brings whatever is next forward to game hour <paramref name="now"/>: for the F10 menu.
    /// </summary>
    internal void Hurry(double now)
    {
        if (Now == Errand.Held) { if (!Sought && Spot >= 0) SeekAt = now; else CollectAt = now; }
        else if (Now == Errand.Hidden) { if (!Sought) SeekAt = now; else CollectAt = now; }
        else if (Now == Errand.Stuffed) { if (Sought) CollectAt = now; else SeekAt = now; }
        else if (Now == Errand.Dozing) { if (Mentioned) CollectAt = now; else SeekAt = now - 73; }
        else if (Now is Errand.Abed or Errand.Away) CollectAt = now;
        else if (Now is Errand.Feast or Errand.Lean) Until = now;
        else Next = now;
    }

    public void Write(BinaryWriter w)
    {
        w.Write((int)Now);
        w.Write(Visitor);
        w.Write(Asked);
        w.Write(Until);
        w.Write(Next);
        w.Write(SeekAt);
        w.Write(CollectAt);
        w.Write(Spot);
        w.Write(Sought);
        w.Write(Mentioned);
        w.Write(DryUntil);
        w.Write(Done);
        w.Write(_finished);
        for (int i = 0; i < _standing.Length; i++)
        {
            w.Write(_standing[i]);
            w.Write(_last[i]);
        }
    }

    /// <param name="finished">Whether the save knows which favours are seen through: the first test builds only counted them.</param>
    public static FavourBook Read(BinaryReader r, bool finished = true)
    {
        var book = new FavourBook
        {
            Now = (Errand)r.ReadInt32(), Visitor = r.ReadInt32(), Asked = r.ReadInt32(), Until = r.ReadDouble(), Next = r.ReadDouble(), SeekAt = r.ReadDouble(), CollectAt = r.ReadDouble(),
            Spot = r.ReadInt32(), Sought = r.ReadBoolean(), Mentioned = r.ReadBoolean(), DryUntil = r.ReadDouble(), Done = r.ReadInt32(), _finished = finished ? r.ReadInt32() : 0,
        };
        for (int i = 0; i < book._standing.Length; i++) (book._standing[i], book._last[i]) = (r.ReadInt32(), r.ReadString());
        book.DryFrom = book.Now == Errand.Lean ? book.Until - Leans : book.DryUntil - Free;
        return book;
    }
}
