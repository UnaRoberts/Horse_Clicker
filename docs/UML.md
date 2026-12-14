# UML – My Multiple Ponies

Diagrams are written in [Mermaid](https://mermaid.js.org/). GitHub draws them automatically, and Rider and VS Code can too with a Mermaid plugin.

- [1. Class diagram (whole game)](#1-class-diagram-whole-game)
- [2. Scenes and components](#2-scenes-and-components)
- [3. One frame (sequence)](#3-one-frame-sequence)
- [4. Feeding a horse (sequence)](#4-feeding-a-horse-sequence)
- [5. Race states](#5-race-states)
- [6. Battle states](#6-battle-states)
- [7. Horse growth states](#7-horse-growth-states)

---

## 1. Class diagram (whole game)

```mermaid
classDiagram
    direction LR

    class Program {
        +Main()$
    }
    class Game {
        +ScreenWidth$ : int = 1100
        +ScreenHeight$ : int = 660
        +QuitRequested : bool
        -title : TitleScreen
        -onTitle : bool
        -scenes : SceneManager
        -sidebar : Sidebar
        -autosaveTimer : float
        -showVictory : bool
        -victoryDelay : float
        +Update()
        +Draw()
        +Shutdown()
        -StartPlaying(state)
        -StartNewGame()
        -ReturnToTitle()
        -DrawVictory()
    }
    class TitleScreen {
        +Title$ : string
        +Subtitle$ : string
        -panel : Panel
        -savePreview : GameState?
        +Refresh()
        +Update(dt)
        +Draw() Choice
    }
    class Settings {
        <<static>>
        +Fullscreen$ : bool
        +Autosave$ : bool
        +ConfirmSell$ : bool
        +ShowFps$ : bool
        +Load()$
        +Save()$
        +ApplyFullscreen()$
    }
    class GameState {
        +Current$ : GameState
        +Money : long
        +Hay : double
        +PenLevel : int
        +PitchforkLevel : int
        +StablehandTier : int
        +TerritoriesConquered : int
        +Horses : List~Horse~
        +Stablehands : List~StableHand~
        +NeedsRescue : bool
        +HasWon : bool
        +Tick(dt)
        +TrySpend(amount) bool
        +Earn(amount)
        +AddHay(amount) double
        +TryFeed(horse) bool
        +TrySnack(horse) bool
        +LeaguesWon : bool[]
        +AutoRaces : AutoRace[3]
        +Graveyard : List~FallenHorse~
        +EnemiesKilled : int
        +TotalHayGathered : double
        +RaceEarnings : long
        +IsAway(horse) bool
        +RecordDeath(horse, place, cause)
        +SellAllHorses() long
        +TryBuyHorse(type) bool
        +SellHorse(horse)
        +AdoptStray()
        +UpgradePen()
        +UpgradePitchfork()
        +HireStablehand()
        +UpgradeStablehandTier()
        +StablehandFed : event
    }
    class Balance {
        <<static>>
        +StartingMoney$ : long
        +HorsePrice(type)$ int
        +Health(type, size)$ int
        +Power(type, size)$ int
        +FeedCooldown(size)$ float
        +BaseSpeedMph(size)$ float
        +PenCapacity$ : int[]
        +Leagues$ : League[]
        +Territories$ : Territory[]
    }
    class League {
        <<record>>
        +Name : string
        +EntryFee : long
        +MinMph : float
        +MaxMph : float
        +Payouts : long[]
    }
    class Territory {
        <<record>>
        +Name : string
        +Reward : long
        +SizeWeights : int[]
        +MagicChance : float
        +MinTeam : int
        +MaxTeam : int
    }
    class RunHistory {
        <<static>>
        +Runs$ : List~Run~
        +Best(count)$
        +Add(state, horses)$ Run
        +Load()$
        +Save()$
    }
    class Run {
        <<record>>
        +Date : DateTime
        +Seconds : double
        +Horses : List~RunHorse~
    }
    class StableHand {
        +WorkTimer : float
        +BusyAnim : float
    }

    class GameComponent {
        <<abstract>>
        +Enabled : bool
        +Update(dt)
    }
    class DrawableGameComponent {
        <<abstract>>
        +Visible : bool
        +Draw()
    }
    class Sprite {
        <<abstract>>
        +Texture : Texture2D
        +Position : Vector2
        +Scale : float
        +Tint : Color
        +Bounds : Rectangle
        +Draw()
    }
    class Horse {
        +Name : string
        +Type : HorseType
        +Size : HorseSize
        +Fitness : int
        +FeedCooldown : float
        +RestCooldown : float
        +MaxHealth : int
        +Power : int
        +SpeedMph : float
        +IsHungry : bool
        +Feed() bool
        +TickTimers(dt)
        +Update(dt)
        +DrawStatus(hovered)
    }
    class RaceHorse {
        +Name : string
        +TopMph : float
        +Owner : Horse?
        +Place : int
        +Update(dt)
    }
    class BattleHorse {
        +Owner : Horse?
        +IsPlayer : bool
        +Hp : int
        +Power : int
        +Target : BattleHorse?
        +MoveToward(target, dt)
        +InReach(other) bool
        +Die()
    }
    class Hay {
        +Position : Vector2
        +Arrived : bool
        +DrawAt(center, scale)$
    }
    class Store {
        -tab : Tab
        +Update(dt)
        +Draw()
    }
    class Sidebar {
        +Width$ : int = 100
        +Update(dt)
        +Draw()
        -DrawStats(state, y)$
    }

    class SceneManager {
        +CurrentId : SceneId
        +CurrentScene : Scene
        +ChangeScene(id)
        +Update(dt)
        +Draw()
    }
    class Scene {
        <<abstract>>
        +RequestedScene : SceneId?
        +Add(component)
        +Remove(component)
        +OnEnter()
        +OnExit()
        +Update(dt)
        +Draw()
    }
    class PenScene
    class RaceScene
    class BattleScene

    class Art {
        <<static>>
        +LoadAll()$
        +HorseTexture(type)$
        +HorseInk(type)$
    }
    class UI {
        <<static>>
        +Button(rect, label)$ bool
        +Bar(rect, fraction, color)$
        +Tooltip(lines, at)$
    }
    class Toast {
        <<static>>
        +Show(text, color)$
    }
    class FloatingText {
        <<static>>
        +Spawn(text, at, color)$
    }
    class Input {
        <<static>>
        +Clicked$ : bool
        +Held$ : bool
        +Released$ : bool
        +MousePosition$ : Vector2
        +ClickedOn(rect)$ bool
    }
    class HorseNames {
        <<static>>
        +Random(taken)$ string
        +RandomEnemy()$ string
    }
    class SaveButton {
        <<static>>
        +SavePath$ : string
        +Save(state, announce)$
    }
    class LoadGameFile {
        <<static>>
        +Load(path)$ GameState?
    }
    class AutoRace {
        +Horse : Horse?
        +League : int
        +State : Phase
        +Exhausted : bool
        +Sprint : bool
        +SprintRaces : int
        +SprintRisk : float
        +Enroll(state, horse)
        +PullOut()
        +KeepRacing()
        +Update(state, dt)
    }
    class SaveSlots {
        <<static>>
        +Count$ : int = 6
        +Current$ : int
        +PathFor(slot)$ string
        +Peek(slot)$ GameState?
        +Load(slot)$ GameState?
        +Delete(slot)$
        +CleanName(name, slot)$ string
        +MigrateOldSave()$
    }
    class RestartGameButton {
        <<static>>
        +Restart()$
    }

    class HorseType {
        <<enumeration>>
        Earth
        Unicorn
        Pegasus
        Alicorn
    }
    class Achievements {
        <<static>>
        +All$ : Achievement[]
        +Check(state)$
        +Load()$
        +Save()$
    }
    class HorseSize {
        <<enumeration>>
        Small
        Medium
        Large
    }
    class SceneId {
        <<enumeration>>
        Pen
        Race
        Battle
    }

    Program --> Game : creates
    Game *-- SceneManager
    Game *-- Sidebar
    Game ..> GameState : ticks every frame
    Game ..> SaveButton : autosave
    Game ..> LoadGameFile : on start
    SceneManager *-- "3" Scene
    Scene <|-- PenScene
    Scene <|-- RaceScene
    Scene <|-- BattleScene
    Scene o-- "*" GameComponent

    GameComponent <|-- DrawableGameComponent
    DrawableGameComponent <|-- Sprite
    DrawableGameComponent <|-- Store
    DrawableGameComponent <|-- Sidebar
    DrawableGameComponent <|-- Hay
    Sprite <|-- Horse
    Sprite <|-- RaceHorse
    Sprite <|-- BattleHorse

    GameState "1" *-- "0..25" Horse
    GameState "1" *-- "0..6" StableHand
    GameState "1" *-- "3" AutoRace : one per league
    GameState ..> Balance : reads numbers
    Balance *-- League
    Balance *-- Territory
    Horse --> HorseType
    Horse --> HorseSize

    PenScene *-- Store
    PenScene o-- "*" Hay : flying hay
    RaceScene *-- "5" RaceHorse
    BattleScene *-- "*" BattleHorse
    RaceHorse --> Horse : Owner (yours only)
    BattleHorse --> Horse : Owner (yours only)

    Sidebar --> SceneManager : ChangeScene()
    SaveButton ..> GameState
    SaveButton ..> SaveSlots : current slot's path
    TitleScreen ..> SaveSlots : peek / delete
    LoadGameFile ..> GameState : builds
    RestartGameButton ..> GameState : replaces Current
    Game *-- TitleScreen
    TitleScreen ..> Settings
    TitleScreen ..> LoadGameFile : peeks at save
    Sidebar ..> Game : MenuRequested
    RunHistory *-- Run
    Game ..> Achievements : checks every frame
    TitleScreen ..> Achievements : Achievements panel
    BattleScene ..> RunHistory : records the winning run
    TitleScreen ..> RunHistory : Stats panel
```

### Title screen ↔ playing

```mermaid
stateDiagram-v2
    [*] --> Title : app opens
    state Title {
        [*] --> MainMenu
        MainMenu --> SettingsPanel : Settings
        SettingsPanel --> MainMenu : Back
        MainMenu --> CreditsPanel : Credits
        CreditsPanel --> MainMenu : Back
        MainMenu --> AchievementsPanel : Achievements
        AchievementsPanel --> MainMenu : Back
        MainMenu --> LoadSlots : Load Game
        MainMenu --> NewSlots : New Game
        LoadSlots --> ConfirmDelete : Delete
        NewSlots --> ConfirmDelete : Delete
        ConfirmDelete --> LoadSlots : Yes / Cancel
        NewSlots --> ConfirmOverwrite : full slot
        ConfirmOverwrite --> NameRanch : Yes, start over
        NewSlots --> NameRanch : empty slot
        NameRanch --> NewSlots : Back
    }
    Title --> Playing : Load Game (pick a slot)
    Title --> Playing : New Game (Start! in NameRanch, wipes that slot)
    Playing --> Paused : Esc
    Paused --> Playing : Esc / Resume
    Paused --> Graveyard : Graveyard
    Playing --> Graveyard : click Dead in the sidebar
    Graveyard --> Playing : Close / Esc (from the sidebar)
    Graveyard --> Paused : Close / Esc (from the pause menu)
    Paused --> Title : Main Menu (saves first)
    Playing --> Title : Menu button (saves first)
    Title --> [*] : Quit / close window (no save)
    Playing --> [*] : close window (saves)
```

---

## 2. Scenes and components

The `SceneManager` owns one of each scene. Only the **current** scene updates and draws. `GameState.Tick()` always runs, so stablehands keep working while you race.

```mermaid
flowchart TB
    Game --> Sidebar
    Game --> SM[SceneManager]
    Game --> GS[(GameState.Current)]
    SM --> Pen[PenScene<br/>Home]
    SM --> Race[RaceScene]
    SM --> Battle[BattleScene]

    Pen --> Store[Store panel<br/>Horses / Hands / Farm]
    Pen --> PH[Horses roaming<br/>from GameState.Horses]
    Pen --> FH[Flying Hay]
    Race --> RH[5 x RaceHorse]
    Battle --> BH[N x BattleHorse]

    PH -. same objects .- GS
    RH -. Owner .-> GS
    BH -. Owner .-> GS
```

---

## 3. One frame (sequence)

```mermaid
sequenceDiagram
    participant P as Program loop
    participant G as Game
    participant S as GameState
    participant SB as Sidebar
    participant M as SceneManager
    participant C as Current Scene

    P->>G: Update()
    G->>G: Toast.Update / FloatingText.Update
    G->>S: Tick(dt)
    Note right of S: horse cooldowns tick<br/>stablehands gather hay<br/>stablehands feed hungry horses
    alt victory pop-up showing
        G-->>P: return (everything paused)
    else normal
        G->>SB: Update(dt) (scene buttons)
        G->>M: Update(dt)
        M->>C: Update(dt)
        M->>M: ChangeScene() if C.RequestedScene set
        G->>G: autosave every 20s
    end
    P->>G: Draw()
    G->>M: Draw() → C.Draw()
    G->>SB: Draw()
    G->>G: FloatingText / Toast / Victory / cursor
```

---

## 4. Feeding a horse (sequence)

```mermaid
sequenceDiagram
    actor Player
    participant Pen as PenScene
    participant S as GameState
    participant H as Horse

    Player->>Pen: press mouse on hay bale
    Player->>Pen: drag more than 8px
    Pen->>Pen: dragging = true (hay follows mouse)
    Player->>Pen: release over a horse
    Pen->>S: TryFeed(horse)
    alt no hay / max fitness / still on cooldown
        S-->>Player: Toast message
    else ok
        S->>S: Hay -= 1
        S->>H: Feed()
        H->>H: Fitness += 1, FeedCooldown = by size
        alt fitness crossed 5 or 15
            H-->>S: grew = true
            S-->>Player: "X grew to Medium!"
        end
        Pen-->>Player: "+1 fit"
    end
    Note over Player,Pen: press + release on the bale without dragging = gather hay
```

---

## 5. Race states

```mermaid
stateDiagram-v2
    [*] --> Choosing
    Choosing --> Countdown : START RACE! - (horse rested, entry fee paid)
    Countdown --> Running : 3, 2, 1, GO! (1.5s)
    Countdown --> Results : Skip (after your first race)
    Running --> Results : Skip (after your first race) - (race simulated instantly)
    Running --> Results : your horse crosses the line - (+1.2s, stragglers placed)
    Results --> Choosing : Pick another
    Results --> [*] : Back home
    Countdown --> Choosing : leave the scene (race lost)
    Running --> Choosing : leave the scene (race lost)
```

---

## 6. Battle states

```mermaid
stateDiagram-v2
    [*] --> Choosing
    Choosing --> Fighting : FIGHT! - (team size fits the territory, territory unlocked)
    state Fighting {
        [*] --> Charging
        Charging --> Biting : enemy in reach
        Biting --> Charging : target died
        Biting --> Biting : every 1s (winged 0.75s) deal Power damage
        Charging --> Charging : nobody hit for 2s - reach grows (anti-stalemate)
    }
    Fighting --> Aftermath : one side has nobody left (+1s)
    Fighting --> Aftermath : Skip >> (rest of the fight simulated instantly)
    Fighting --> Aftermath : Retreat button or leave the scene - (no reward, the fallen stay fallen)
    Aftermath --> Choosing : Continue
    note right of Aftermath
        Win: reward, maybe conquer territory
        Your fallen horses are removed forever and listed by name
        (they go to the Graveyard)
        Click corpses for a little money
    end note
```

---

## 7. Horse growth states

```mermaid
stateDiagram-v2
    [*] --> Small : bought / adopted
    Small --> Medium : Fitness reaches 5
    Medium --> Large : Fitness reaches 15
    Large --> MaxFitness : Fitness reaches 40
    note right of Small : eats every 5s, 20 mph
    note right of Medium : eats every 10s, 24 mph
    note right of Large : eats every 15s, 28 mph
    note right of MaxFitness : stablehands skip it, +4 mph, +2 battle HP
```
