# Signal Lost: Upgrade Redesign

## v6: tiers, Prism Cores and the Day Log (current game)

v6 answers "I make way too much money, especially on Day 1". Live costs are in [UPGRADES.md](UPGRADES.md).

### Money

- **Day 1 is small.** Start with 0 Data, 5 Static on screen, a 5-bit tank and red Static only. Pop Power I costs 30, so even a slow first day buys something. Blue comes on Day 2, green or Gold with the free pick.
- **Six tiers.** Normal price of one upgrade:

| Tier | 1 | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|---|
| Data | 170 | 480 | 1,600 | 6,800 | 32,000 | 150,000 |
| Cores (picks) | 1 | 2 | 4 | 7 | 11 | 16 |
| Step from the tier before | - | x2.8 | x3.3 | x4.3 | x4.7 | x4.7 |

- **Antennas follow income, not tiers**, from 70 to 13,000 Data, and ask for 1 to 5 Cores. Each one gives +10% Data, so a slower player still climbs.
- **Income no longer explodes.** The old late game (up to 402K in a day) came from stacked mail bonuses, x5 Jackpots, and Gold multiplied by combos and crits. All are capped.
- **Always something to save for.** In the test games nobody owned a Tier 5 or 6 upgrade at the first win. After Antenna IX, the Signal Beacon turns Data into Echoes: 2 each time, from 10,000 Data, and the price grows 50%.

### Balance table

Average per day from the last muted bot games with the final prices. "Buys" includes the free Static picks.

| Day | Novice earns | buys | Antenna | Casual earns | buys | Antenna | Skilled earns | buys | Antenna |
|---|---|---|---|---|---|---|---|---|---|
| 1 | 35 | 2.0 | 0 | 74 | 2.0 | 0 | 121 | 2.7 | 1 |
| 2 | 231 | 2.0 | 1 | 419 | 2.5 | 1 | 986 | 4.0 | 2 |
| 3 | 275 | 1.0 | 2 | 478 | 2.5 | 2 | 1.2K | 2.7 | 3 |
| 4 | 310 | 1.0 | 2 | 518 | 1.0 | 2 | 1.8K | 2.3 | 3 |
| 5 | 572 | 2.0 | 2 | 798 | 2.5 | 2 | 2.6K | 3.3 | 4 |
| 6 | 537 | 1.0 | 2 | 899 | 2.0 | 3 | 2.5K | 2.0 | 5 |
| 7 | 633 | 2.0 | 2 | 1.2K | 1.5 | 4 | 4.9K | 2.7 | 6 |
| 8 | 390 | 1.0 | 2 | 984 | 1.5 | 4 | 8.3K | 2.3 | 7 |
| 9 | 893 | 1.0 | 2 | 1.9K | 1.0 | 5 | 7.2K | 0.7 | 7 |
| 10 | 1.3K | 1.0 | 2 | 1.9K | 1.5 | 5 | 10.4K | 1.7 | 9 |
| 12 | 957 | 2.0 | 3 | 1.9K | 1.0 | 5 | 11.1K | 1.0 | 9 |
| 14 | 2.1K | 1.0 | 5 | 2.3K | 0.5 | 6 | 11.9K | 1.0 | 9 |
| 16 | 2.9K | 1.0 | 5 | 6.0K | 1.0 | 6 | 8.4K | 2.0 | 10 |
| 18 | 4.2K | 1.0 | 7 | 6.3K | 1.0 | 8 | - | - | - |
| 20 | 3.9K | 0.0 | 7 | 4.7K | 1.0 | 8 | - | - | - |
| 22 | 4.9K | 1.0 | 8 | 9.5K | 0.5 | 9 | - | - | - |
| 24 | - | - | - | 7.6K | 1.0 | 10 | - | - | - |

From 6 full games: 3 skilled, 2 casual, 1 novice. A dash means those games had ended.

The world stands still during the five screen puzzles (Signal Rush and Golden Swarm use the Static itself). A solved one pays 25 seconds of Data, or +100% Data for 30 seconds.

Bots are not people: they show pacing, not fun.

### Prism

- **Echoes** come from winning: 10 each time, +5 for a new ending, +1 for each day before Day 15. After Antenna IX, the Signal Beacon also sells 2 at a time. They buy Deep Signal upgrades that last through every Rebroadcast.
- **Prism Signal** (3 Echoes) makes a Prism visit once a shift. You cannot pop it. It shows a color code: sort 4 bits of each color in order to crack it.
- **A cracked Prism pays a Prism Core.** Prism Cores buy nothing in the shop. They **fuse** a pick, so both sides run at once, for good. The cost is the upgrade's tier.
- Gold is quick money during a shift. The Prism is a puzzle that changes what your upgrades can be.

### Day Log

Writes itself every day: start, earned, spent, net, end, purchases, rewards, unlocks and milestones. It is on the report screen and in the pause menu. EXPORT saves every day, today included, as a spreadsheet (CSV).

### Old saves

Version 6 saves keep their day, Data and upgrades. Version 5 and older start a new run but keep Echoes, endings and Rebroadcasts. The original file is kept beside the new one (`save.v5.json`, `save.v6.json`).

### Art direction: matte station, glowing Static

| Use | Color |
|---|---|
| Background, panels, raised buttons | `#0A1022`, `#141C33`, `#1E2947` |
| Lines, text, soft text | `#3A4A75`, `#E8ECF5`, `#A9B6D3` |
| Main button, Data, station paint | `#FFC42E` |
| Signal, Antennas and Cores | cyan |
| Echoes | `#B9A2FF` |
| Good, bad | `#6FE08A`, `#FF6A5E` |
| Tiers 1 to 6 | `#93A4C3` `#58C9A3` `#5E9BFF` `#D27BFF` `#FF8F45` `#FFC42E` |

- Only Static glows. The station, panels and buttons are matte with cut corners.
- Rainbow belongs to the Prism and to fused upgrades. Nothing else uses it.
- One yellow button per screen: the next thing to do. Hazard tape marks a main panel.
- Text uses one set of sizes, from 16 to 168.

### Where to change things

Prices and starting numbers: `StreamingAssets/Data/tree.json` and `balance.json`. Colors: `Palette` in `Scripts/Core/Types.cs`. Text sizes, buttons and panels: `Scripts/UI/UIFactory.cs`.

---

## v5: pick A or B (history: replaced by v6)

v5 answers two notes: "everything is too wordy" and "I want more choices behind upgrades, not just click until I can't buy anymore". Live costs are in [UPGRADES.md](UPGRADES.md).

- **Picks.** 22 of the 39 main upgrades are now a choice between two cards. You run one side at a time. Swapping is free on any night, so nothing is locked out.
- **Two kinds of price.** Plain upgrades (Pop Power, Open Channel) cost Data. Picks and Antennas also cost Cores.
- **Static is a pick.** Red and blue on Day 1. Night 1: GREEN or GOLD for free, and the other one comes on Day 3. Antenna III: MEGA or RAINBOW for free, and the other one comes at Antenna VI.
- **Fewer words.** Upgrades use at most 8 words, Hale 10, mail 15, puzzle facts 12. Tips that repeated the screen are gone.
- **Skills.** +10% puzzle time per level (up to +60%). Puzzles get easier at 2 and 4.
- **Last three steps.** 100 bits crunched, 2 puzzles, 150 bits sorted. (It was 40 hand pops, but strong machines popped everything first and stalled the ending.)
- **Rainbow Static** is worth 60, not 400. It made one free pick five times better than the other.

**Pacing (Playtest Bot, muted, no exceptions).** Before the Rainbow fix, 7 full games ended on Days 10 to 19. After it, same-seed games with only A or only B picks:

| Seed | Only A | Only B |
|---|---|---|
| 33 | Day 14 | Day 14 |
| 44 | not done by Day 14 (the test limit) | not done by Day 14 (the test limit) |
| 55 | Day 12 | Day 15 |

A usually earns more around Days 4 to 10. B often earns more at the end, in big lucky shifts. Most games still own nearly every pick by the ending: the lasting choice is which side is on.

Bots are not people: they show pacing, not fun.

---

## v4: puzzles drive everything (history: replaced by v5)

v4 answers the playtest feedback: weak upgrades, too few Cores, no clear way to win, and colors that arrived too late. Live costs are in [UPGRADES.md](UPGRADES.md).

- **Colors by day.** Red and blue on Day 1, green on Day 2. Gold comes with Antenna I, Mega with Antenna III. Antennas no longer hide the basic colors.
- **Spectrum bonus.** Two colors in one crunch pay +25%, all three pay +50%. Three lights on the Compressor show what is inside.
- **Puzzles from Day 1.** One on Day 1, then up to three a shift, and a new one is always picked first: Power Surge (D1), Decode and Signal Rush (D2), Tune the Dish and Hull Leak (D3), Solar Flare (Antenna II), Golden Swarm (Antenna VI).
  - Decode is run-length encoding. Tune is amplitude and frequency. Each puzzle shows one real fact the first time it is solved. The first try at each puzzle has double time and no penalty, but only a real solve pays a Core.
- **Cores.** +1 per shift, +1 per solved puzzle, +1 for the daily goal on the HUD, and a 20% chance from Gold Static (once per day). The x2-combo Core is gone.
- **How to win is always on screen.** The HUD card and the bar above the skill tree show the next Antenna, its Data and its Core. Clicking the bar finds it. Each Antenna costs 1 Core and opens something you can see.
- **Skills are stats.** Every upgrade raises its branch's SKILL by 1. Skill gives +6% time per level (up to +60%) in that branch's puzzles, makes them easier at 3 and 6, and opens gold skill-check replies in the mail.
- **Upgrades.** Each branch starts with a cheap 2-Core toy: Chain Spark, Magnet Pulse, Drone Bay (and Open Channel for 1). New: Zap Dish, Zap Storm, Jackpot, Spectrum Lens, Puzzle Savant. The top tier costs 5 or 6 Cores.
- **Prices.** `90 x 2.25^level`.
- **Signal Lock tasks.** 100 bits crunched, then 2 puzzles, then 40 hand pops.

**Pacing (Playtest Bot, headless, 6 full runs, all reached the ending).**

| Bot | Cores after night 1 | Antenna after Day 3 | Ending | Big upgrades owned |
|---|---|---|---|---|
| Novice (slow, inaccurate; 2 runs) | 2 to 3 | II | Day 16 to 17 | 25 to 27 of 30 |
| Casual (2 runs) | 2 to 3 | II to III | Day 14 to 15 | 25 of 30 |
| Economy (1 run) | 2 to 3 | III | Day 15 | 25 of 30 |
| Rush (1 run) | 2 to 3 | VI | Day 11 | 21 of 30 |

Bots are not people: they show pacing, not fun.

---

## v3: Signal Cores (history: replaced by v4)

v3 replaces the v2 specialization lock below. Live costs for every upgrade are in [UPGRADES.md](UPGRADES.md).

- **Signal Cores.** A second, rare currency. Small stat upgrades cost only Data. Big upgrades (⭐) also cost 1 to 5 Cores.
- **How Cores are earned.**
  - +1 for every shift.
  - +1 more if the shift reached a x2 combo.
  - +1 for every solved puzzle event.
  - A 20% chance from Gold Static (at most once per day).
- **Nothing is locked.** There are no specialization locks and no Antenna gates such as "2 per path", "2 specs" or "a capstone". Every upgrade can be bought; Cores are the limit.
  - The big upgrades cost 80 Cores in all. A run earns about 35 to 45.
  - So you pick roughly the half you want. A Rebroadcast lets you pick differently.
- **Story costs.** Antennas cost only Data, so the story never waits on Cores. Each Signal Lock stage costs 1 Core.
- **New big upgrades.**
  - **Overcharge** (Pop, 5 Cores): at the combo cap, every hand pop sparks to the nearest Static of any color.
  - **Black Hole** (Sweep, 5 Cores): while you vacuum, red Static near the nozzle pops by itself.
- **Pop Power I matters.** Red Static now takes 2 clicks, and Pop Power I makes it 1. The other colors were raised to match: blue 6, green 4, prism 12.
- **Short text.** Each upgrade has one short line (44 characters or fewer). The details panel adds a grey line with the extra detail, plus a "now -> next" number.
- **Final-goal bar.** After Antenna IX, a bar at the top of the skill tree shows the next Signal Lock stage: each task, the Data and the Cores, with a progress fill. Clicking it jumps to the node.
- **Pacing (Playtest Bot, one run each).**

| Milestone | Casual bot | Rush bot |
|---|---|---|
| Antenna IV | Day 8 | Day 4 |
| Antenna IX | Day 11 | Day 7 |
| Signal Lock done | Day 16 | Day 12 |
| Cores earned, big upgrades bought | 46 Cores, 18 of 27 | 35 Cores, 14 of 27 |

The bots reach a x2 combo on almost every shift, so a real player earns somewhat fewer Cores than this.

---

## v2 (history: the specialization lock was removed in v3)

This is the user's redesign with its holes patched. Their goals stay the same:
- paths with real identities;
- controlled Data multipliers;
- a specialization lock;
- a long-term project instead of "buy everything".

Changes from v1 are marked **[v2]**. The holes behind them are listed at the end.

All main-tree purchases cost **Data**. Deep Signal purchases cost **Echoes**.

> **Built version (live numbers are in [UPGRADES.md](UPGRADES.md)).** The structure below is what's in the game. Where the game differs:
> - **Prices.** The Data costs in this doc are replaced by one curve, `40 × 1.85^level` (Signal Lock stages sit at levels 9.4, 9.9 and 10.4). The Playtest Bot showed the game's real income was about 15x below these prices once the compounding multipliers were removed.
> - **Signal Lock tasks.** Cut to 200 bits crunched, then 200 sorts + 1 event, then 60 hand pops + 1 shift reaching x2 combo. Bigger tasks stalled bots for 6+ days.
> - **Combo.** Partial combo bits now carry over (x1.5 on 1-bit Static = a bonus bit every second pop). The cap starts at x3; Crit Circuit I (+0.5), Combo Buffer (+1) and Critical Mass (+0.5) take it to the x5 ceiling.
> - **Compressor Pressure.** Every bit in a crunch adds +2% (10 bits x1.2, 20 bits x1.4), which is why Compressor Buffer and Industrial Press are worth buying.
> - **Universal Chute.** Off-color bits in it are worth 25% less; Universal Flow removes that. The game has no "correct sort 3x" bonus to take away, so the "pays 2x instead of 3x" idea below doesn't apply.
> - **Deadeye Protocol.** Every 20th click is a guaranteed crit; there's no combo-refresh part.
> - **Static Density.** +10% spawn rate (+5% was too small to notice), plus +1 max Static.
> - **Capstones.** Every capstone, Industrial Press included, requires only its specialization's pick. The middle node is optional everywhere.
> - **Night Storage.** Keeps 25% of loose floor bits (up to 60, or 100 with Longwave Signal).
> - **Pacing.** Measured with the Playtest Bot (one run per style, so expect some variance):
>
> | Milestone | Casual bot | Rush bot |
> |---|---|---|
> | Antenna IV (specializations open) | Day 5 | Day 4 |
> | Antenna IX | Day 11 | Day 7 |
> | Signal Lock done, ending plays | Day 15 | Day 15 |

---

## 0. Rules that apply everywhere

- **Specialization commit [v2].** Every path has two specializations. The first node of a specialization is its *commit node*. Buying it locks the other specialization for the rest of the run, and every other node in that specialization requires it.
  - "Undo Tonight" also refunds a commit made that night, so a misclick isn't permanent.
  - The tree shows the locked side greyed out with "LOCKED: you chose X".
- **Specializations open at Antenna IV [v2].** In v1, some commit nodes needed only a shared upgrade and one needed Antenna III. Now one rule covers all four paths.
- **Data bonuses are additive.** All broad Data bonuses add into one pool. Nothing multiplies all Data except that pool.
- **Mail and event buffs are capped [v2].** Timed buffs like "+200% all Data" are bigger than anything in the tree, so they would quietly undo goal 2.
  - Timed all-Data buffs: at most +50%, and only one at a time.
  - Story mail rewards stay as trade-offs. Example: "+20% Data tomorrow" vs "Gold x2 but shift 10 s shorter".

---

## 1. Center

| Upgrade | Cost | Effect |
|---|---:|---|
| Relay Station Omega | 0 | Your station. Everything grows from here. |

## 2. Navy: Pop (active clicking)

**Shared**

| Tier | Upgrade | Cost | Effect | Requires |
|---|---|---:|---|---|
| 1 | Pop Power I | 80 | +1 click power | Center |
| 2 | Pop Area I | 250 | +0.2 m pop area | Pop Power I |
| 2 | Pop Power II | 320 | +1 click power | Pop Power I |
| 3 | Crit Circuit I | 900 | +3% critical pop chance (crits drop 3x bits, as now) | Pop Power II |

**Chain Reaction** (clears groups)

| Tier | Upgrade | Cost | Effect | Requires |
|---|---|---:|---|---|
| 4 | **Chain Spark** (commit) | 3,500 | 25% chance a pop sparks one adjacent same-color Static for 1 click of damage | Crit Circuit I, Antenna IV |
| 5 | Shockwave | 16,000 | Every 25 clicks, all Static within 1.5 m take 2 clicks of damage **[v2: v1 was too weak for 16k]** | Chain Spark |
| Cap | Chain Reactor | 60,000 | Sparks 40%, and a spark can jump to 2 more targets | Chain Spark |

**Precision** (rewards steady clicking)

| Tier | Upgrade | Cost | Effect | Requires |
|---|---|---:|---|---|
| 4 | **Combo Buffer** (commit) | 3,500 | +0.3 s combo window, +x0.5 combo cap | Crit Circuit I, Antenna IV |
| 5 | Critical Mass | 16,000 | +5% crit chance; crits drop **4x** bits instead of 3x **[v2: v1's 1.5x was a nerf]** | Combo Buffer |
| Cap | Deadeye Protocol | 60,000 | Every 20th click is a guaranteed crit; crits refresh the combo timer | Combo Buffer |

## 3. Pink: Sweep (collection and sorting)

**Shared**

| Tier | Upgrade | Cost | Effect | Requires |
|---|---|---:|---|---|
| 1 | Tank Size I | 70 | +3 vacuum capacity | Center |
| 2 | Suction Radius I | 220 | +0.2 m vacuum radius | Tank Size I |
| 2 | Sweep Speed I | 320 | +15% vacuum speed | Tank Size I |
| 3 | Tank Size II | 900 | +3 vacuum capacity | Tank Size I |

**Magnetic Recovery** (bits come to you)

| Tier | Upgrade | Cost | Effect | Requires |
|---|---|---:|---|---|
| 4 | **Bit Magnet** (commit) | 3,500 | Loose bits drift toward the vacuum cursor | Sweep Speed I, Antenna IV |
| 5 | Magnet Pulse | 16,000 | Every 15 s, loose bits within 3 m jump 1.5 m toward their matching chute | Bit Magnet |
| Cap | Magnet Network | 60,000 | Pulse every 8 s, covering the whole floor | Bit Magnet |

**Universal Intake** (less sorting)

| Tier | Upgrade | Cost | Effect | Requires |
|---|---|---:|---|---|
| 4 | **Universal Chute** (commit) | 3,500 | One chute accepts any color, but pays 2x instead of the correct-sort 3x **[v2: chutes don't process bits, so v1's "15% slower" had nothing to slow]** | Tank Size II, Antenna IV |
| 5 | Deep Reservoir | 16,000 | +50% vacuum capacity | Universal Chute |
| Cap | Universal Flow | 60,000 | The universal chute pays the full 3x | Universal Chute |

## 4. Orange: Station (automation and throughput)

**Shared**

| Tier | Upgrade | Cost | Effect | Requires |
|---|---|---:|---|---|
| 1 | Crunch Control I | 100 | +10% crunch speed | Center |
| 2 | Drone Bay I | 260 | +1 drone | Crunch Control I |
| 2 | Compressor Buffer I | 350 | +5 Compressor capacity | Crunch Control I |
| 3 | Drone Speed I | 900 | +15% drone speed | Drone Bay I |

**Drone Fleet**

| Tier | Upgrade | Cost | Effect | Requires |
|---|---|---:|---|---|
| 4 | **Drone Cargo** (commit) | 3,500 | +2 drone cargo | Drone Speed I, Antenna IV |
| 5 | Overclock | 16,000 | Final 15 s of each shift: drones and Compressor run 1.5x | Drone Cargo |
| Cap | Fleet Dispatch | 60,000 | +2 drones, +15% drone speed | Drone Cargo |

**Heavy Press**

| Tier | Upgrade | Cost | Effect | Requires |
|---|---|---:|---|---|
| 4 | **Compressor Yield** (commit) | 3,500 | +10% Compressor payout | Compressor Buffer I, Antenna IV |
| 5 | Auto-Feed | 16,000 | Compressor auto-crunches at 80% full | Compressor Yield **[v2: v1 let you skip the commit]** |
| Cap | Industrial Press | 60,000 | +20% crunch speed, +10 Compressor capacity | Auto-Feed |

## 5. Purple: Signal (time, story, opportunities)

**Shared**

| Tier | Upgrade | Cost | Effect | Requires |
|---|---|---:|---|---|
| 1 | Overtime I | 100 | +10 s per shift | Center |
| 2 | **Open Channel** | 600 | Unlocks the "talk to the Static" mail replies **[v2: restored. Without it the Static ending is nearly unreachable]** | Antenna I |
| 2 | Static Density I | 650 | +0.05 spawn rate, +1 max Static | Antenna I |
| 3 | Event Rewards I | 1,500 | +10% event rewards | Antenna II |
| 3 | Overtime II | 2,500 | +10 s per shift | Antenna II |
| 4 | Static Density II | 12,000 | +0.05 spawn rate, +1 max Static | Antenna VI |
| 4 | Event Rewards II | 12,000 | +10% event rewards | Antenna VI |

**Longwave** (consistency)

| Tier | Upgrade | Cost | Effect | Requires |
|---|---|---:|---|---|
| 4 | **Night Storage** (commit) | 3,500 | Keep 25% of floor and tank bits overnight, up to 60 | Antenna IV |
| 5 | Extended Relay | 16,000 | +10 s per shift | Night Storage |
| Cap | Longwave Signal | 60,000 | +20 s per shift; Night Storage up to 100 bits | Night Storage |

**Gold Frequency** (high-variance)

| Tier | Upgrade | Cost | Effect | Requires |
|---|---|---:|---|---|
| 4 | **Gold Finder** (commit) | 3,500 | Gold Static chance 1% → 2% **[v2: v1's +10% relative meant 1% → 1.1%, which nobody would notice]** | Antenna IV |
| 5 | Lucky Shift | 16,000 | 20% of shifts have double Gold Static | Gold Finder |
| Cap | Gold Frequency | 60,000 | Gold chance → 3%; Lucky Shift → 35% | Gold Finder |

## 6. Antenna ladder (Signal Strength 0–100%)

**[v2]** This keeps **10 levels**, not 6.
- Signal Strength is Antenna × 10%.
- Story mail, new Static types, events and the finale are all tied to Antenna 1–10 in the game data.
- Cutting to 6 levels would mean re-gating every one of them.

Each level gives +3% Data (additive, +27% total), and its requirement is a build milestone.

| Antenna | Cost | Requires (on top of the previous Antenna) |
|---|---:|---|
| I | 250 | Overtime I |
| II | 700 | 2 upgrades each in Pop, Sweep, Station |
| III | 1,800 | 3 each in Pop, Sweep, Station |
| IV | 4,500 | 4 each (all shared nodes). Specializations open |
| V | 10,000 | 1 specialization commit |
| VI | 22,000 | 2 commits |
| VII | 45,000 | 3 commits |
| VIII | 90,000 | 1 capstone |
| IX | 160,000 | 2 capstones |
| X | Signal Lock project | See section 7 |

Max per path per run is 4 shared + 3 spec = 7. Every requirement can be met with any choice of specializations.

## 7. Win condition: Signal Lock (Antenna X)

**[v2]** The project *is* Antenna X instead of coming after it. The finale still fires at 100% Signal Strength.
- It is renamed from "Last Transmission". In the Clear Channel ending you *wipe* the signal, so "send the transmission" can't be the goal of all three endings. "Lock the signal" fits all three: what you do with it is the ending choice.
- Each stage sends a story mail from Hale, Dr. Sol and the Static, so the project carries the trust decision.

| Stage | Data | Activity (counted from when the stage opens) |
|---|---:|---|
| I. Rebuild the Power Grid | 60,000 | 600 bits crunched |
| II. Stabilize the Carrier | 120,000 | 800 bits sorted into a matching chute; 3 events cleared |
| III. Lock the Signal | 220,000 | 300 Static popped by hand; 2 shifts that reach a x2 combo |

**[v2]** The total drops from 1,050,000 to 400,000, and only real activities count:
- "Full shifts completed" is gone, because every shift is full.
- The overlapping "bits collected" count is now "sorted into a matching chute".
- Popped and crunched bits are now different actions.

Most likely only the Data amounts need re-tuning against the bot. See Pacing.

## 8. Deep Signal (Echoes, permanent)

**[v2]** Costs are scaled to real Echo income: 3 per ending, +5 for a first-time ending, +1 per day under target, so about 8–10 per run. The generic nodes cost 29 Echoes, about three runs. v1 cost 66, which is about seven full runs, and judges won't play that many.

| Upgrade | Cost | Effect | Requires |
|---|---:|---|---|
| Head Start I / II | 1 / 2 | +100 / +150 starting Data | - / I |
| Veteran Hands I / II | 2 / 3 | +10% click power each | - / I |
| Long Shift I / II | 2 / 3 | +10 s per shift each | - / I |
| Night Crew | 3 | Start with 1 drone (a normal one: v1's "50% speed drone" needs new code for little gain) | - |
| Echo Amplifier I / II / III | 2 / 3 / 4 | +3% Data each (additive) | chain |
| Prism Static | 4 | Prism bits fit any chute and pay 25% more | Echo Amplifier I **[v2: v1 tied it to Long Shift II for no reason]** |

| Ending memory | Cost | Effect | Unlocked by |
|---|---:|---|---|
| Clear Channel Memory | 3 | Puzzle event timers +25% (an existing stat) | Clear Channel ending |
| First Contact Memory | 3 | Every story mail gets its extra reply | First Contact ending |
| Become the Signal Memory | 3 | 5% chance a pop drops 1 extra bit | Become the Signal ending |

## 9. Pacing targets (tune costs to these with the Playtest Bot)

| Point in run | Player should be able to afford |
|---|---|
| Day 1 | 2–3 shared tier-1/2 nodes |
| Day 3 | Antenna III |
| Day 5 | Antenna IV and the first specialization commit |
| Day 9 | First capstone |
| Day 12 | Antenna IX |
| Day 14–16 | Signal Lock complete → ending |

A TSA judge may play only 15–20 minutes, about 4–6 days. In that time they should reach the first specialization choice. If they don't, the best part of the redesign is invisible during judging.

## 10. New code this needs

- Specialization commit, lock and greyed-out state, refunded by Undo Tonight.
- Antenna requirements that count owned nodes, commits and capstones per path.
- Signal Lock: 3 project stages with activity counters and stage mail.
- Mechanics:
  - chance-based Chain Spark with an extra-jump count;
  - Deadeye's every-Nth-click crit;
  - the crit-multiplier override;
  - the universal-chute sort penalty;
  - Night Storage carry-over;
  - the Lucky Shift chance;
  - the Become the Signal chance.
- A cap on timed all-Data buffs from mail and events.

## Holes found in v1

1. **The economy loses its engine without new pacing.** v1 removes about 10.9x of compounding Antenna multipliers plus Data Value and Crunch Bonus, but late costs stay about the same: about 255k for Antennas plus 1.05M for the project. A run would be several times longer than the current ~17 days.
2. **6 Antennas breaks the story gating.** Mail, Static types, events, Signal Strength % and the finale all key off Antenna 1–10.
3. **The project name contradicts one ending.** Clear Channel wipes the signal, and there was no story tie-in to the trust choice.
4. **Open Channel was removed**, which makes the Static ending nearly unreachable.
5. **The specialization unlock was inconsistent.** It was "Antenna IV" in the rules, but nodes required only a shared node or Antenna III. Auto-Feed skipped the Heavy Press commit.
6. **Some numbers were nerfs or invisible.**
   - Crit "1.5x" is lower than the current 3x.
   - The Gold +10% relative is 1% → 1.1%.
   - Shockwave at 16k did about one click of damage to 3 Static.
   - Magnet Pulse was weaker than today's.
7. **Gold Frequency was weak while Longwave was always good**, so the choice wasn't real.
8. **Universal Chute "processes 15% slower"** describes a mechanic that doesn't exist, because chutes don't process bits.
9. **Costs broke goal 3.** Static Density I cost 650 at tier 2, Night Storage 12k vs 3.5k for other tier-4s, and Lucky Shift 35k vs 16k for other tier-5s.
10. **Project counters had problems.** "Full shifts completed" is always true, and "bits processed" vs "bits collected" overlapped.
11. **Deep Signal cost about 66 Echoes, about 7 full runs.**
12. **Mail and event buffs (up to +200% all Data) were ignored**, though they matter more than every tree multiplier v1 removed.
