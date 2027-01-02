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

**Behind the counter** (Sedge, and whoever pours after her): what the game's own swamp bars sell. Mostly sake, with dried fish, dried meat and a few pieces of hashish
a day, and gohan and thinfish once the Inn stands. No rum and no grog: the swamp's people don't deal in them. Hashish is made and sold openly in the swamp, and
outlawed by the Empire, the Holy Nation, the Shek and the slavers. Checked against the game's own stock lists, 2026-12-31.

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

**Nobody pleases everyone.** What is asked, and who minds:

**Growing takes favours.** At the Hub upgrades are enough. Here the four pages of choices need 5 renown and one favour seen through, and the Inn 13 renown and three (`BarState.PagesFavours`, `HouseFavours`). It counts
whichever gang was pleased. One refused, or cut short, doesn't, and another always comes. Dealing with the Stone Rats counts too, paid or not.

| Favour | Up | Down |
| --- | --- | --- |
| The parcel, kept | Grayflayers, 1,000 cats, renown | Hounds, only if they catch you lying |
| The parcel, given back | Hounds | Grayflayers |
| Drinks for the Hounds | Hounds, renown | Nobody. The shelf goes bare and 24 hours bring no cats |
| Friendly cards, and "A game's a game" | Blackshifters, 600 cats in the till | Grayflayers, 2 renown |
| Friendly cards, and his 500 cats back | Blackshifters a little, 600 cats in the till | Nobody |
| Friendly cards, and the hiver thrown out | Grayflayers, 1 renown, 600 cats in the till | Blackshifters |
| The drifter, sold | Twinblades, 1,500 cats | 3 renown |
| The drifter, "Never seen them" | 3 renown and 300 cats, or 4 renown | Nobody |
| The drifter, stood up for | 4 renown and 300 cats, or 5 renown | Twinblades |
| The crate, kept | Grayflayers, 1,200 cats, 3 renown | 1 renown for "That's the pillow", or 200 cats for breakfast |
| The crate, given to whoever slept on it | 1 renown | Grayflayers |
| The sleeper's trail, told | Blackshifters, 400 cats | 2 renown |
| The sleeper, never seen | 2 renown | Blackshifters a little |
| The sleeper's debt, paid | Blackshifters a little, 3 renown | 800 cats |
| The Stone Rat, kept | Stone Rats, 900 cats, 2 renown (a little more of both, and no cats, for letting him keep them); the Hounds like it too if the bale is paid for, and that is 1 renown more | 1,000 cats for the bale, or other guests in the beds |
| The Stone Rat, pointed out | Hounds, 500 cats | Stone Rats, 2 renown |
| The Stone Rat, found | nothing | Hounds and Stone Rats a little, 1 renown |
| Protection, paid | Stone Rats | 1,500 cats |
| Protection, refused | 1 renown | Stone Rats twice over, and nobody pays for a drink while they stand about |
| Protection, and the bouncer | Nobody | Stone Rats a little |
| Protection, and Big Grim's name | Nobody, with the Hounds on your side. Without, it is a refusal | Nobody |

**Going for a visitor** ends the favour, and the gang takes it badly. The bouncer and the guests leave you to it. When it is over whoever can walk goes home, and whoever comes round later follows.

The visitor's own words say who will mind. Each gang has its page, with who they are in a few lines, what they want and what they last thought of you.

**It has to be seen to be believed.** Every favour happens in the bar while somebody of yours is within 50 metres: people walk in, say what they want out loud, wait to be spoken to, do it where you can watch, and
walk out. Things are things: the parcel is a crate that stands where you said. Others in the room notice. The ledger only keeps the record. This goes for the cards and all that follow.

**With The Wasteland Remembers:** the visitors are the bar's own people in the drifters' faction, so nothing done to them touches the game's relations. Its guest list keeps its gossip and orders off
them, but not its rivals: a visitor who is beaten may come back as one of those. A favour kept is a line in its History. A favour you have said yes to is on its Jobs tab until it is over
(`Guestbook.Job`, `GangPages.Job`; its `WastelandApi` 11). It empties that list with every loaded game, so the bar asks again until it is taken.

All five have lines in the base game, so all five can talk here. The first three can be pleased. The last two only turn up, and are never pleased for long.

## The first five favours

One at a time, a day apart at the least, and only while your squad is near. Saying no is always allowed and costs a little standing at most.

1. Done: **the parcel** (Grayflayers). It fell off somebody. Hide it for two days: behind the counter, in the far corner or by the door. A guest mentions a Hound going round asking, and then the Hound comes in.
   Hand it over, or say you've never seen it, and he looks in one of the three places. Two days on the Grayflayer is back for it. (Not Red Sabres, as this first said: in the game they attack on sight and ask nothing.)
2. Done: **drinks for the Hounds**. Five of them, as the Bar has few seats. They drink the shelf bare, and nobody pays for 24 hours. The other guests leave.
3. Done: **friendly cards** (Blackshifters), once there is a card table with its dealer. The dealer is the game's own casino dealer, a Blackshifter. For one night another stands behind whoever plays and
   scratches his nose. A Grayflayer comes in, loses 500 cats over four rounds, and wants them back from you, with the hiver still standing there. One night and not three days, so that all of it can be watched.
4. Done: **somebody at your tables** (a drifter, and the Twinblades). The Twinblades took them for ransom, nobody paid, and now it's the kidneys. They sit among the other drifters, in plain sight, and not in the
   back: a room this size has no back. Three Twinblades come by night, and only while the player is there. Sell them, count heads with nobody the wiser, or send the Twinblades off. In the morning there are thanks.
5. Done: **protection** (two Stone Rats). Pay, or say no and have them stand about for six hours with nobody paying. In good standing with the Hounds, Big Grim's name sends them off. Plank walked out on
   them once, and they are glad to see him.

The next favour comes 24 hours after the last one is over, however it ended. One seen through never comes back. One turned down, failed or
missed comes round again after the others, so nobody can be stuck short of the Inn. With all of them done no more visitors come.

## Three more, with the bunkhouse

Built, and asked only once the bunkhouse stands ([bunkhouse.md](bunkhouse.md)). `Bar/BarPeople.Sleeper.cs`.

6. **Under the mattress** (Grayflayers). A crate goes under bed one for a night. A drifter comes that evening, is given that very bed, and wants a word in the morning. Tell them it's the pillow, buy them breakfast,
   or let them have it. Later the Grayflayer is back for it.
7. **Gone by morning** (a drifter, and the Blackshifters). Asked between six and eleven in the evening: a bed, to be paid for in the morning. At four they creep out and put their boots on at the foot of the steps.
   Catch them there for what is in a boot, or wave them off, or sleep through it. Hours later a Blackshifter asks which way they went: say so, say nothing, or pay the 800 cats.
8. **Somebody's sleeping it off** (Stone Rats, and the Hounds). The Stone Rats want one of theirs kept in bed one for two nights: the Hounds gave him a bale of hash to mind, and he smoked it. On the second night
   a Hound asks. Say which bed, pay for the bale, or say there are only guests in there. Then he looks for himself, and with two or more others asleep he can't tell them apart. In the morning the Stone Rat is up,
   with 900 cats and no idea why.

Lore, checked 2027-01-01 against the gangs' pages on the wiki and the game's own lines: the Grayflayers' smugglers move things quietly and steal "only from the bad". The Blackshifters run the casinos, lend at
twenty percent for seven days and threaten legs, and the game has drifters with casino debts who need to skip town. The Stone Rats answer to the
Hounds and dread annoying them, the Hounds say they get dumber by the day, and Big Grim laughs at Big Al when he is brought to her. All four gangs and the drifters speak in the base game.

## Renown

- From favours kept, trouble seen off and most upgrades. A day open adds less than at The Hub.
- Unlike the first bar's it can fall, but never below what the last upgrade needed (done: `BarState.Lose`).
- Every upgrade can be reached without a fight and without another mod.
- PZA's arm wrestling stays an extra, here as at The Hub.

## Trouble

A few attackers at a time, announced a little before. Only while your squad is within reach: nothing is lost while you are away. Losing costs part of the till
and a repair. It never costs the bar.

## The bouncer

**The front doors** slide past a fixed panel. The engine counts about 5 units either side of the sliding panel's collision box as doorway, so the box is half as wide as the panel. At full width the doorway ran into
the fixed panel, and guests who cut that corner on the way out stood in it for hours.

Built: **Plank**, a Shek who walked out on the Stone Rats because the Hounds scared him, and is embarrassed about it. Big, dim, and armed with a plank.
His old gang won't touch anything near the Hounds, and Rot is the Hounds' own village, so a door here keeps him clear of them.

- **How strong:** the game's level 50 with more strength, toughness and skill than Big Gristle, as Red Sabres and Swamp Ninjas pass close by.
- **Pay:** cats for now, as in the Hub. He would rather have hashish: for when there is smuggling.
- **Later, perhaps:** a gang you have pleased lends one of its own.

## The watch post

Built: the game's own swamp lookout tower, scaled down (`BarRecords.WatchPost`), left of the path, with a mounted crossbow on its upper platform and
**Squint** behind it, day and night. On the first page for 2,500 cats, so that it can come before Plank. Only a bar that the gangs ask favours of has it (`BarState.Sells`).

- **The lookout** is one of the game's gunners for hire, who sit in Shark's bars and talk, so Squint may: two shouts when the shooting starts, one when it is
  over, and four lines when spoken to.
- **A crossbow, not a harpoon:** a harpoon needs a generator, and the bar has none. It is the one the Inn's deck page sells.
- **Up the tower, not beside the path:** on the ground the first pack that was shot at knocked Squint out within seconds. Up there the lookout doesn't come down to a
  fight (`BarPeople.Allows`), and Squint runs after nobody. Nobody but the player climbs after Squint either: on the bench
  spiders went up the tower, a raider chased back down it led Squint into the next pack, and five raiders had Squint down in 20 seconds. Raiders with
  crossbows may shoot up there.
- **What Squint shoots at:** whoever the bouncer would step in against (`BarPeople.Trouble`), besides what a gunner of the game's shoots at by themselves:
  their own faction's enemies. They are told of it, since a lookout only looks where the barrel points. The crossbow works from 1.4 m over where it is
  seen: a turret a mod hands out doesn't know what it stands on, and lower down the tower's own floor holds back most shots at the path.
- **Nobody to hit:** the game's turret never gives up a target it can't hit, and stays pointed at the last one. So a loaded crossbow aimed ten seconds at somebody (twenty if they are fighting) without a shot drops them until they move or start to fight
  (`BarPeople.Aim`, refused through the engagement filter), and after ten seconds with nobody it turns to the front (`TurretRest`, which reads the
  engine's turret state by name and does nothing where a game has none). With the lookout down it stays as it was last aimed, as any turret of
  the game's does, and turns once they are back up.
- **The ground:** the game grows trees with no look at buildings, but never on a road. `Grounds` lays a little road under each building, and worn tracks: one from the steps
  toward Rot that fades into the grass after about 65 meters, and a short one to the watch post and to the bunkhouse, each once it is bought. The one toward Rot follows the way the game's
  own pathfinder takes (`BarSite.Way`): a straight one ran into a tree root as large as a hill. The save keeps that way, since the pathfinder's answer differs a little between loads. Its boards lie further apart the further out they are. Only the road changes: the grass and dirt the
  world has there stay. The game paints the ground in squares 3.6 meters wide, so the narrow part of a path is boards: the walkboard the game lays in its own swamp towns, made narrow
  enough to be a footpath. They are only drawn, so nobody trips over them and no save holds them. While the bar is for sale every other board is gone.
- **Plants that reach over the bar from outside:** the game tests only where a plant's stem is, and a few are large enough to hang over the watch post from 70 meters off. Those known to
  are kept off at their stem (`BarShape.Overhanging`), at the two spots the bar has been seen to choose. At another spot one could still hang over it.
- **A better crossbow** later: on the Inn's page for 8,000 cats, with the watch post standing. The game's Mounted Crossbow Mk II (`BarRecords.BetterCrossbow`) takes
  the first one's place; no renown, and it stays when the lookout is lost.
- **Lost:** a dead lookout is gone. The page then offers another for 1,000 cats, with no renown for it.
- **It thins a pack out and doesn't stop it.** Plank is still what stands between a pack and the door.

The barkeep takes no part in fights but against whoever goes for the barkeep, and keeps behind the counter, or behind the building while it is rebuilt.
Until the barkeep is behind the counter of an open bar nobody but the player goes for the barkeep: on the bench spiders killed Sedge during the repairs,
twice, and once on the way in on opening day.

## Lore, checked 2026-12-30

Against the wiki's pages on the gangs, Rot, the Red Sabres and the Swamp Ninjas, and what the swamp's
people say of each other in the game. Check again before writing anyone's words.

- The Hounds grow the hemp and own Rot, their leader is Big Grim, and new bases in the swamp do get asked for a cut.
- Red Sabres and Swamp Ninjas are bandits and each other's enemies. They fight, they don't deal. They can be trouble, never a customer or a favour.
- Scorchlanders put freedom first, are honest to a fault and laugh at manners. Hashish is made in the swamp and gets its runners jailed in the Empire.
- When Big Grim falls, Shark goes to the Blackshifters, and after Big Darkbrow to the Grayflayers. Rot can be lost to spiders.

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
2. Done: the Swamp Bar and Inn stand at Rot (`Bar/BarShape.cs`), and the ledger has a look of its own there. Their furniture is
   laid out: tables on the terrace instead of a canopy, and what the House has on its roof on the deck.
3. Done: Sedge (her own person, her words, the swamp's prices).
4. Done: the gangs' pages and all five favours (`Bar/Favours.cs`, `Bar/BarPeople.Favours.cs`, `Bar/BarPeople.Cards.cs`, `Bar/BarPeople.Hiding.cs`).
5. Done: the watch post and its lookout (`Bar/BarPeople.Lookout.cs`). Trouble comes by without being sent: packs of spiders, Red Sabres and Swamp Ninjas pass every day.

Bouts (fist fights with bets, on the platform outside) come after that, and lead on to Squin.

## To check before building

- How the Swamp Bar and Inn fit the ground at Rot: they are not the Dive's size.
- That guests can walk up the stairs and sit down.
- Whether Sedge lives through a week with nobody helping.
- What the bar does if the swamp's bosses fall and spiders take Rot.
