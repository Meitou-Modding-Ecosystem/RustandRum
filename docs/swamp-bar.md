# The second bar: the swamp, outside Rot

A plan. What is built is under "The order of work"; the rest, and its numbers, are proposals.

**In one line:** a bar on stilts in gang country, where you earn your name by who you keep happy.

## The place

- About 260 m from Rot, the Hounds' village. No bar is listed there, while Shark and Mud Town have theirs.
- Tried with the Dive on a test build: dry, level ground, taken at the first try. Much of the ground west of Rot is under water, so the finder has to skip wet ground.
- Red Sabres, Swamp Ninjas and swamp creatures all pass within 150 m, and Red Sabres went for the barkeep once. This is a dangerous bar, on purpose.

## The buildings

All from Jame's Building Variety, Swamp set, which is public domain. Credited, as the first bar's are.

| Stage | Building |
|---|---|
| Wreck, then open | Swamp Bar: one big hall under a patched sheet roof, on a deck with stairs |
| The big upgrade | Swamp Inn: the same hall with a floor above |
| Outside | Swamp Street Lamps, then a Watch Post |
| Later, for bouts | Round Timber Platform |

Furniture is the game's own, as now. The models are copied in, so nobody needs Building Variety installed.

## The owner

**Sedge**, a Scorchlander in her fifties who used to run hashish for a living and got out with most of her fingers. She can fight (the game's level 50, with a smuggler's Horse Chopper). She sells because every
gang in the swamp wants a slice of the place, and she'd sooner pour drinks than do the sums. She stays on as barkeep. The bar is **The Drowned Rat**. The
Stone Rats take that personally.

## The gangs

Standing with each gang is a page in the ledger, and it belongs to the bar alone. It never changes the game's own faction relations, so a favour can't start a war.

| Gang | In the game | At the bar |
|---|---|---|
| Hounds | The biggest gang, they own Rot | Want a cut. Keep them happy and the Stone Rats leave you alone |
| Blackshifters | Hivers without a hive. Lend money and run the casinos in Shark and Mud Town | Want your card table to pay out their way |
| Grayflayers | Raids, heists and quiet jobs for good money, only against the "bad", they say. Smugglers too | Want a floorboard nobody looks under. They ask newcomers for protection money too |
| Stone Rats | Beat protection money out of honest businesses. Not very bright, and they back off from anything of the Hounds' | Trouble |
| Twinblades | Scorchlanders who kidnap for ransom, and sell the organs of those nobody pays for. The smallest gang, from Mud Town | Trouble |

**What standing brings:** favours, and guests of that gang at the tables. No better prices and no help in a fight.

**Nobody pleases everyone.** Some favours raise one gang and lower another, and the ledger says so before you agree. Which pairs clash is still to be worked out.

All five have lines in the base game, so all five can talk here. The first three can be pleased. The last two only turn up.

## The first five favours

One at a time, every two or three days, and only while your squad is near. Saying no is always allowed and costs a little standing at most.

1. **The parcel** (Grayflayers). It fell off somebody. Hide it for two days. Then that somebody's hired hands come asking. Hand it over, lie, or fight. (Not
   Red Sabres, as this first said: in the game they attack on sight and ask nothing.)
2. **A table for eight** (Hounds). A crew eats and drinks on the house. It empties the shelf for a day. Say no and the Stone Rats hear about it.
3. **Friendly cards** (Blackshifters). Three days of crooked cards: more in the till, less renown.
4. **Somebody in the back** (a drifter). Hide them until morning. The Twinblades come at night and offer cats for them.
5. **Protection** (a Stone Rat). Pay, refuse, or mention the Hounds. In good standing with the Hounds, he remembers he's needed elsewhere.

## Renown

- From favours kept, trouble seen off and most upgrades. A day open adds less than at The Hub.
- Unlike the first bar's it can fall, but never below what the last upgrade needed.
- Every upgrade can be reached without a fight and without another mod.
- PZA's arm wrestling stays an extra, here as at The Hub.

## Trouble

A few attackers at a time, announced a little before. Only while your squad is within reach: nothing is lost while you are away. Losing costs part of the till
and a repair. It never costs the bar.

## The bouncer

A sketch, nothing decided. Not a second Big Gristle: somebody from here.

- **Who:** an enforcer who walked out on a gang. Leaving the Stone Rats works best: they won't touch anything near the Hounds, and Rot is the Hounds' own
  village, so a door here is the safest job in the swamp. Not the Twinblades: the game already
  has somebody who walked out on them.
- **What they want:** smuggled goods, where Big Gristle wants dried meat. Hashish is the obvious one here.
- **How strong:** tougher than Big Gristle from the start, as Red Sabres and Swamp Ninjas pass close by. Or two steps: a cheap brawler early, a proper heavy
  once the bar has a name.
- **Another way to hire:** a gang you have pleased lends one of its own.

## Lore, checked 2026-12-30

Against the wiki's pages on the gangs, Rot, the Red Sabres and the Swamp Ninjas, and what the swamp's
people say of each other in the game. Check again before writing anyone's words.

- The Hounds grow the hemp and own Rot, their leader is Big Grim, and new bases in the swamp do get asked for a cut.
- Red Sabres and Swamp Ninjas are bandits and each other's enemies. They fight, they don't deal. They can be trouble, never a customer or a favour.
- Scorchlanders put freedom first, are honest to a fault and laugh at manners. Hashish is made in the swamp and gets its runners jailed in the Empire.
- When Big Grim falls, Shark goes to the Blackshifters, and after Big Darkbrow to the Grayflayers. Rot can be lost to spiders.

## To decide

- Which bouncer.

## What it costs

| | The Hub | The swamp |
|---|---|---|
| Buy | 2,500 | 4,000 |
| Open | 10,000 | 15,000 |
| The big upgrade | 75,000 | 90,000 |

The Hub's bar is not needed first. Each bar has its own ledger, till and staff.

## The order of work

1. Done: the mod can run two bars (`Bar/BarPlace.cs`). Nothing to see yet, as only the one outside The Hub is listed. Saves from 0.4.0 load
   unchanged.
2. Under way: the Swamp Bar and Inn stand at Rot (`Bar/BarShape.cs`), and the ledger has a look of its own there. Their furniture is
   laid out: tables on the terrace instead of a canopy, and what the House has on its roof on the deck. Until the rest is ready the bar only exists with `THREELEGGEDBONEDOG_ROT=1` in the environment.
3. Done: Sedge (her own person, her words, the swamp's prices). Next: the gangs' page.
4. The first two favours, played through before the other three.
5. Trouble, then the watch post.

Bouts (fist fights with bets, on the platform outside) come after that, and lead on to Squin.

## To check before building

- How the Swamp Bar and Inn fit the ground at Rot: they are not the Dive's size.
- That guests can walk up the stairs and sit down.
- Whether Sedge lives through a week with nobody helping.
- What the bar does if the swamp's bosses fall and spiders take Rot.
