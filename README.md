### my multiple ponies

horsing around and making an idle game // feed your horse hay\
horse will grow big and strong / horse can be entered into the race!\
win race? win money! money buys more horses\
have too many horses? well.. that's where things get interesting.\
\
dependencies : [raylib c#](https://github.com/raylib-cs/raylib-cs)\
languages : C#\
.Net10 // Visual Studio + JetBrains Rider
<img width="1083" height="685" alt="Screenshot 2026-12-08 092846" src="https://github.com/user-attachments/assets/3dc7a165-3f44-4f9a-ba0f-d2980484e9e9" />


---

**Docs:** [Progression](docs/PROGRESSION.md) · [UML](docs/UML.md) · [Data schema](docs/DATA_SCHEMA.md)

- [How to play](#how-to-play)
- [Screens & controls](#screens--controls)
- [Architecture](#architecture)
- [Project layout](#project-layout)
- [Saving](#saving)
- [Design decisions we filled in](#design-decisions-we-filled-in-not-in-the-gdd-yet)
- [Credits](#credits)

---

## How to play

When you open the game you land on the **title screen**. It shows a random horse from the ranch you played last, big, with its name (or a plain horse if you have no save), plus Load Game, New Game, Stats, Achievements, Settings, Credits and Quit.

There are **6 save slots**. **Load Game** lists your saved ranches (name, money, horses, territories, time); click one to play it, or **Delete** it (asks first). **New Game** lets you pick a slot (an empty one, or a full one to start over there, which asks first) and then **name your ranch**. Your best times in Stats are shared by every slot.

```mermaid
flowchart LR
    T([Title screen]) -- "Load Game<br/>(pick 1 of 6 slots)" --> Ranch[Your saved ranch]
    T -- "New Game<br/>(pick a slot, name your ranch)" --> Fresh["Fresh ranch<br/>(asks first if the slot is full)"]
    T -- Settings --> S["Fullscreen, Autosave,<br/>Confirm sell, Show FPS,<br/>Tutorials"]
    T -- Credits --> C[The team]
    Ranch -- "Menu button (saves)" --> T
    Fresh -- "Menu button (saves)" --> T
```

```mermaid
flowchart LR
    A([Buy a horse]) --> B[Click the hay bale<br/>to gather hay]
    B --> C[Drag hay onto<br/>a hungry horse]
    C --> D[Horse grows<br/>Small → Medium → Large]
    D --> E[Race it<br/>win money by place]
    E --> F[Buy upgrades,<br/>more horses, stablehands]
    F --> B
    F --> G[Battle rival ranches<br/>LOTS of money... or death]
    G --> H(["Conquer territory 5<br/>(The Glue Factory) = WIN"])
    G --> F
```

**Tutorials:** a new game walks you through the first steps with pop-ups: how to feed your horse (right away),
how to upgrade the pen when it's full (or go race for money if you can't afford it), how racing works (first visit to Race),
and how battles work and how to win the game (first visit to Battle). After each pop-up a pulsing pointer shows exactly what to click
until you've done it. **Skip tutorials** on any pop-up turns them off for that ranch; *Settings > Tutorials* decides whether new games get them.

1. **Home**: buy your first horse in the shop (right panel, *Horses* tab).
2. **Click the hay bale** (top of the middle strip) to gather hay.
3. **Drag hay from the bale onto a hungry horse** to feed it. Every feed = +1 Fitness. Earth horses eat 1 hay per feed, Unicorns 2, Pegasi 3, Alicorns 4.
   Each type has a job: **Earth** has the most health, **Unicorns** hit hardest, **Pegasi** are fastest, and the expensive **Alicorn** has Unicorn damage + Pegasus speed but the weakest health.
   Horses grow Small → Medium (5 fitness) → Large (15 fitness). Max fitness is 40.
   After eating, a horse has to wait (Small 15s, Medium 10s, Large 5s).
4. **Race**: pick a horse and a league. Win money by place. Your horse then rests (30s for 1st … 10s for 5th).
   **Hay snack:** drop hay on a resting horse (or press its snack button on the race screen) to take 10s off its rest.
   A snack costs 10 hay for an Earth horse, 20 for a Unicorn, 30 for a Pegasus, 40 for an Alicorn.
5. **Upgrade**: bigger pen and a better pitchfork (*Farm* tab),
   and **stablehands** (*Hands* tab) who gather hay and feed horses for you, even while you're racing.
   **Auto-race** (mid-game): once you've **won** every league once, you can enroll **one horse in each league** (up to 3 at once) under the START RACE button.
   Each races its league on a loop (watch them on the three little tracks at the bottom of the pen) and earns money while you do other things.
   Each race costs the entry fee, then a stablehand brings a hay snack (10 / 20 / 30 / 40 hay).
   No stablehand or not enough hay = **exhausted**: the game stops and asks you to pull it out.
   Keep it racing exhausted and every race has a **50% chance it dies**.
   **Sprint** (button on its track): breaks drop from 12s to 4s, but every sprint race has a **33% chance the horse dies**, +2% after every sprint race, until you pull it out to rest.
6. **Battle**: send a team to attack a rival ranch. Win for LOTS of money and conquer the territory.
   Each territory needs a different team size: 1–5, 1–5, **5–8**, **10–12**, and **15+** for the last one.
   Each rival ranch has its own army size (1–2, 4–5, 7–9, 12–14, 16–20), so **bringing more horses really helps**.
   Horses that fall are gone forever (so sad): their names stay on their bodies and are listed after the fight, and they go to the **Graveyard**. Afterwards, click the fallen horses (or **Sell all horse corpses**) for a little money.
   If your whole herd died but you can afford a new horse, a pop-up offers you one right there.
7. **Win the game:** conquer the last territory, **The Glue Factory** (15+ horses). The battle banner says you conquered it,
   then a **YOU WON THE GAME!** pop-up shows your time and stats, with **Play again** (a fresh ranch) or **Keep playing**.
   Sending every horse you own into any battle asks "Risk it all?" first: leave one behind as a witness
   and you can always keep playing, but risk it all and you could lose everything.
8. **Beat your time:** a clock (sidebar) runs from New Game until you win. Your fastest runs, and the horses that rode in them,
   are on the title screen under **Stats**.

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
    Check -- yes --> Fed["-1/2/3 hay (Earth/Unicorn/Pegasus)<br/>+1 fitness, cooldown starts"]
```

### Racing

```mermaid
flowchart LR
    P[Pick a rested horse] --> L[Pick a league<br/>Paddock / County / Grand]
    L --> S[START RACE!<br/>pay entry fee]
    S --> C[3, 2, 1, GO!<br/>1.5 seconds]
    C --> R[5 horses race<br/>speed = mph ± wobble]
    R -- "Skip >> (after your first race)" --> Res
    R --> Res[Results<br/>prize by place]
    Res --> Rest[Your horse rests<br/>10-30s]
    Rest -- "hay snack: -10s<br/>(10 / 20 / 30 hay)" --> Rest
```

### Battling

```mermaid
flowchart LR
    T[Pick a territory<br/>next one or a skirmish] --> Team["Pick a team (1-5, 5-8, 10-12, 15+)<br/>or 'Pick strongest'"]
    Team --> All{Sending EVERY<br/>horse you own?}
    All -- yes --> Pop["'Risk it all?' pop-up<br/>risk it / leave one behind / go back"]
    All -- no --> F
    Pop --> F[FIGHT!<br/>rival army: fixed size per territory]
    F --> Auto[Horses charge and bite<br/>Power damage every 1s<br/>winged horses every 0.75s]
    Auto -- "Skip >>" --> End
    Auto --> End{Who's left?}
    End -- you --> Win["Reward + territory<br/>(Glue Factory = YOU WIN, time saved)"]
    End -- them --> Lose[Defeat]
    Win --> Corpses["Click fallen horses ($3-12 each)<br/>or 'Sell all horse corpses'"]
    Lose --> Corpses
    Corpses --> Grave[Fallen horses go to the Graveyard]
    Corpses -- "your whole herd died<br/>and you have $50+" --> Oops["'YOU KILLED ALL YOUR HORSES ;-;'<br/>pick a new wee baby horse"]
```

---

## Screens & controls

```text
┌────────┬──────────────────────────────────┬────────┬──────────────────────┐
│ Home   │                                  │ [HAY]  │ Horses | Hands | Farm│
│        │       the pen                    │  37    │──────────────────────│
│ Race   │   (your horses wander here)      │        │ Buy a horse          │
│        │                                  │  o     │  Earth      $50      │
│ Battle │                                  │ /|\    │  Unicorn    $250     │
│        │                                  │ / \    │  Pegasus    $600     │
│ STATS  │                                  │ hands  │                      │
│ $1240  │                                  │        │ Your horses (3/5)    │
│ Dead 1 │                                  │        │  Buttercup  [Sell]   │
│ Save   ├──────────────────────────────────┤  3/5   │  Comet      [Sell]   │
│ Menu   │ Star  [auto-race mini track] Pull│ $1240  │                      │
└────────┴──────────────────────────────────┴────────┴──────────────────────┘
```

| Action | How |
|---|---|
| Gather hay | Click the hay bale |
| Feed a horse | Drag from the hay bale and drop on a horse |
| Pet a horse | Click it (<3) |
| See a horse's stats | Hover it |
| Upgrade the pen | *Farm* tab → **Pen** |
| Auto-race a horse | Win every league once, then Race → pick a rested horse + league → **Auto-race the …** (one horse per league) |
| Sprint an auto-racer | **Sprint** on its track at the bottom of the pen (33%+ death risk per race) |
| Stop auto-racing | **Pull out** on the track at the bottom of the pen (or on the Race screen) |
| Sell a horse | *Horses* tab → **Sell**, then click again to confirm |
| Sell every horse at home | *Horses* tab → **Sell all**, then **Sure?** |
| See who died | Click **Dead** in the sidebar stats, or **Esc** → **Graveyard** |
| Scroll lists | Mouse wheel |
| Save now | **Ctrl+S** or **Save** (bottom left) – it also autosaves |
| Pause | **Esc** (Resume / Save / Graveyard / Main Menu) |
| Back to the title screen | **Menu** (bottom left) – saves first |
| Start over | **Menu** → **New Game** → pick a slot → name your ranch |
| Delete a save | **Menu** → **Load Game** → **Delete** next to the ranch → *Yes, delete it* |
| Retreat from a battle | **Retreat** (bottom right during a fight) |
| Skip to the end of a battle | **Skip >>** (next to Retreat; same result, just instant) |
| Achievements | Title screen → **Achievements** |
| Fullscreen / autosave / FPS | Title screen → **Settings** (the window can also be resized by dragging) |
| Cheats (Debug builds only) | **F9** +$1000 · **F10** +100 hay · **F11** conquer next territory |

---

## Architecture

The engine is a small, hand-made one on top of **raylib-cs**: a main loop, scenes, and components.

```mermaid
flowchart TB
    subgraph Entry
        Program["Program.cs<br/>window + main loop<br/>scales 1100x660 to fit"]
    end
    subgraph Title["Title screen"]
        TS["TitleScreen<br/>Load / New / Settings / Credits"]
        Set["Settings<br/>settings.txt"]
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
    Disk[("%APPDATA%\\MyMultiplePonies\\saves\\slot1-6.txt")]

    Program --> Game
    Game -- "until Load/New" --> TS
    TS --> Set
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
| **One source of truth** | All progress lives in `GameState.Current`. Scenes only *show* it and call its methods (`TryFeed`, `TrySnack`, `TryBuyHorse`, `UpgradePen`, …). Scenes never change money or hay directly. |
| **Numbers live in one place** | Every price, stat and timer is in `Balance.cs`. Designers can rebalance without touching logic. |
| **Idle = always ticking** | `Game.Update()` calls `GameState.Tick()` every frame on *every* screen. Cooldowns count down and stablehands keep working while you race or battle. |
| **Scenes** | `SceneManager` holds Home/Race/Battle. Only the current one updates and draws. `OnEnter`/`OnExit` reset them; a scene can ask to switch by setting `RequestedScene`. |
| **Components & sprites** | `GameComponent → DrawableGameComponent → Sprite`. `Horse` (pen), `RaceHorse` and `BattleHorse` are all sprites. Race and battle horses point back to your real `Horse` through `Owner`. |
| **Immediate-mode UI** | `UI.Button(rect, label)` draws a button *and* returns `true` if it was clicked. Menus stay short. |
| **Feedback** | `Toast.Show()` for messages at the top, `FloatingText.Spawn()` for "+1", "-2", "<3". |
| **Art as ink** | `Art.LoadAll()` makes the white PNG backgrounds see-through and thickens the ASCII lines, so one picture can be tinted any colour. |
| **Title screen first** | `Game` starts in "title mode": nothing ticks or saves until you pick Load Game or New Game, so the title screen can never overwrite your save. **Menu** saves and goes back. |
| **One fixed canvas** | Everything is laid out on a 1100×660 canvas (`Game.ScreenWidth/ScreenHeight`, never `Raylib.GetScreenWidth()`). `Program.cs` zooms it with a `Camera2D` to fit any window size or fullscreen, and remaps the mouse to match. Use `UI.BeginClip()` instead of `BeginScissorMode`. |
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
| `Program.cs` | Opens the (resizable) window, runs the main loop, zooms the 1100×660 game to fit. Saves on close. |
| `Engine/Game.cs` | Title screen ↔ playing, runs the scene + sidebar, autosave, victory pop-up, debug cheats. |
| `Engine/Scenes/TitleScreen.cs` | Title screen: one of your horses shown big, Load / New / Settings / Credits / Quit. Title text is `TitleScreen.Title`. |
| `Engine/Core/Settings.cs` | Fullscreen, Autosave, Confirm sell, Show FPS, Tutorials. Saved to `settings.txt` next to the save. |
| `Engine/Graphics/UI/Tutorial.cs` | New-game tutorials: a pop-up the first time something comes up (start, pen full, first Race tab, first Battle tab), then a pulsing "click here" pointer until you do it. Progress is saved per ranch. |
| `Engine/Core/Balance.cs` | **Every tuning number** (prices, stats tables from the GDD, cooldowns, leagues, territories). Balance the game here. |
| `Engine/Core/GameState.cs` | Money, hay, horses, upgrades, stablehands, territory. `Tick()` runs every frame. |
| `Engine/Core/Art.cs` | Loads the PNGs and turns them into tintable "ink" (Earth brown, Unicorn pink, Pegasus blue, Alicorn purple, enemies red). |
| `Engine/Core/HorseNames.cs` | Picks horse names from the text files below (no duplicates; adds a number if it runs out). |
| `Assets/Names/HorseNames.txt` | **Your horses' names**, one per line. Add more! (also used for race rivals) |
| `Assets/Names/EnemyNames.txt` | Battle enemies' names, one per line. |
| `Engine/Scenes/PenScene.cs` | Home: pen, hay bale (+ hay count), drag-to-feed, stablehands, horses + money, auto-race track, stray-pony rescue. |
| `Engine/Core/AutoRace.cs` / `Engine/Graphics/UI/AutoRaceTrack.cs` | Auto-race: one slot per league (`GameState.AutoRaces`), the looping race, snacks, exhaustion + 50% death, Sprint mode (33% +2%/race); and the three mini tracks drawn at the bottom of the pen. |
| `Engine/Core/Achievements.cs` | The achievement list, unlock checks (every frame) and `achievements.txt`. |
| `Engine/Scenes/RaceScene.cs` | Pick horse + league → countdown → race → results. |
| `Engine/Scenes/BattleScene.cs` | Pick territory + team → fight → corpses / rewards. |
| `Engine/Scenes/Scene.cs`, `SceneManager.cs` | Scene base class and switching. |
| `Engine/ObjectsAndEntities/Horse.cs` | A player horse: data + wandering around the pen. |
| `Engine/ObjectsAndEntities/RaceHorse.cs`, `BattleHorse.cs` | Horses inside a race / battle. |
| `Engine/ObjectsAndEntities/StableHand.cs` | A stablehand's work timer. |
| `Engine/ObjectsAndEntities/Feed/Hay.cs` | Hay you drag / hay flying from stablehands. |
| `Engine/Graphics/Sprite.cs` | Base class for anything drawn from a texture. |
| `Engine/Graphics/UI/Store.cs` | Right-hand shop with Horses / Hands / Farm tabs. |
| `Engine/Graphics/UI/Sidebar.cs` | Left bar: scene buttons (Home.png, Finish_Line.png, drawn swords), a stats panel for the run (money, hay, time, territories won, horses bought / dead / killed, races / battles won; click **Dead** for the graveyard), Save, Menu. |
| `Engine/Graphics/UI/UI.cs` | Buttons, bars, tooltips, `Toast`, `FloatingText`, stick figures. |
| `Engine/Utility/Input.cs` | Mouse helpers (`Clicked`, `Held`, `Released`, `ClickedOn`). |
| `Engine/Utility/SaveButton.cs` / `LoadGameFile.cs` / `RestartGameButton.cs` | Save, load (+ offline hay), wipe for New Game. |
| `Engine/Utility/SaveSlots.cs` | The 6 save slots: which one is being played, file paths, ranch names, delete, moving an old `save.txt` into slot 1. |
| `Engine/UNLOCKED.txt` | Example of the save file format. |
| `Assets/` | ASCII-art PNGs (horses, hay, pen, home, finish flag). |
| `docs/` | Progression, UML and data schema diagrams. |

Not used yet: `Animation.cs`, `AnimationManager.cs`, `HayBale.cs`, `TumbleWeed.cs` (ideas from the whiteboard: hay → tumbleweed → haybale).

---

## Saving

The game autosaves every 20 seconds, after every battle, and when you close it.

- 6 save slots: `%APPDATA%\MyMultiplePonies\saves\slot1.txt` … `slot6.txt` (outside the repo, so they never get committed).
- An old single `save.txt` from before save slots is moved into slot 1 automatically.
- Paste `%APPDATA%\MyMultiplePonies` into File Explorer to find them.
- **New Game** in a full slot replaces it, and **Delete** removes it (both ask first).
- Settings (`settings.txt`) and best times (`runs.txt`) are shared by every slot, so a new game keeps them.
- Format and every key: [docs/DATA_SCHEMA.md](docs/DATA_SCHEMA.md).

---

## Design decisions we filled in (not in the GDD yet)

The GDD had a few blanks, so these were picked to make the loop work. Change them in `Balance.cs`!

- **Start:** $60 and 10 hay, enough for one Earth horse.
- **Horse prices:** Earth $50, Unicorn $250, Pegasus $600, Alicorn $2,500. Sell a horse back for half its price (+$2 per fitness).
- **What types do (GDD: "IDK yet???"):** after playtesting, each type got a job: Earth = most health, Unicorn = most damage, Pegasus = fastest (+3 mph in races, flies in 50% faster and bites every 0.75s), Alicorn = Unicorn damage + Pegasus speed (+4 mph) with the weakest health. The battle table started from GDD 3.1 and was changed; see PROGRESSION.md.
- **Enemy armies:** each territory has a fixed army size instead of "your team ±1", so more horses = better odds.
- **Achievements, graveyard, sprinting:** added from playtest notes.
- **Race speed:** Small 20, Medium 24, Large 28 mph (from the whiteboard's 25–30 mph gallop), +0.1 mph per fitness.
- **Leagues:** Paddock Derby (free, rivals 18–24 mph), County Cup ($40 entry, 23–29 mph), Grand Stakes ($150 entry, 28–33.5 mph).
- **Pen sizes (GDD 5.1 was blank):** 3 → 5 → 8 → 12 → 16 → 25 horses.
- **Stablehands:** up to 6. One shared rank (Rookie → Seasoned → Expert → Master) makes all of them faster at feeding and gathering (GDD: "the higher the tier, the faster they go").
- **Territory (GDD 3.3 was blank):** 5 rival ranches to conquer in order, each with bigger/more magical enemies and a bigger reward. Re-fighting a conquered one pays 25%.
- **Fitness in battle:** +1 HP for every 15 fitness, so feeding matters for battles too.
- **Stray pony:** if you have no horses and less than $50, a free Small Earth horse is offered so you can't get stuck.

---

## Credits

- **Made by:** Grace Siegwald, Una Roberts, Logan Silvers
- **ASCII art:** drawn by the team in [ASCII Draw Studio](https://www.asciiart.eu/ascii-draw-studio)
- **Built with:** [raylib-cs](https://github.com/raylib-cs/raylib-cs) (C# / .NET 10)
- **Created with the help of AI coding tools:** Claude Code and GitHub Copilot
- **Source code:** <https://github.com/UnaRoberts/Horse_Clicker>

The same credits are on the title screen (**Credits**), with buttons that open the repo and ASCII Draw Studio in your browser.

