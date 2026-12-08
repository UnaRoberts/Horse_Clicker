### my multiple ponies

horsing around and making an idle game // feed your horse hay\
horse will grow big and strong / horse can be entered into the race!\
win race? win money! money buys more horses\
have too many horses? well.. that's where things get interesting.\
\
dependencies : [raylib c#](https://github.com/raylib-cs/raylib-cs)\
languages : C#\
.Net10 // Visual Studio + JetBrains Rider

---

**Docs:** [Progression](docs/PROGRESSION.md) · [UML](docs/UML.md) · [Data schema](docs/DATA_SCHEMA.md)

- [How to play](#how-to-play)
- [Screens & controls](#screens--controls)
- [Architecture](#architecture)
- [Project layout](#project-layout)
- [Saving](#saving)
- [Design decisions we filled in](#design-decisions-we-filled-in-not-in-the-gdd-yet)

---

## How to play

```mermaid
flowchart LR
    A([Buy a horse]) --> B[Click the hay bale<br/>to gather hay]
    B --> C[Drag hay onto<br/>a hungry horse]
    C --> D[Horse grows<br/>Small → Medium → Large]
    D --> E[Race it<br/>win money by place]
    E --> F[Buy upgrades,<br/>more horses, stablehands]
    F --> B
    F --> G[Battle rival ranches<br/>LOTS of money... or death]
    G --> H([Conquer all 5<br/>territories = WIN])
    G --> F
```

1. **Home**: buy your first horse in the shop (right panel, *Horses* tab).
2. **Click the hay bale** (top of the middle strip) to gather hay.
3. **Drag hay from the bale onto a hungry horse** to feed it. Every hay = +1 Fitness.
   Horses grow Small → Medium (5 fitness) → Large (15 fitness). Max fitness is 40.
   After eating, a horse has to wait (Small 15s, Medium 10s, Large 5s).
4. **Race**: pick a horse and a league. Win money by place. Your horse then rests (30s for 1st … 10s for 5th).
5. **Upgrade**: bigger pen (↑ next to *Horses*), bigger barn (↑ next to *Hay*), a better pitchfork (*Farm* tab),
   and **stablehands** (*Hands* tab) who gather hay and feed horses for you, even while you're racing.
6. **Battle**: send up to 5 horses to attack a rival ranch. Win for LOTS of money and conquer the territory.
   Horses that fall are gone forever (so sad). Click the fallen horses afterwards to sell them for a little money.
7. **Conquer all 5 territories to win!**

Lost every horse and you're broke? An **"Adopt the stray"** button appears in the pen with a free pony, so you can never get stuck.

Full numbers and the territory ladder: **[docs/PROGRESSION.md](docs/PROGRESSION.md)**.

### Feeding (drag & drop)

```mermaid
flowchart LR
    Bale[(Hay bale)] -- click --> Gather["+hay<br/>(pitchfork level)"]
    Bale -- drag --> Drop{Dropped on<br/>a horse?}
    Drop -- no --> Nothing[nothing happens]
    Drop -- yes --> Check{Hungry?<br/>Have hay?}
    Check -- no --> Msg[message pops up]
    Check -- yes --> Fed["-1 hay, +1 fitness<br/>cooldown starts"]
```

### Racing

```mermaid
flowchart LR
    P[Pick a rested horse] --> L[Pick a league<br/>Paddock / County / Grand]
    L --> S[START RACE!<br/>pay entry fee]
    S --> C[3, 2, 1, GO!]
    C --> R[5 horses race<br/>speed = mph ± wobble]
    R --> Res[Results<br/>prize by place]
    Res --> Rest[Your horse rests<br/>10-30s]
```

### Battling

```mermaid
flowchart LR
    T[Pick a territory<br/>next one or a skirmish] --> Team[Pick up to 5 horses<br/>or 'Pick strongest']
    Team --> F[FIGHT!<br/>enemy = your team ± 1]
    F --> Auto[Horses charge and bite<br/>Power damage every 1s]
    Auto --> End{Who's left?}
    End -- you --> Win[Reward + territory]
    End -- them --> Lose[Defeat]
    Win --> Corpses[Click fallen horses<br/>for $3-12 each]
    Lose --> Corpses
```

---

## Screens & controls

```text
┌────────┬──────────────────────────────────┬────────┬──────────────────────┐
│ Home   │                                  │ [HAY]  │ Horses | Hands | Farm│
│        │       the pen                    │  +1    │──────────────────────│
│ Race   │   (your horses wander here)      │        │ Buy a horse          │
│        │                                  │  o     │  Earth      $50      │
│ Battle │                                  │ /|\    │  Unicorn    $250     │
│        │                                  │ / \    │  Pegasus    $600     │
│ $$$    │                                  │ hands  │                      │
│ $1240  │                                  │        │ Your horses (3/5)    │
│        │                                  │        │  Buttercup  [Sell]   │
│ Save   ├──────────────────────────────────┤        │  Comet      [Sell]   │
│Restart │ Horses: 3/5 ^   Hay: 37/60 ^ $$$ │        │                      │
└────────┴──────────────────────────────────┴────────┴──────────────────────┘
```

| Action | How |
|---|---|
| Gather hay | Click the hay bale |
| Feed a horse | Drag from the hay bale and drop on a horse |
| Pet a horse | Click it (<3) |
| See a horse's stats | Hover it |
| Upgrade pen / barn | Click the ↑ arrows in the bottom bar (hover for the price) |
| Sell a horse | *Horses* tab → **Sell**, then click again to confirm |
| Scroll lists | Mouse wheel |
| Save now | **Save** (bottom left) – it also autosaves |
| Start over | **Restart** twice |
| Cheats (Debug builds only) | **F9** +$1000 · **F10** +100 hay · **F11** conquer next territory |

---

## Architecture

The engine is a small, hand-made one on top of **raylib-cs**: a main loop, scenes, and components.

```mermaid
flowchart TB
    subgraph Entry
        Program["Program.cs<br/>window + main loop"]
    end
    subgraph Core["Engine/Core (the 'backend')"]
        Game["Game<br/>runs everything each frame"]
        GS[("GameState.Current<br/>money, hay, horses,<br/>upgrades, territory")]
        Bal["Balance<br/>all tuning numbers<br/>(read-only)"]
        Art["Art<br/>textures, colours"]
        Names[HorseNames]
    end
    subgraph Scenes["Engine/Scenes"]
        SM[SceneManager]
        Pen[PenScene]
        Race[RaceScene]
        Battle[BattleScene]
    end
    subgraph Objects["Engine/ObjectsAndEntities"]
        Horse
        RaceHorse
        BattleHorse
        StableHand
        Hay
    end
    subgraph UIL["Engine/Graphics/UI"]
        Sidebar
        Store
        UIH["UI / Toast / FloatingText"]
    end
    subgraph Util["Engine/Utility"]
        Input
        Save["SaveButton<br/>LoadGameFile<br/>RestartGameButton"]
    end
    Disk[("%APPDATA%\\MyMultiplePonies\\save.txt")]

    Program --> Game
    Game --> SM
    Game --> Sidebar
    Game -- "Tick() every frame" --> GS
    SM --> Pen & Race & Battle
    Pen --> Store
    Pen & Race & Battle --> GS
    GS --> Horse
    GS --> StableHand
    Race --> RaceHorse
    Battle --> BattleHorse
    GS -. reads .-> Bal
    Scenes -. reads .-> Bal
    Save <--> Disk
    Game --> Save
```

### Key ideas

| Idea | How it works |
|---|---|
| **One source of truth** | All progress lives in `GameState.Current`. Scenes only *show* it and call its methods (`TryFeed`, `TryBuyHorse`, `UpgradePen`, …). Scenes never change money or hay directly. |
| **Numbers live in one place** | Every price, stat and timer is in `Balance.cs`. Designers can rebalance without touching logic. |
| **Idle = always ticking** | `Game.Update()` calls `GameState.Tick()` every frame on *every* screen. Cooldowns count down and stablehands keep working while you race or battle. |
| **Scenes** | `SceneManager` holds Home/Race/Battle. Only the current one updates and draws. `OnEnter`/`OnExit` reset them; a scene can ask to switch by setting `RequestedScene`. |
| **Components & sprites** | `GameComponent → DrawableGameComponent → Sprite`. `Horse` (pen), `RaceHorse` and `BattleHorse` are all sprites. Race and battle horses point back to your real `Horse` through `Owner`. |
| **Immediate-mode UI** | `UI.Button(rect, label)` draws a button *and* returns `true` if it was clicked. Menus stay short. |
| **Feedback** | `Toast.Show()` for messages at the top, `FloatingText.Spawn()` for "+1", "-2", "<3". |
| **Art as ink** | `Art.LoadAll()` makes the white PNG backgrounds see-through and thickens the ASCII lines, so one picture can be tinted any colour. |
| **Saving** | Plain text `key: value` file outside the repo. Autosaves every 20s; stablehands earn hay while the game is closed. See [docs/DATA_SCHEMA.md](docs/DATA_SCHEMA.md). |

### One frame

```mermaid
sequenceDiagram
    participant Main as Program loop
    participant Game
    participant State as GameState
    participant Scene as Current scene
    Main->>Game: Update()
    Game->>State: Tick(dt) – cooldowns, stablehands
    Game->>Scene: Update(dt) – input, gameplay
    Game->>Game: autosave timer
    Main->>Game: Draw()
    Game->>Scene: Draw()
    Game->>Game: sidebar, toasts, popups
```

More diagrams (full class diagram, race/battle state machines, feeding sequence): **[docs/UML.md](docs/UML.md)**.

---

## Project layout

| File | What it does |
|---|---|
| `Program.cs` | Opens the 1100×660 window and runs the main loop. Saves on close. |
| `Engine/Game.cs` | Loads art and the save, runs the scene + sidebar, autosave, victory pop-up, debug cheats. |
| `Engine/Core/Balance.cs` | **Every tuning number** (prices, stats tables from the GDD, cooldowns, leagues, territories). Balance the game here. |
| `Engine/Core/GameState.cs` | Money, hay, horses, upgrades, stablehands, territory. `Tick()` runs every frame. |
| `Engine/Core/Art.cs` | Loads the PNGs and turns them into tintable "ink" (Earth brown, Unicorn purple, Pegasus blue, enemies red). |
| `Engine/Core/HorseNames.cs` | Silly names. Add more! |
| `Engine/Scenes/PenScene.cs` | Home: pen, hay bale, drag-to-feed, stablehands, bottom bar, stray-pony rescue. |
| `Engine/Scenes/RaceScene.cs` | Pick horse + league → countdown → race → results. |
| `Engine/Scenes/BattleScene.cs` | Pick territory + team → fight → corpses / rewards. |
| `Engine/Scenes/Scene.cs`, `SceneManager.cs` | Scene base class and switching. |
| `Engine/ObjectsAndEntities/Horse.cs` | A player horse: data + wandering around the pen. |
| `Engine/ObjectsAndEntities/RaceHorse.cs`, `BattleHorse.cs` | Horses inside a race / battle. |
| `Engine/ObjectsAndEntities/StableHand.cs` | A stablehand's work timer. |
| `Engine/ObjectsAndEntities/Feed/Hay.cs` | Hay you drag / hay flying from stablehands. |
| `Engine/Graphics/Sprite.cs` | Base class for anything drawn from a texture. |
| `Engine/Graphics/UI/Store.cs` | Right-hand shop with Horses / Hands / Farm tabs. |
| `Engine/Graphics/UI/Sidebar.cs` | Left bar: scene buttons, money, Save, Restart. |
| `Engine/Graphics/UI/UI.cs` | Buttons, bars, tooltips, `Toast`, `FloatingText`, stick figures. |
| `Engine/Utility/Input.cs` | Mouse helpers (`Clicked`, `Held`, `Released`, `ClickedOn`). |
| `Engine/Utility/SaveButton.cs` / `LoadGameFile.cs` / `RestartGameButton.cs` | Save, load (+ offline hay), restart. |
| `Engine/UNLOCKED.txt` | Example of the save file format. |
| `Assets/` | ASCII-art PNGs (horses, hay, pen, home, finish flag). |
| `docs/` | Progression, UML and data schema diagrams. |

Not used yet: `Animation.cs`, `AnimationManager.cs`, `HayBale.cs`, `TumbleWeed.cs` (ideas from the whiteboard: hay → tumbleweed → haybale).

---

## Saving

The game autosaves every 20 seconds, after every battle, and when you close it.

- Save file: `%APPDATA%\MyMultiplePonies\save.txt` (outside the repo, so it never gets committed; `.gitignore` also blocks `save.txt` just in case).
- Paste `%APPDATA%\MyMultiplePonies` into File Explorer to find it.
- **Restart** (bottom left, click twice) deletes it.
- Format and every key: [docs/DATA_SCHEMA.md](docs/DATA_SCHEMA.md).

---

## Design decisions we filled in (not in the GDD yet)

The GDD had a few blanks, so these were picked to make the loop work. Change them in `Balance.cs`!

- **Start:** $60 and 10 hay, enough for one Earth horse.
- **Horse prices:** Earth $50, Unicorn $250, Pegasus $600. Sell a horse back for half its price (+$2 per fitness).
- **What types do (GDD: "IDK yet???"):** battle stats come from the GDD table. In races Unicorns get +1 mph and Pegasus +2.5 mph. Pegasus also fly into battle 35% faster.
- **Race speed:** Small 20, Medium 24, Large 28 mph (from the whiteboard's 25–30 mph gallop), +0.1 mph per fitness.
- **Leagues:** Paddock Derby (free, rivals 18–24 mph), County Cup ($40 entry, 23–29 mph), Grand Stakes ($150 entry, 28–33.5 mph).
- **Pen sizes (GDD 5.1 was blank):** 3 → 5 → 8 → 12 → 16 horses.
- **Stablehands:** up to 6. One shared rank (Rookie → Seasoned → Expert → Master) makes all of them faster at feeding and gathering (GDD: "the higher the tier, the faster they go").
- **Territory (GDD 3.3 was blank):** 5 rival ranches to conquer in order, each with bigger/more magical enemies and a bigger reward. Re-fighting a conquered one pays 25%.
- **Fitness in battle:** +1 HP for every 15 fitness, so feeding matters for battles too.
- **Stray pony:** if you have no horses and less than $50, a free Small Earth horse is offered so you can't get stuck.
