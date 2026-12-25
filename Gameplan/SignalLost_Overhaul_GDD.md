# Signal Lost: Overhaul Game Design Document

**TSA High School Video Game Design, 2027 and 2028.** Theme: a deep-space RPG where puzzle-solving, not combat, drives progression.

This document replaces the design section of `SignalLost_FirstPlace_Gameplan.pdf`. That plan's **"WebGL link first"** rule, its judge list and its **submission checklist** still apply.

---

## 1. Pitch and why it wins

> **You are the last Operator awake on a relay station at the edge of the solar system. Living Static has choked every room. Vacuum it up and crunch it into glowing Data Cubes. Then use those cubes, your stats and your words to solve the station's Signal Locks, wake your crew, and find out what is calling from the dark.**

| Judge criterion | How this design earns it |
|---|---|
| Creativity ×2 | Cleaning gives you **puzzle pieces**. Every cube you crunch is a bit in a message you physically build. No other entry plays like this. |
| Technical ×2 | First-person 3D in the browser, data-driven puzzles and dialogue in JSON, procedural synth audio, and an automated playtest bot. |
| Appeal ×2 | The hit-incremental feel: a tactile vacuum, chunky cubes, a big "SIGNAL DECODED %" meter. One verb a five-year-old gets in five seconds. |
| Story and flow ×1 | Three rooms are three levels. Each ends with a Signal Lock and a story beat. The Signal says **"HELLO"** at the end of Level 2. |
| Bonus +10 | Every puzzle is real signal science: frequency, parity bits, logic gates, Morse. A codex card explains each one. |

**Why first person:** it is what makes 2026's breakout incrementals feel good (you are *in* the mess). Small low-poly rooms keep it light enough for WebGL, and **click-to-move** means nobody needs gamer controls.

**Fallback rule:** if the first-person build can't hold 30 FPS on a cheap Chromebook by **Jan 31**, stop. Ship the top-down version from the first gameplan, keeping the same puzzles, stats and story. Everything in sections 4–6 works in either view.

---

## 2. Core loop (each level, about 4–5 minutes)

1. **Clean.** Hold the mouse button on Static to vacuum it up. It wobbles, stretches and *pops* into your tank.
2. **Crunch.** Walk to the room's Compressor and click it. Your tank becomes **Data Cubes** in 3 colors and shapes (red ●, blue ■, yellow ▲, shape-coded for colorblind players).
3. **Solve.** Carry cubes to the room's **Signal Lock**, a wall panel or floor grid, and place them to solve the puzzle. This is the **only** way to open the next room.
4. **Grow.** Each solve gives **XP**. Each Operator Rank-up gives **1 stat point**.
5. **Talk.** A crew member radios in. Pick a reply. Some replies need a stat, and every choice changes **Trust**, which decides the ending.

**Survival pressure, with no combat:** station **Power** slowly drops as Static spreads. Low Power dims the lights and slows doors; it never kills you. Solving a Lock restores Power. Static regrows on a slow timer, so the room is never "done", but it never blocks you either.

---

## 3. Controls (the mouse-only path always works)

| Action | Easy mode (default) | Free mode (optional, in Settings) |
|---|---|---|
| Move | Click a glowing floor marker to glide there | WASD or arrow keys |
| Look | Move the mouse to the screen edge to turn, or click and drag | Mouse-look (pointer lock, Esc releases it) |
| Vacuum | Hold left click on Static | Same |
| Pick up or place a cube | Click | Same, or E |
| Menu | Esc or the ☰ button | Same |

- **Pointer lock is never required.** Judges on a trackpad can play the whole game by clicking.
- There is always **one on-screen goal line**, e.g. "Crunch 6 Static → place cubes in the Lock".
- Every action works with a keyboard key too: Tab cycles targets, Enter clicks.

---

## 4. The first 15 minutes, minute by minute (this is what gets scored)

| Time | What happens | What the judge sees and learns |
|---|---|---|
| 0:00 | Title screen: **Play** (big), Settings, "Judge: Skip to Level 3". | A loading bar, then the title in about 10 s. |
| 0:10 | Cold open: you wake in the dark Control Room. Hale on the radio: "Operator? Oh thank goodness. Can you hear me?" | Your first choice right away (3 replies). |
| 0:40 | The goal line appears: "Clear the Static off the console." The arrow points at a fuzzy blob. | Hold click → *slurp* → *pop*. The verb is learned. |
| 1:30 | "Crunch it." Click the Compressor and 3 cubes thunk out. | Cubes are the thing you collect. |
| 2:00 | **LEVEL 1: THE DISH** banner. Signal Lock #1: **Tune the Dish.** | First puzzle. |
| 3:30 | Solved. Rank 2! The character sheet pops open: pick Tuning, Logic or Rapport. | **Stats, level-up and character sheet: all RPG pieces shown in under 4 minutes.** |
| 4:00 | Iva radios from the locked Relay Core. Rapport-checked reply available. | Branching dialogue with a stat check. |
| 5:00 | **LEVEL 2: THE RELAY CORE.** More Static, a second Compressor, Lock #2: **Parity Grid**. | Cubes are now literally bits. |
| 8:30 | Solved. The big screen flickers: **H E L L O.** Music drops out. | The story hook lands before Level 3. |
| 9:00 | **LEVEL 3: THE HABITAT.** Lock #3 is two parts: **Gate Path** plus **Crew Crisis** (social). | A logic puzzle, then a social puzzle. |
| 13:00 | Choice: tell Hale about the Signal, or hide it? The scene changes based on the choice. | A visible consequence of a branching choice. |
| 14:00 | Level 3 complete. Codex shows 3 cards; Signal Decoded 30%. "Level 4: The Array" opens. | A clear "level 3 reached" moment. |

---

## 5. Levels 1–3 in detail

### Level 1: The Dish (the tutorial disguised as a level)
- **Space:** the Control Room plus the dish gantry. 2 Static clusters, 1 Compressor.
- **Lock: Tune the Dish.** Two sine waves on a screen. Click the arrows (or drag a dial) to change the frequency and amplitude of yours until it matches the target. Insert cubes to "power" each knob: 1 cube per knob, so cleaning feeds the puzzle.
- **Stat effect:** **Tuning** widens the "close enough" band by 10% per point and shows a ghost line at higher Tuning.
- **Dialogue:** Hale asks "Are you OK?"
  - "I'm fine. What happened?" gives +1 Hale trust.
  - "Where is everyone?" gives info about the crew.
  - **[Rapport 1]** "You sound scared, Hale." gives +2 trust and unlocks a backstory line.
- **Codex 1:** what frequency is, and how radio telescopes listen.

### Level 2: The Relay Core
- **Space:** a two-floor server room. Static hides behind racks, a short reason to look around.
- **Lock: Parity Grid.** A 4×4 floor grid. Place cubes so every row and column has an **even** number of lit cells. Level 2's twist: one cell is "corrupted", so find it by checking which row **and** column are odd.
- **Stat effect:** **Logic** gives 1 free reveal per point (it lights a correct cell).
- **Dialogue:** Iva is trapped behind a jammed door and frustrated.
  - "Calm down, I've got this." gives −1 trust.
  - "Tell me what you see." makes Iva give a hint cell.
  - **[Logic 1]** "Is the door on the same circuit as the grid?" opens a shortcut and +2 trust.
- **Beat:** the solved grid spells binary `01001000 …`, which decodes to **HELLO**.
- **Codex 2:** binary and parity bits, and how your phone catches errors.

### Level 3: The Habitat
- **Space:** crew quarters, cozy and lived-in. A bit of story is told through objects (photos, a plant Iva kept alive).
- **Lock part A: Gate Path.** Route power to the cryo bay through AND, OR and NOT gates by placing colored cubes as inputs. 3 switches, 1 output light.
- **Lock part B: Crew Crisis (social).** Hale is panicking about the Signal. Read 3 short messages and pick what Hale actually needs: facts, reassurance, or a task. Wrong picks aren't fail states; Hale just says more, which gives more clues.
- **Stat effect:** **Rapport** unlocks a 4th "honest" reply that solves it in one step. Logic shows the gate truth table.
- **Choice:** tell Hale the Signal said HELLO (+trust, Hale joins the decode) or keep it secret (+Signal affinity, Static starts speaking to *you*). Each path changes Level 4's dialogue and which ending is reachable.
- **Codex 3:** logic gates, how every computer thinks. Codex 3b: active listening.

---

## 6. RPG systems (real numbers)

| | Rule |
|---|---|
| XP | Lock solved: 100. Optional puzzle: 50. Codex found: 25. Static popped: 1. |
| Operator Rank | Rank 2 at 100 XP, 3 at 250, 4 at 450, 5 at 700, then +300 per rank (max 10). A typical judge is Rank 3–4 by Level 3. |
| Stat points | 1 per Rank. You start with 1 free point, picked at 3:30. Max 5 per stat. |
| **Tuning** | +10% tolerance on wave and frequency puzzles per point. Rank 3 reveals hidden "ghost frequencies", the path to the secret ending. |
| **Logic** | +1 free reveal per Lock per point. Shows truth tables and parity counters. Unlocks "engineer" replies. |
| **Rapport** | Unlocks [Rapport N] replies. +1 extra clue in social puzzles per point. Crew trust gains are doubled. |
| Trust | Hale and Iva each −5…+10. Together with Signal affinity, it decides the ending. |
| Upgrades (optional) | Spend spare cubes at the Supply Bot: a bigger vacuum tank, a faster Compressor, a cube magnet. They make cleaning faster but **never** open doors. |

**Endings** (the existing ending IDs, kept):
- `clear_channel`: high trust. You and the crew boost the Signal home.
- `first_contact`: balanced. You answer the Signal together.
- `become_signal`: high Signal affinity. You join it.
- **Hidden 4th ending:** find all 5 ghost frequencies.

---

## 7. Levels 4–6 (after State; build only once 1–3 are polished)

| Level | New puzzle | Story |
|---|---|---|
| 4 · The Array | **Morse Relay**: blinking lights plus beeps, with a visual-only mode. | The message forms: a location. |
| 5 · The Cryo Bay | **Filter the Noise**: sliders pull a voice out of the static. Plus a 3-person social puzzle. | Waking the crew. Who do you wake first? |
| 6 · Deep Signal | A combination Lock that uses every mechanic. | The ending choice. |

---

## 8. A judge walkthrough for each type

| Judge | What happens in their first 5 minutes | Built for them |
|---|---|---|
| Weak laptop or Chromebook | The link loads in about 10–15 s and holds 30 FPS. | Low-poly rooms, auto "Low" quality, a build under 30 MB, no real-time shadows. |
| Never plays games | Clicks a marker, holds click on a blob, gets a happy *pop*. | Easy controls by default, one goal line, a hint after 3 wrong tries, no death and no fail timer. |
| Expert gamer or developer | Spots that cubes are puzzle bits and that stats change the puzzles. | Free mode, optional puzzles, the hidden ending, JSON-driven design and the bot shown in the video. |
| Teacher | Reads codex cards: real binary, parity and logic gates. | Codex screen, "learn more" lines, social puzzles about listening. |
| Accessibility needs | Colorblind: shapes on every cube. Deaf: captions plus visual Morse. Motor: click-only. | Text size, captions, slow-mode on all timers, remappable keys. |
| Story fan | Hale's voice in the dark at 0:10, then HELLO at 8:30. | Crew who react to your choices, 4 endings. |
| Rule checker | Plays over 3 minutes, sees no weapons or blood, credits on the menu. | ESRB E. All audio is synthesized; all models are the team's own. |
| Short on time | Uses "Skip to Level 3" on the title screen. | A clearly labeled judge shortcut. |

---

## 9. Educational hook (bonus points)

- **Every Lock = one real concept:** frequency, parity, logic gates, Morse, signal-to-noise.
- **The codex** has 1 short card per puzzle with a real-world example (radio telescopes, QR codes, phone error correction).
- **Social value:** the Crew Crisis puzzles reward listening and asking what someone needs over just "fixing" things.
- In the video and portfolio, say it plainly: *"You learn how real computers send messages by solving puzzles."*

---

## 10. Art, audio and the WebGL budget

- **Look:** cozy low-poly sci-fi. Dark navy rooms, warm amber lights, and the Static as glowing purple-cyan fuzz. It's readable on a cheap screen.
- **Budget:**
  - under 30 MB build (Brotli plus a decompression fallback)
  - under 50k triangles on screen
  - 1 directional light plus baked or unlit emissives
  - no real-time shadows
  - Static pooled at 80 blobs max
  - target 30 FPS on a cheap Chromebook
- **Audio:** keep the existing procedural `SynthClips`. Add a soft hum per room, a vacuum *slurp*, a *pop*, a cube *thunk*, and a radio crackle for dialogue.
- **Juice:** squash-and-stretch on Static, screen shake on the Compressor, floating "+XP" text, a big chime on each Lock.

---

## 11. What carries over from the current project

| Current piece | Status | Note |
|---|---|---|
| `mail.json` + `MailDirector` (Hale, Iva, Static, Supply Bot; `requires` gates) | **Adapt** | Becomes radio dialogue. The `requires` field takes stat checks. |
| 3 endings in `tree.json` | **Keep** | Add the hidden 4th. |
| `SynthClips`, `AudioManager` | **Keep** | No asset licensing problems. |
| `SaveManager`, `EventBus`, `JsonUtil`, `SettingsManager` | **Keep** | Engine plumbing. |
| `Blob`, `BlobSpawner`, `BlobColor`, `Pool`, `Juice` | **Adapt** | Static becomes 3D blobs; colors and shapes carry over. |
| `Compressor`, `Vacuum` | **Adapt** | Same logic, now in first person. |
| `SequencePuzzle`, `PatchPuzzle` | **Adapt** | Seeds for Morse and Gate Path. |
| `PlaytestBot` | **Adapt** | Makes it walk the Lock flow and time Levels 1–3. |
| `PlayerController`, `CameraDirector`, `HUD`, top-down scene | **Rewrite** | New first-person controller and HUD. |
| Days, rebirth, big skill tree | **Cut** | Replaced by Levels and Rank. |
| `DebugMenu` | **Cut from the web build** | |

---

## 12. Cut list (not building, on purpose)

Combat and enemies, death, multiplayer, physics piles, procedural levels, rebirth/prestige, an inventory beyond cubes, voice acting (text plus radio-beep "voices" instead), and any level past 3 before State.

---

## 13. Schedule (assumes a mid-March 2027 State deadline; confirm the real date with your advisor)

| Dates | Milestone (done means playable in the WebGL link) |
|---|---|
| Dec 17 – Jan 3 | **Graybox:** first-person click-to-move controller, one room, vacuum → Compressor → cubes. Upload to itch.io and test on a Chromebook. |
| Jan 4 – Jan 17 | Level 1 complete: Tune the Dish, XP and Rank, character sheet, Hale dialogue. |
| Jan 18 – Jan 31 | Level 2: Parity Grid, Iva, the HELLO beat. **Go/no-go on first person** (30 FPS on a Chromebook?). |
| Feb 1 – Feb 14 | Level 3: Gate Path, Crew Crisis, the branching choice, the codex. |
| Feb 15 – Feb 28 | Polish: art pass, sound, hints, accessibility, "Skip to Level 3", playtests with 5+ people including 2 non-gamers. |
| Mar 1 – Mar 7 | **Freeze.** Demo video, portfolio with a hand-drawn storyboard, offline semifinal build. Submit early. |
| After State → early May | Levels 4–6, the hidden ending, judges' feedback. Freeze a week before nationals. |

---

## 14. Risks

| Risk | What to do about it |
|---|---|
| First person runs badly in WebGL | Budget in section 10, the Jan 31 go/no-go, and the top-down fallback. |
| Non-gamers get lost in 3D | Click-to-move markers, one goal line, small rooms with one exit each. |
| The rewrite takes too long | Levels 1–3 only before State; reuse the parts marked Keep and Adapt. |
| "It's just a clicker" | Doors open only by puzzles; stats visibly change the puzzles; say so in the first minute of the video. |
| Looks like SCRAPSCRAP | Lead with the decoding puzzles, the crew and the Signal mystery. Original names and art. Name influences honestly in the portfolio. |

---

## 15. Playtest goals (measure them, don't guess)

- A new player reaches Level 3 in **12–16 minutes**.
- **90%** of testers know how to vacuum within 60 s, without help.
- Ask "How do you level up?" The answer must be **"solve puzzles"**.
- Ask "Did your stat choice matter?" At least **70%** say yes.
- Holds **30 FPS or more** on the weakest test device.
