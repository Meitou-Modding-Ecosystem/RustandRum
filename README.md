# The Three-Legged Bonedog

A [MeitouClient](https://github.com/Meitou-Modding-Ecosystem/MeitouClient) code mod for Kenshi: buy a wrecked bar outside The Hub and build it
up. Single player only for now. Needs no other mod. GPL-3.0-or-later.
Play it from the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3864845109).

- What the mod will be, and what is still open: [docs/design.md](docs/design.md).
- Build and run locally with Visual Studio, VS Code or the terminal (this repo's engine or the installed launcher, deployed to the game): [docs/play.md](docs/play.md).
- Setting up the repos on your machine: [docs/local-development.md](docs/local-development.md).
- Instructing agents on a change that spans repos: [docs/agents-across-repos.md](docs/agents-across-repos.md).
- Agent rules for the engine pin, versions, CI and releases: [CLAUDE.md](CLAUDE.md) (same as `AGENTS.md`); step-by-step procedures:
  `.claude/skills/meitou-engine-release`.
- Checking a built mod against the newest Meitou release (CI does it on every PR): [docs/refcheck.md](docs/refcheck.md).
- Publishing the mod to the Steam Workshop for the first time, then on every release: [docs/steam-workshop.md](docs/steam-workshop.md).
- Turning `.glb` models (Meshy, Hi3D, Blender) into buildable structures, no FCS needed: [docs/structures.md](docs/structures.md);
  getting a generated model's polycount, size and textures right first: [docs/model-prep.md](docs/model-prep.md).

## Numbers

Task types (`AddGoalType`, `AddJobType`) and dialogue codes (`AddDialogueCondition`, `AddDialogueEffect`) are shared by every loaded mod, and the
game refuses a mod that claims one already taken. Each mod claims numbers only inside its own block of 100
([mod number blocks](https://github.com/TheIvoryDisaster/GutenStructure/blob/beta/docs/numbers.md)) and lists them here; `NumbersTests` checks
the list against the block.

Block 5800-5899 (not registered yet).

| Number | Pool | Use |
| --- | --- | --- |
| 5800 | Task type (no `AddGoalType`: the bar starts it itself) | A guest sits on one of the bar's seats |
| 5800 | Dialogue condition | The bar is still for sale |
| 5801 | Dialogue condition | The bar is open |
| 5802 | Dialogue condition | PZA's Minigames runs the arm wrestling |
| 5803 | Dialogue condition | The House stands |
| 5804 | Dialogue condition | There is a bouncer |
| 5805 | Dialogue condition | The bouncer died, and nobody took his place |
| 5806 | Dialogue condition | The bouncer isn't the first one |
| 5807 | Dialogue condition | What the gang's visitor is here for (the value: `Errand`) |
| 5808 | Dialogue condition | Whether the Hounds know the player's name, and like it |
| 5809 | Dialogue condition | Whether the bouncer is awake and by the bar |
| 5800 | Dialogue effect | Halen sells the bar |
| 5801 | Dialogue effect | What the gang's visitor is told (the value: `Reply`) |

## Layout

- `engine/`: MeitouClient as a git submodule, pinned to the engine commit the mod builds against. `git pull` does not move it: after
  every pull run `powershell -ExecutionPolicy Bypass -File tools\Update-Local.ps1 -Clean -Build`
  ([keep clones current](docs/local-development.md#keep-clones-current)).
- `ThreeLeggedBonedog/`: the mod's project, `meitou.json` and `changes.json` (the What's new list, newest first). `ThreeLeggedBonedog.Tests/`: its tests (synthetic worlds, no game install needed).
  `ThreeLeggedBonedog/items/ledger/`: the ledger's pictures, drawn by `tools/LedgerArt/draw.js`; change them there, not by hand.
  `ThreeLeggedBonedog/items/buildings/`: the bar's three buildings and the swamp bar's two (`rr_swamp_*`), copied from Building Variety, and the dog's pictures (`rr_dog_*`), made by
  `tools/PortraitArt/build.sh`. The rest of the bar's records are made in code
  (`Bar/BarRecords.cs`) from the game's own furniture when the game loads its data, so no game file is copied.
  `ThreeLeggedBonedog.Data/` (optional): a generator that writes `ThreeLeggedBonedog.mod` from the installed game. `ThreeLeggedBonedog/Structures/` (optional): `.glb` models
  imported as buildable structures on deploy ([docs/structures.md](docs/structures.md)).
- `meitou.lock.json`: the framework releases the mods build against
  ([framework lock](https://github.com/TheIvoryDisaster/GutenStructure/blob/beta/docs/framework-lock.md)); the Framework update workflow moves it
  to new releases and merges when CI passes ([framework update](https://github.com/TheIvoryDisaster/GutenStructure/blob/beta/docs/framework-update.md)).
- `Play/`: one-click build, deploy and run.
- `tools/`: `Update-Local.ps1`, the local pull and engine-pin check ([keep clones current](docs/local-development.md#keep-clones-current));
  `Switch-Engine.ps1` and `Use-ForkEngine.ps1`, local engine switching ([play every mod on the fork](docs/local-development.md#play-every-mod-on-the-fork));
  `refcheck.sh` and `RefCheck/`, the engine-reference check ([docs/refcheck.md](docs/refcheck.md)); `StructureImport/`, the model import ([docs/structures.md](docs/structures.md)); `model-info.py` and `prepare-model.py`,
  model checks and texture shrinking ([docs/model-prep.md](docs/model-prep.md)); `LedgerArt/`, which draws the ledger's pictures and previews its pages; `PortraitArt/`,
  which makes the pictures for the walls; `dog.js`, the dog both draw.
- `Directory.Build.props` imports the engine's, so mods build with the game's settings (warnings are errors).
- `Directory.Build.rsp` stamps the engine references as the oldest Meitou release the mods support, equal to each `gameVersion` floor: the
  game refuses a mod referencing a newer engine stamp, and the submodule builds `1.0.0.0`
  ([versioning](https://github.com/TheIvoryDisaster/GutenStructure/blob/beta/docs/versioning.md)). The Meitou compatibility workflow checks the
  mods daily against new Meitou releases ([meitou compat](https://github.com/TheIvoryDisaster/GutenStructure/blob/beta/docs/meitou-compat.md)).

## Credits

The ledger's letters are drawn from IM Fell English (Igino Marini) and Nothing You Could Do (Kimberly Geswein), both under the SIL Open Font License.
The Dive, the House and the canopy are models from Jame's [Building Variety](https://steamcommunity.com/sharedfiles/filedetails/?id=3846561746), which
Jame put in the public domain. Have a look at [Jame's other mods](https://steamcommunity.com/id/thenamejame/myworkshopfiles/?appid=233860) too.

## Branches

PRs into `beta`; CI (build and tests) must pass. `beta` is promoted to `main` once tested in play, and production goes through a PR to
`release`. Each merge into `release` tags it `three-legged-bonedog-v<version>` and publishes the mod's zip (`.github/workflows/release.yml`) unless that
tag exists; `tools\Tag-Release.ps1` is the manual fallback.

- A new repo gets only `beta` from the template; its first push runs `.github/workflows/branches.yml`, which creates `main` and `release`
  from `beta` (without publishing anything). Run it by hand (Actions > Permanent branches) if a branch is ever missing.
- New-repository branch protections and permanent beta/main/release reviews: [docs/branch-policy.md](docs/branch-policy.md). Templates copy source; GutenStructure applies settings through reconciliation.
