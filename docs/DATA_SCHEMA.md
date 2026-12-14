# Data Schema – My Multiple Ponies

The game keeps its data in two places:

1. **Save data**, which changes as you play: `GameState` in memory, saved to one of 6 save-slot files (`saves/slot1.txt` … `slot6.txt`) on disk.
2. **Game design data**, which is fixed: `Balance.cs` (prices, stat tables, leagues, territories).

- [1. Entity relationship diagram](#1-entity-relationship-diagram)
- [2. Save file location & format](#2-save-file-location--format)
- [3. Save file keys](#3-save-file-keys)
- [4. Horse record](#4-horse-record)
- [5. Runtime-only data (not saved)](#5-runtime-only-data-not-saved)
- [6. Design data (Balance.cs)](#6-design-data-balancecs)
- [7. Settings & runs files](#7-settings--runs-files)
- [8. Load / save rules](#8-load--save-rules)

---

## 1. Entity relationship diagram

```mermaid
erDiagram
    GAMESTATE ||--o{ HORSE : owns
    GAMESTATE ||--o{ GRAVE : "remembers the dead"
    GAMESTATE ||--o{ STABLEHAND : employs
    GAMESTATE }o--|| PEN_LEVEL : "PenLevel indexes"
    GAMESTATE }o--|| PITCHFORK_LEVEL : "PitchforkLevel indexes"
    GAMESTATE }o--|| STABLEHAND_TIER : "StablehandTier indexes"
    GAMESTATE }o--o{ TERRITORY : "TerritoriesConquered counts"
    HORSE }o--|| HORSE_STATS : "Type + Size look up"
    RACE ||--|{ LEAGUE : "uses one"
    RACE }o--|| HORSE : "entered by"

    GAMESTATE {
        string playerName
        string ranchName
        long money
        double hay
        int penLevel "0-4"
        int pitchforkLevel "0-4"
        int stablehandTier "0-3"
        int territoriesConquered "0-5"
        bool hasSeenVictory
        bool tutorialsOff
        string tutorials "comma list"
        int racesRun
        int racesWon
        int battlesWon
        int battlesLost
        int horsesLost
        int horsesBought
        int enemiesKilled
        double totalHayGathered
        long raceEarnings
        string leaguesWon "1,0,1"
        string autoRace "0-3 lines: horse|league|races|net|exhausted|sprint|sprintRaces"
        long totalEarned
        long lastSaved "unix seconds"
    }
    HORSE {
        string name "unique-ish, no pipe char"
        enum type "Earth Unicorn Pegasus Alicorn"
        enum size "Small Medium Large"
        int fitness "0-40"
    }
    GRAVE {
        string name
        enum type
        enum size
        int fitness
        string place "territory or league"
        string cause
        double runSeconds
    }
    STABLEHAND {
        float workTimer "runtime only"
    }
    HORSE_STATS {
        enum type PK
        enum size PK
        int health
        int power
        float feedCooldown
        float baseMph
    }
    PEN_LEVEL {
        int level PK
        int capacity
        long cost
    }
    PITCHFORK_LEVEL {
        int level PK
        int hayPerClick
        long cost
    }
    STABLEHAND_TIER {
        int tier PK
        string name
        long cost
        float feedDelay
        float hayPerSecond
    }
    TERRITORY {
        int index PK
        string name
        long reward
        intarray sizeWeights
        float magicChance
    }
    LEAGUE {
        int index PK
        string name
        long entryFee
        float minMph
        float maxMph
        longarray payouts
    }
    RACE {
        int place "runtime only"
    }
```

The upper-case tables other than `GAMESTATE`, `HORSE` and `STABLEHAND` are **lookup tables in `Balance.cs`**. They are not saved; the save only stores the level/index.

---

## 2. Save file location & format

| | |
|---|---|
| Windows path | `%APPDATA%\MyMultiplePonies\saves\slot1.txt` … `slot6.txt` (e.g. `C:\Users\logan\AppData\Roaming\MyMultiplePonies\saves\slot1.txt`) |
| Fallback | `<game folder>\MyMultiplePonies\saves\…` if AppData isn't available |
| Slots | 6 (`SaveSlots.Count`). `SaveSlots.Current` is the slot being played; `SaveButton` always writes that one. An old single `save.txt` is moved into the first empty slot on start-up. |
| In git? | **No.** It's outside the repo, and `.gitignore` also lists `MyMultiplePonies/`, `save.txt`, `save.txt.tmp` |
| Format | Plain text, one `key: value` per line (same style as `Engine/UNLOCKED.txt`) |
| Numbers | Invariant culture (`.` for decimals, whatever the PC's language) |
| Written by | `SaveButton.Save()`: autosave every 20s, after every battle, on Save click, on window close |
| Read by | `LoadGameFile.Load()`: peeked at by the title screen for every slot, loaded for real when you pick one |
| Safe write | Writes `slotN.txt.tmp` first, then renames it over `slotN.txt` (a crash can't corrupt the old save) |

Example:

```text
playerName: unknown
ranchName: Sparkle Ranch
money: 1240
hayNumOwned: 37.25
penLevel: 1
pitchforkLevel: 1
stableHandNumOwned: 2
stableHandTier: 0
territoriesConquered: 1
hasSeenVictory: False
tutorialsOff: False
tutorials: welcome,fedHorse,race,raced
racesRun: 14
racesWon: 6
battlesWon: 1
battlesLost: 0
horsesLost: 1
totalEarned: 2210
lastSaved: 1796702318
horse: Buttercup|Earth|Large|22
horse: Comet|Pegasus|Medium|7
```

---

## 3. Save file keys

| Key | Type | Valid range | Default (new game) | Meaning |
|---|---|---|---|---|
| `playerName` | string | any | `unknown` | Not used yet |
| `ranchName` | string | 1–20 chars, no `\|` | typed on New Game | Shown on the save slots. Old saves without it show as "Ranch N" (N = slot) |
| `money` | long | ≥ 0 | 60 | Dollars in the wallet |
| `hayNumOwned` | double | ≥ 0 (no limit) | 10 | Hay. Fractional because stablehands gather fractions per frame |
| `penLevel` | int | 0–5 | 0 | Index into `Balance.PenCapacity` (3/5/8/12/16/25) |
| `hayCapLevel` | int | (ignored) | – | Old saves only: the barn limit was removed, so this is skipped when loading |
| `pitchforkLevel` | int | 0–4 | 0 | Index into `Balance.HayPerClick` (1/2/3/5/8) |
| `stableHandNumOwned` | int | 0–6 | 0 | How many `StableHand` objects to create |
| `stableHandTier` | int | 0–3 | 0 | Rookie / Seasoned / Expert / Master |
| `territoriesConquered` | int | 0–5 | 0 | Territories 0..n-1 are conquered. 5 = game won |
| `hasSeenVictory` | bool | True/False | False | So the "YOU WIN" pop-up only shows once |
| `tutorialsOff` | bool | True/False | Settings > Tutorials | "Skip tutorials" was pressed on this ranch. Saves without tutorial keys (made before tutorials existed) load as True |
| `tutorials` | list | comma-separated | (empty) | Tutorial pop-ups seen / steps done on this ranch: `welcome`, `fedHorse`, `penFull`, `penUpgraded`, `race`, `raced`, `battle`, `fought` (see `Tutorial.cs`) |
| `racesRun` | int | ≥ 0 | 0 | Stat |
| `racesWon` | int | ≥ 0 | 0 | Stat |
| `battlesWon` | int | ≥ 0 | 0 | Stat |
| `battlesLost` | int | ≥ 0 | 0 | Stat |
| `horsesLost` | int | ≥ 0 | 0 | Stat (horses that died in battle or auto-racing) |
| `horsesBought` | int | ≥ 0 | 0 | Stat (horses bought in the shop this run; strays don't count) |
| `enemiesKilled` | int | ≥ 0 | 0 | Stat (rival horses killed in battle). Missing in older saves = 0 |
| `totalHayGathered` | double | ≥ 0 | 0 | All hay ever gathered on this ranch (for the "Hay Baron" achievement) |
| `raceEarnings` | long | ≥ 0 | 0 | All race prize money on this ranch (for "Track Tycoon") |
| `leaguesWon` | list | e.g. `1,0,1` | `0,0,0` | Which leagues you've won at least once (Paddock, County, Grand). All 1 = auto-race unlocked |
| `autoRace` | record | 0–3 lines, one per busy league | – | `horseIndex\|league\|races\|net$\|exhausted\|sprint\|sprintRaces`. `horseIndex` = position among the `horse:` lines, `league` = which slot. Older saves have one line without the last two fields (sprint off). |
| `totalEarned` | long | ≥ 0 | 0 | Stat (all money ever earned) |
| `runSeconds` | double | ≥ 0 | 0 | Play time since New Game (the speedrun clock; stops when you win) |
| `runNumber` | int | ≥ 1 | next number | Which New Game this is (shown as "Run #003"). Old saves without it become the latest number. |
| `lastSaved` | long | unix seconds | – | Used to work out offline hay |
| `horse` | record | 0–25 lines | none | One line per horse, see below |
| `grave` | record | any number | none | One line per dead horse: `name\|type\|size\|fitness\|place\|cause\|runSeconds` (shown in the Graveyard) |

Unknown keys are ignored, missing keys keep their default, and out-of-range levels are clamped. That means older or newer save files still load.

---

## 4. Horse record

```text
horse: <Name>|<Type>|<Size>|<Fitness>
```

| Field | Type | Values | Notes |
|---|---|---|---|
| Name | string | any text without `\|` | `\|` is stripped when saving |
| Type | enum `HorseType` | `Earth`, `Unicorn`, `Pegasus`, `Alicorn` | Decides colour, HP/Power table, speed bonus |
| Size | enum `HorseSize` | `Small`, `Medium`, `Large` | Saved separately so a future "shrink" mechanic wouldn't break saves |
| Fitness | int | 0–40 | +1 per feed. A feed costs `Balance.HayPerFeed(type)` hay: Earth 1, Unicorn 2, Pegasus 3, Alicorn 4 |

Everything else about a horse is **worked out** from these four fields:

| Derived value | Formula |
|---|---|
| `MaxHealth` | `Balance.Health(type, size) + fitness / 15` |
| `Power` | `Balance.Power(type, size)` |
| `SpeedMph` | `BaseSpeedMph(size) + TypeSpeedBonusMph(type) + fitness × 0.1` |
| `SellPrice` | `HorsePrice(type) × 0.5 + fitness × 2` |
| Sprite width | 85 / 110 / 140 px by size |

---

## 5. Runtime-only data (not saved)

These reset when the game restarts:

| Data | Where | Why it's not saved |
|---|---|---|
| `Horse.FeedCooldown`, `Horse.RestCooldown` | `Horse` | Short timers (≤ 30s), so not worth saving |
| Horse position / walking direction | `Horse` | Horses are placed randomly in the pen on load |
| `StableHand.WorkTimer` | `StableHand` | Short timer |
| Current race (racers, places) | `RaceScene` | Leaving mid-race forfeits it anyway |
| Current battle (fighters, HP, corpses) | `BattleScene` | A battle always finishes before saving |
| Toasts, floating text, flying hay | `Toast`, `FloatingText`, `PenScene` | Just visuals |

---

## 6. Design data (Balance.cs)

Fixed numbers, grouped by area. See [PROGRESSION.md](PROGRESSION.md) for all the values.

| Group | Members |
|---|---|
| Start | `StartingMoney`, `StartingHay` |
| Horses | `HorsePrice()`, `Health()`, `Power()`, `FeedCooldown()`, `HayPerFeed()`, `BaseSpeedMph()`, `TypeSpeedBonusMph()`, `MphPerFitness`, `FitnessForMedium`, `FitnessForLarge`, `MaxFitness`, `SpriteWidth()`, `SellBackFraction`, `FitnessBonusHp()` |
| Pen & hay | `PenCapacity[]`, `PenUpgradeCost[]`, `HayPerClick[]`, `PitchforkCost[]` |
| Stablehands | `MaxStablehands`, `StablehandHireCost()`, `StablehandTierNames[]`, `StablehandTierCost[]`, `StablehandFeedDelay[]`, `StablehandHayPerSecond[]` |
| Races | `PixelsPerMph`, `RaceRestSeconds[]`, `RestSnackSeconds`, `RestSnackCost()`, `AutoRaceBreakSeconds`, `AutoRaceDeathChance`, `AutoRaceSprintBreakSeconds`, `SprintStartRisk`, `SprintRiskPerRace`, `SprintRisk()`, `AutoRaceSnackCost()`, `Leagues[]` (`League` records) |
| Battles | `AllHorses`, `BattleMoveSpeed`, `AttackInterval()`, `HasWings()`, `PegasusMoveBonus`, `SkirmishRewardFraction`, `CorpseValue()`, `Territories[]` (`Territory` records, incl. `MinEnemies`, `MaxEnemies`, `EnemyBonusHp`) |
| Achievements | `AchievementHay`, `AchievementRaceMoney` |

---

## 7. Settings & runs files

`achievements.txt` (below), `runs.txt` and `settings.txt` all sit in the `MyMultiplePonies` folder (next to the `saves` folder), are **shared by all 6 save slots**, and are **not** wiped by New Game or Delete.

**`runs.txt`** – every finished game (New Game → winning the final battle), used by **Stats** on the title screen:

```text
runsStarted: 3
run: 2026-12-08 15:04|2745.3|2|Sparkle Ranch
runHorse: Buttercup|Earth|Large|survived
runHorse: Comet|Pegasus|Large|fell
```

| Line | Fields |
|---|---|
| `runsStarted:` | how many New Games have ever been started (the next one gets this + 1) |
| `run:` | date (`yyyy-MM-dd HH:mm`, local) `\|` play-time seconds `\|` run number `\|` ranch name (older lines have no name) |
| `runHorse:` | name `\|` type `\|` size `\|` `survived` or `fell` (belongs to the `run:` above it) |

**`achievements.txt`** – one line per unlocked achievement (ids are in `Engine/Core/Achievements.cs`):

```text
achievement: hay10k|2026-12-10 14:32
achievement: race10k|2026-12-11 09:05
```

**`settings.txt`**:

| Key | Type | Default | Meaning |
|---|---|---|---|
| `fullscreen` | bool | False | Borderless fullscreen (the 1100×660 game is zoomed to fit) |
| `showFps` | bool | False | Draw the frame rate |
| `autosave` | bool | True | Save every 20 seconds while playing |
| `confirmSell` | bool | True | Selling a horse needs a second click |
| `tutorials` | bool | True | New games start with the tutorial pop-ups |

## 8. Load / save rules

The app opens on the title screen. It only *peeks* at the 6 slots to fill the Load Game list. Nothing is saved until you pick a ranch to load or start a new one.

```mermaid
flowchart TD
    Start([Load Game: slot N clicked]) --> Exists{slotN.txt exists?}
    Exists -- no --> New[new GameState<br/>$60, 10 hay]
    Exists -- yes --> Parse[Read each 'key: value' line]
    Parse --> Bad{Parse error?}
    Bad -- yes --> New
    Bad -- no --> Clamp[Clamp levels to valid ranges<br/>build Horses + StableHands]
    Clamp --> Offline{Has stablehands<br/>and lastSaved?}
    Offline -- yes --> Hay["Add hay for time away<br/>(max 24h, no storage limit)"]
    Offline -- no --> Play
    Hay --> Play([Play])
    New --> Play

    Play --> Auto[Every 20s / after battle /<br/>Save button / window closed]
    Auto --> Tmp[Write slotN.txt.tmp] --> Swap[Rename over slotN.txt]
    Play --> Menu[Menu button] --> SaveMenu[Save] --> Title([Title screen])
    Title --> NewGame["New Game: pick slot N<br/>(confirm if full), name the ranch"] --> Delete[Delete slotN.txt] --> New
    Title --> DeleteBtn["Delete (confirmed)"] --> DeleteFile[Delete slotN.txt] --> Title
```
