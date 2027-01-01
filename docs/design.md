# The Three-Legged Bonedog: design

Built so far: the bar itself outside The Hub, Halen, the ledger with everything it sells, the customers, the card dealer and the mercenaries. Not yet: people
to hire one at a time, bars in other places and multiplayer. The numbers may still change as more people play. What makes it worth
playing: spending cats and watching your bar, and who sits in it, change.

## What you do

1. Find a wrecked bar just outside The Hub, with its owner standing by it, and buy it for 2,500 cats.
2. Select the building, pay 10,000 and wait a day. The wreck becomes the **Dive**: a metal shack with a counter, a few stools and
   a lamp.
3. Buy upgrades from the ledger, a piece at a time, and pick how the place looks. The bar earns a little, which you collect by hand.
4. As the bar makes a name for itself, pay 75,000 and wait two days for the **House**: two floors, more seats and more to buy.
5. Later on, people worth hiring start to turn up.

## Rules

- **A cats sink.** Buying in is cheap and finishing is dear. The bar pays about 100 cats a day as the Dive and 400 as the House, up to a quarter more
  with upgrades, so it takes a very long time to earn back what it cost. A setting turns the takings up, to five times as much, for those who want a business.
- **Renown** opens the bigger upgrades. It rises by one with each day open and with most upgrades. It never falls, and buying everything that is open
  is always enough for what comes next, so nobody waits with nothing to buy.
- **The barkeep sells** rum, grog and dried meat while the bar is open, restocked daily: about 24 things in the Dive (the game's own bars
  keep 70) and twice that in the House, with sake and ration packs besides, and a full shelf on opening day. They have only 500 cats to buy with, so it is no place to sell loot.
- **Everything goes through the ledger.** Build mode refuses anything placed inside the bar, and the bar's own pieces can't be taken apart. Each piece
  has a fixed place, laid out by hand.
- **Counter, seating and outside** open at 5 renown, two choices each: a scrap counter (4,000) or a polished one (7,000, 10% more in the till), benches
  (3,000) or booths (6,000), lamp posts (3,000) and a canopy (8,000). Pay again to change your mind: the new one takes the old one's place, except outside, where there is
  room for both.
- **The ledger is a book on the counter.** Reading it (from the book, the counter or the bar) sends somebody of the squad there first, and it opens
  when they arrive.
- **The card table brings a dealer:** the game's own Swamper Casino Dealer (`49317-Dialogue.mod`), with his own talk and his own text game of Cat
  Crawlers for 100 cats. PZA's Minigames knows him by that record, so with it installed the same talk opens its card table. Nothing of ours calls it. One who
  dies or is taken away is followed by another a day later.
- **The arm wrestling table brings a Shek,** upstairs in the House. PZA's Minigames (0.7.4 or newer, `BarGamesApi.RegisterHost`) runs the matches, so the
  ledger only sells the table with it installed. Without it later, the table and the Shek stay and there are no matches. A lost one is followed by another.
- **Mercenaries drink under the House's canopy,** by the light of its two lamps, never inside: they are five to seven. The game's own crew from The Hub's bar comes by about every two days after the last one left and stays for one
  to one and a half. Talk, price and contract are the game's; once hired, the bar lets go of them.
- **The bar is on the map** once somebody of the player's has been near The Hub, as a small place like the game's Lone Shack: "Wrecked Bar" until it opens.
- **The dog has a portrait.** A charcoal sketch over the shelf to begin with, then a plain or a framed painting. With the sign comes a board with her on
  the front.
- **The ledger improves with the bar:** a stained old book for the Dive, a tidy one once the counter, seating, outside and portrait are done, red leather and
  brass for the House.
- **The House** goes on sale at 13 renown. The bar shuts for the two days it takes.
- **Building shows.** A new stage, and each upgrade's pieces, rise bit by bit by themselves; junk sinks away the same way. Finishing at once costs the full price again.
- **The owner is Halen,** an old Greenlander, who stays on as barkeep. Nothing depends on him living: a note on the door sells the bar if he dies first
  or is carried off.
- **Guests pay by the drink.** One on a seat drinks about every three hours, and what they paid floats over their head ("+8 cats") as it goes into the
  till. It is part of the day's takings, never on top: what they haven't spent is added at the day's end, so a day nobody watched pays the same.
- **A lost barkeep can be replaced.** With nobody behind the counter the till takes half. The ledger then hires a new one for 1,500 cats, who walks in a
  day later under a name of their own, and who can be lost and replaced in turn. One who is held or far away for a day counts as lost.
- **Customers** walk up from the road in ones, twos and threes, sit for 5 to 11 hours and leave: up to 3 at once in the first Dive, 11 in a full House.
  Losing one costs nothing. They only turn up while someone of yours is within about 500 m.
- **Hires** come one at a time and leave after a few days. Most are craftsmen, some are fighters.
- **Your own room** is upstairs in the House: beds your squad can sleep in, with a few ledger upgrades of its own.
- In-game text is in a British voice. Characters who say nothing in vanilla say nothing here.

## Upgrades (a proposal)

| When | Upgrades |
| --- | --- |
| From the start, 500 to 3,000 cats | clear out the junk, gas lamps, a table and more stools, a sign, barrels behind the bar, a card table (after the first table) |
| Some renown, 1,500 to 8,000 cats | a rug, the counter (scrap or polished), seating (benches or booths), outside (lamp posts and a canopy) |
| With the House, 4,000 to 15,000 cats | ceiling fans (4,000), a stove (5,000), boards for your weapons, with a few blades on them for show (6,000), a top shelf (9,000, 10% more in the till), seats upstairs (15,000), an arm wrestling table (8,000, only with PZA's Minigames) |
| With the House, its roof | a mounted crossbow on one front corner (8,000), another on the other (8,000), two chairs with a view (2,500). No renown |
| With the House, your own room | the room itself with a bed and a chest (5,000), then another bed (4,000), cabinets (4,000), a safe (8,000), furnishings (10,000). No renown: guests never see it |
| Once hires are built | a hiring board |

## Other mods

It needs none. With [Apprenticeship](https://github.com/Meitou-Modding-Ecosystem/Apprenticeship), a craftsman you hire can teach your squad. With
The Wasteland Remembers, customers may pass on its rumors. The metal buildings come from Building Variety, whose author put them in the public
domain, and will be credited.

## Big Gristle, the bouncer (0.4.0)

Asked for by malebolgiabalaam, who was killed by a garru next to a barkeep who only pours the drinks. The name grew out of Alcomancer's "Big Beef".

- **Who:** a huge, ugly Greenlander, named after the dried gristle flaps he lives on. You put up with him more than you welcome him.
- **Hiring:** from the ledger, from the Dive on, for about 3,000 cats. New players need him most.
- **What he does:** leans by the door, and steps in when someone attacks your squad, the barkeep or the customers near the bar. He never follows you
  about or goes hunting, and he keeps out of a fight your squad picked with people. Animals are always his business, whoever hit first.
- **How strong:** a match for a garru, bonedogs or a few hungry bandits, not for a raid.
- **The price of him:** he eats from the barkeep's shelf, a little dried meat each day, and is rude to you when you talk to him.
- **If he dies:** the ledger hires another, who also says he is Big Gristle.
- **Lines:** "Big Gristle. No, there isn't a small one." / "You own this place? Thought you were the cleaner." / "I ate something out the back. Hope
  it wasn't yours." Halen, after a fight: "I did say. I just pour the drinks." He
  and Halen have more to say since: about each other, the House, and the last Big Gristle. He speaks up when he steps in and when he takes the meat.

How it works: the game's own "protect allies" goal already has him help the barkeep, Halen and the customers, who are Drifters like him. It doesn't cover
the player's squad, so the mod looks round for that and gives him the fight. He carries a plank, because a club only hits one bonedog at a time. Badly hurt, he
stays out of it until he has patched himself up. He has a body file of his own (`items/bodies/gristle.bod2`).

## Later: bars in other places

The first version has one bar, outside The Hub. For players who settle elsewhere, other places could each get their own wreck, with an owner who has
a name and a story of their own. Ideas, none decided: outside Squin (Shek Kingdom), Stack (Holy Nation), Catun (United Cities) and Flats Lagoon (Tech
Hunters). Each needs a clear spot, a check of the place's lore, and a look that suits it.

The next one is planned for the swamp, outside Rot: see [swamp-bar.md](swamp-bar.md).

Beds for the guests at both bars are built but not for sale yet: see [bunkhouse.md](bunkhouse.md).

## To test first

Checked by tests in small made-up worlds: customers sitting, leaving and coming back for days and across a save, the swap from Dive to House, moved or
lost pieces put back, and a save with the mod taken out (the bar, its pieces and its people go, and nothing else changes). Still to see in the game itself:

- The spot: level ground, clear of other places, and quiet enough.
- Where each piece stands, how it looks, and whether everyone gets through the door and up the stairs.
- Sleeping in, and storing things in, furniture the ledger placed.
