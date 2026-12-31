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
}

/// <summary>
/// The favours the swamp's gangs ask of the bar, one at a time, and what they think of it. It never touches the game's own relations. No engine types.
/// </summary>
sealed class FavourBook
{
    public const int Most = 5, ParcelPay = 1_000, KeptRenown = 3, FeastRenown = 3, Places = 3, Rounds = 4, Cut = 150, Loss = 500, CrookedRenown = 2;

    /// <summary>
    /// The game hours: an offer stands, a parcel is kept, the Hounds stay, they drink for nothing, between two favours, until another comes for one lost on the way, and a night's cards.
    /// </summary>
    public const double Waits = 8, Keeps = 48, Stays = 8, Free = 24, Between = 40, Again = 6, Plays = 10;

    readonly int[] _standing = new int[5];
    readonly string[] _last = ["", "", "", "", ""];

    public Errand Now { get; private set; }

    /// <summary>
    /// The number of the visitor, for their squad's tag, and how many favours were asked.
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
    /// The game hour until which nothing is paid at the bar.
    /// </summary>
    public double DryUntil { get; private set; } = double.MinValue;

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
    public Errand? Due(double now, bool cards = false)
    {
        if (Now == Errand.Held)
            // However long the player was away, the owners look for it before it is fetched.
            return !Sought && Spot >= 0 ? now >= SeekAt ? Errand.Seek : null : now >= CollectAt ? Spot >= 0 ? Errand.Collect : Errand.Empty : null;
        if (Now != Errand.None) return null;
        if (Next < 0) Next = now + 6;
        return now < Next ? null : (Asked % (cards ? 3 : 2)) switch { 0 => Errand.Parcel, 1 => Errand.Table, _ => Errand.Cards };
    }

    /// <summary>
    /// The visitor for <paramref name="errand"/> is on the way.
    /// </summary>
    public void Begin(Errand errand, double now)
    {
        if (errand is Errand.Parcel or Errand.Table or Errand.Cards) Asked++;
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
                (Spot, Now) = (-1, Errand.Held);
                return 0;
            case (Errand.Collect, Reply.Take):
                Change(Gang.Grayflayers, 2, "You kept their parcel for them.");
                Spot = -1;
                Rest(now);
                return ParcelPay;
            case (Errand.Table, Reply.No):
                Change(Gang.Hounds, -1, "You asked them to pay for a drink.");
                Rest(now);
                return 0;
            case (Errand.Table, Reply.Yes):
                (Now, Until, DryUntil) = (Errand.Feast, now + Stays, now + Free);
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
                Rest(now);
                return -Loss;
            case (Errand.Sore, Reply.Shrug):
                Change(Gang.Blackshifters, 2, "They had a very good night at your table.");
                Change(Gang.Grayflayers, -1, "One of them was fleeced at your table.");
                Rest(now);
                return 0;
            case (Errand.Sore, Reply.Expel):
                Change(Gang.Blackshifters, -2, "You threw their man out.");
                Change(Gang.Grayflayers, 1, "You threw out the man who fleeced one of them.");
                Rest(now);
                return 0;
            default:
                return null;
        }
    }

    /// <summary>
    /// The seeker has looked in one of the hiding places. Whether the parcel was there.
    /// </summary>
    public bool Searched(int place)
    {
        Now = Errand.Held;
        if (place != Spot) { _last[(int)Gang.Hounds] = "They looked for a parcel here, and found none."; return false; }

        Change(Gang.Hounds, -2, "You lied to them about a parcel.");
        Change(Gang.Grayflayers, -1, "The Hounds found their parcel.");
        Spot = -1;
        return true;
    }

    /// <summary>
    /// The Hounds have drunk enough.
    /// </summary>
    public void Drunk(double now)
    {
        Change(Gang.Hounds, 2, "They drank here for nothing, and enjoyed it.");
        Rest(now);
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
        Rest(now);
    }

    /// <summary>
    /// The visitor's time is up, or they are gone, and it is nobody's fault.
    /// </summary>
    public void Over(double now)
    {
        if (Now == Errand.Seek) Now = Errand.Held;
        // The parcel is fetched another time.
        else if (Now == Errand.Collect) (Now, CollectAt) = (Errand.Held, now + 12);
        else Rest(now);
    }

    /// <summary>
    /// The swamp got the visitor: another is sent for the same thing before long.
    /// </summary>
    public void Lost(double now)
    {
        if (Now == Errand.Seek) (Now, Sought, SeekAt) = (Errand.Held, false, now + Again);
        else if (Now is Errand.Collect or Errand.Empty) (Now, CollectAt) = (Errand.Held, now + Again);
        else if (Now is Errand.Parcel or Errand.Table or Errand.Cards) (Now, Asked, Next) = (Errand.None, Asked - 1, now + Again);
        else Over(now);
    }

    /// <summary>
    /// The player's people went for the visitor.
    /// </summary>
    public void Attacked(double now)
    {
        Change(Theirs, -3, "You drew a blade on them.");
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
        Errand.Seek or Errand.Table or Errand.Feast => Gang.Hounds,
        Errand.Cards or Errand.Game or Errand.Sore => Gang.Blackshifters,
        _ => Gang.Grayflayers,
    };

    void Rest(double now) => (Now, Next) = (Errand.None, now + Between);

    /// <summary>
    /// Brings whatever is next forward to game hour <paramref name="now"/>: for the F10 menu.
    /// </summary>
    internal void Hurry(double now)
    {
        if (Now == Errand.Held) { if (!Sought && Spot >= 0) SeekAt = now; else CollectAt = now; }
        else if (Now == Errand.Feast) Until = now;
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
        for (int i = 0; i < _standing.Length; i++)
        {
            w.Write(_standing[i]);
            w.Write(_last[i]);
        }
    }

    public static FavourBook Read(BinaryReader r)
    {
        var book = new FavourBook
        {
            Now = (Errand)r.ReadInt32(), Visitor = r.ReadInt32(), Asked = r.ReadInt32(), Until = r.ReadDouble(), Next = r.ReadDouble(), SeekAt = r.ReadDouble(), CollectAt = r.ReadDouble(),
            Spot = r.ReadInt32(), Sought = r.ReadBoolean(), Mentioned = r.ReadBoolean(), DryUntil = r.ReadDouble(),
        };
        for (int i = 0; i < book._standing.Length; i++) (book._standing[i], book._last[i]) = (r.ReadInt32(), r.ReadString());
        return book;
    }
}
