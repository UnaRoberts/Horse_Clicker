# Progression – My Multiple Ponies

How a player goes from one $50 pony to ruling the land. Every number here comes from `Engine/Core/Balance.cs`. If you change a number there, update it here too.

- [1. Big picture](#1-big-picture)
- [2. Core loop](#2-core-loop)
- [3. Money flow](#3-money-flow)
- [4. Horse growth](#4-horse-growth)
- [5. Race leagues](#5-race-leagues)
- [6. Upgrade ladders](#6-upgrade-ladders)
- [7. Territory ladder (win condition)](#7-territory-ladder-win-condition)
- [8. Safety net](#8-safety-net)

---

## 1. Big picture

```mermaid
flowchart LR
    A([Start<br/>$60, 10 hay, empty pen]) --> B[Buy first Earth horse<br/>$50]
    B --> C[Click hay bale<br/>drag hay onto horse]
    C --> D[Horse grows<br/>Small → Medium → Large]
    D --> E[Paddock Derby<br/>free entry]
    E --> F[Buy upgrades<br/>pen, barn, pitchfork]
    F --> G[Hire stablehands<br/>automation]
    G --> H[County Cup<br/>$40 entry]
    H --> I[More horses<br/>Unicorn $250, Pegasus $600]
    I --> J[Grand Stakes<br/>$150 entry]
    J --> K[Battles<br/>conquer territories 1→5]
    K --> L(["YOU WIN!<br/>risk it all at territory 5"])
    K -. horses die .-> I
    E -. money .-> F
```

Rough phases:

| Phase | What you're doing | Main money source | Goal to move on |
|---|---|---|---|
| **1. Hobby farm** | 1–2 Small horses, clicking hay by hand | Paddock Derby ($5–40) | Grow a horse to Medium; save for a 2nd horse |
| **2. Ranch** | 3–5 horses, first stablehands | Paddock Derby wins, County Cup | Large horses, Seasoned stablehands, pen level 2 |
| **3. Stable empire** | 5–8 horses incl. Unicorns/Pegasus | County Cup + Grand Stakes ($100–900) | A team of 5 Large horses |
| **4. Warlord** | Battling territory by territory (bigger teams each time) | Battle rewards ($300 → $15,000) | 15+ horses, then risk it all at The Glue Factory |

---

## 2. Core loop

From GDD 1.2: feed → race → upgrade → battle → repeat.

```mermaid
flowchart TB
    Gather[Gather hay<br/>click bale / stablehands] --> Feed[Feed horses<br/>+1 Fitness each]
    Feed --> Grow{Fitness 5 / 15?}
    Grow -- yes --> Bigger[Grows: faster,<br/>more HP & Power]
    Grow -- no --> Feed
    Bigger --> Race[Race<br/>money by place]
    Race --> Rest[Horse rests 10-30s]
    Rest --> Race
    Race --> Shop[Spend money]
    Shop --> Gather
    Shop --> Battle[Battle a territory]
    Battle -- win --> BigMoney[LOTS of money<br/>+ territory]
    Battle -- lose --> Dead[Fallen horses<br/>gone forever]
    BigMoney --> Shop
    Dead --> Shop
```

---

## 3. Money flow

```mermaid
flowchart LR
    subgraph IN[Money in]
        R[Race prizes]
        BW[Battle rewards]
        CS[Selling corpses<br/>$3 / $6 / $12]
        SH[Selling hay<br/>$1 each]
        SL[Selling horses<br/>half price + $2/fitness]
    end
    subgraph OUT[Money out]
        BH[Buying horses]
        EF[Race entry fees]
        UP[Pen / barn / pitchfork]
        ST[Stablehands + training]
        BY[Buying hay<br/>10 for $12]
    end
    R --> W((Wallet))
    BW --> W
    CS --> W
    SH --> W
    SL --> W
    W --> BH
    W --> EF
    W --> UP
    W --> ST
    W --> BY
```

---

## 4. Horse growth

| | Small | Medium | Large |
|---|---|---|---|
| Reached at Fitness | 0 | 5 | 15 |
| Feed cooldown (GDD 2.2) | 15s | 10s | 5s |
| Base race speed | 20 mph | 24 mph | 28 mph |
| Earth HP / Power (GDD 3.1) | 2 / 1 | 3 / 2 | 5 / 3 |
| Unicorn HP / Power | 2 / 2 | 4 / 3 | 5 / 3 |
| Pegasus HP / Power | 3 / 1 | 5 / 2 | 6 / 3 |

Bonuses:

- **Type speed bonus:** Earth +0, Unicorn +1, Pegasus +2.5 mph.
- **Fitness:** +0.1 mph each, so +4 mph at max fitness (40).
- **Fitness HP:** +1 battle HP per 15 fitness, up to +2.
- **Pegasus** fly into battle 35% faster.

Time to grow one horse by hand, ignoring hay gathering: Small→Medium is 5 feeds × 15s ≈ **75s**. Medium→Large is 10 feeds × 10s ≈ **100s**. Large→Max is 25 feeds × 5s ≈ **125s**.

```mermaid
xychart-beta
    title "Fastest race speed by Fitness (Pegasus)"
    x-axis "Fitness" [0, 5, 10, 15, 20, 25, 30, 35, 40]
    y-axis "mph" 20 --> 36
    line [22.5, 27, 27.5, 32, 32.5, 33, 33.5, 34, 34.5]
```

---

## 5. Race leagues

| League | Entry | Rivals | 1st | 2nd | 3rd | 4th | 5th | Unlocks feel at… |
|---|---|---|---|---|---|---|---|---|
| Paddock Derby | free | 18–24 mph | $40 | $25 | $15 | $10 | $5 | any horse |
| County Cup | $40 | 23–29 mph | $220 | $130 | $70 | $30 | $0 | Large horse (28+ mph) |
| Grand Stakes | $150 | 28–33.5 mph | $900 | $500 | $250 | $100 | $0 | fit Large Pegasus / Unicorn |

Rest after racing (GDD 4.1): 1st 30s, 2nd 25s, 3rd 20s, 4th 15s, 5th 10s. More horses = more races per minute.

---

## 6. Upgrade ladders

| Level | Pen (horses) | Cost | Barn (hay) | Cost | Pitchfork (hay/click) | Cost |
|---|---|---|---|---|---|---|
| 1 | 3 | start | 25 | start | 1 | start |
| 2 | 5 | $150 | 60 | $60 | 2 | $40 |
| 3 | 8 | $600 | 150 | $250 | 3 | $200 |
| 4 | 12 | $2,000 | 400 | $900 | 5 | $800 |
| 5 | 16 | $6,000 | 1,000 | $3,000 | 8 | $2,500 |

**Stablehands** (max 6). Each hire costs 75 × 1.7ⁿ: $75, $127, $216, $368, $626, $1,064.

| Rank | Training cost | Hay/sec each | Feeds a horse every |
|---|---|---|---|
| Rookie | start | 0.25 | 3s |
| Seasoned | $300 | 0.5 | 1.5s |
| Expert | $1,200 | 1 | 0.75s |
| Master | $4,000 | 2 | 0.3s |

Stablehands also gather hay while the game is closed (up to 24h, capped by barn size).

---

## 7. Territory ladder (win condition)

GDD 3.3 said territory is how you win. You conquer the territories **in order**. Re-fighting one you already own is a "skirmish" and pays 25%. The enemy brings your team size ±1 horses (GDD 3.2).

Each territory has a **team size** you must send (it lines up with the pen sizes 5 / 8 / 12 / 16). **The Glue Factory only falls if you risk it all**: you send every horse you own and the enemy brings up to **20** horses. Winning that battle **wins the game**, stops the clock, and saves the run (time + horses) to your Stats. Winning there *without* risking it all pays only the 25% skirmish reward.

```mermaid
flowchart LR
    T1["1. Mudflat Meadow<br/>$300<br/>mostly Small, 10% magic"] --> T2["2. Thistle Hollow<br/>$800<br/>mostly Medium, 30% magic"]
    T2 --> T3["3. Crooked Creek Ranch<br/>$2,000<br/>Medium/Large, 50% magic"]
    T3 --> T4["4. Ironhoof Hills<br/>$5,000<br/>mostly Large, 70% magic"]
    T4 --> T5["5. The Glue Factory<br/>$15,000<br/>almost all Large, 95% magic"]
    T5 -- "risk it all (every horse)" --> WIN([YOU WIN])
```

| # | Territory | Small : Medium : Large | Magic chance | Reward | Team size | Enemy brings |
|---|---|---|---|---|---|---|
| 1 | Mudflat Meadow | 8 : 2 : 0 | 10% | $300 | 1–5 | your team ±1 |
| 2 | Thistle Hollow | 4 : 5 : 1 | 30% | $800 | 1–5 | your team ±1 |
| 3 | Crooked Creek Ranch | 1 : 5 : 4 | 50% | $2,000 | 5–8 | your team ±1 |
| 4 | Ironhoof Hills | 0 : 3 : 7 | 70% | $5,000 | 10–12 | your team ±1 |
| 5 | The Glue Factory | 0 : 1 : 9 | 95% | $15,000 | 15+ (all to win) | all-in: your team → 20 |

Sending every horse you own (at any territory) shows a **"Risk it all?"** pop-up first: *Risk it all*, *Leave one behind* (keeps your weakest home as a witness so you can keep playing), or *Go back*.

---

## 8. Safety net

You can never get stuck:

```mermaid
flowchart TD
    A{Any horses?} -- yes --> OK[Keep playing]
    A -- no --> B{"Money ≥ $50?<br/>(after selling corpses)"}
    B -- yes --> Buy["Buy a horse<br/>(right after a battle: 'YOU KILLED ALL<br/>YOUR HORSES ;-;' pop-up offers 3)"]
    B -- no --> Stray["'Adopt the stray' button<br/>appears in the pen<br/>(free Small Earth horse)"]
    Stray --> OK
    Buy --> OK
```
