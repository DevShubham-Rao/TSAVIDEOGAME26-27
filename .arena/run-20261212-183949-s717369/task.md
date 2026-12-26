# Task

The user (a high-school student entering the TSA High School Video Game Design event, 2027–28) asked, in their own words:

> "Using the info play from a judges POV laptops bad computers low understanding of games as a whole or a high understanding and everything else that the judges could be and make a plan for the best game possible to submit"

So: **write a plan for the best possible game to submit to TSA HS Video Game Design 2027–28**, starting from the team's existing Unity project, "Signal Lost: Static Sweeper". Evaluate it from the point of view of every kind of judge who might score it, then plan what to build and change. The judges include:
- judges on weak or old laptops, low-end school Chromebooks, and different browsers;
- judges who barely understand games;
- judges who are expert game designers or developers;
- any other kind of judge you can reasonably expect.

The deliverable is the plan itself, written for the student team. It is not code.

## This year's theme (verbatim)

> **Video Game Design. Theme:** Create a deep space-themed RPG where the primary method of progression is puzzle-solving rather than combat.
>
> **Challenge:** Your game must include core RPG elements (such as character stats, a leveling system, or branching dialogue), but you may not include traditional combat. Instead, players must use their character's skills and stats to solve environmental, logical, or social puzzles to survive the dangers of deep space.

## Official event rules and rating form

Full guide: `C:\Users\jimmy\Downloads\HS - Video Game Design (1).pdf` (8 pages). Read it. The key facts are:

- **Entry and judging rules**
  - The entry is three things, all online by mid-May 11:59pm ET: a game URL, a demo video URL and a documentation PDF.
  - Entries that require a software download, running a `.exe`, or a request for access **will not be judged**.
  - The game must be a hyperlink to the online game, playable on **all computers and browsers**, from the deadline until the end of nationals.
  - The coordinator confirms with judges whether games are playable "by using different devices and/or browsers".
  - Go/No-Go checks: the game is playable, and the portfolio PDF is submitted. Fail either and the entry is not evaluated.
- **Content rules**
  - The game must be rated ESRB E. No weapons or violence.
  - It must be the team's original work. Non-team work needs documented license or permission.
  - Instructions must be clear. Judges must be able to **play to the 3rd level**.
  - Play must last **more than 3 minutes** (5-point deduction otherwise). Timing starts at the first image or sound.
- **Demo video:** under 5 minutes (5-point deduction otherwise). It must include a how-to-play tutorial, at least one level being played, and the code, scripts, files and engine. It must show no identifying info except the team ID.
- **Portfolio PDF, in this order**
  - Title page.
  - Purpose, description, target audience, how to play and a list of controls (max 2 pages).
  - A **hand-drawn storyboard**.
  - The Student Copyright Checklist.
  - Permission letters (if any).
  - Resources and AI Reflection (max 4 pages). GenAI is permitted.
- **Preliminary game design (70 points)**

  | Criterion | Weight |
  |---|---|
  | Creativity and Artisanship | x2 |
  | Technical Skill | x2 |
  | Storyline/Flow of the Game | x1 |
  | Overall Appeal | x2 |

  - Each criterion is scored 1–4 minimal, 5–8 adequate or 9–10 exemplary.
  - "Exemplary" means: highly creative and well-crafted; original, highly artistic, with evidence of programming skill; well-organized and flowing smoothly from one scene or level to the next; innovative and entertaining, easy and enjoyable to play.
  - Judges evaluate the **first three levels** of the game.
- **Preliminary video and portfolio (50 points, each x1):** Video Demonstration, Portfolio Components, Game Directions and Control Function, Storyboard, and Resources and AI Reflection.
- **Semifinal (60 points):** a 5-minute presentation plus a 10-minute interview, run by 2 team members on their own **battery-powered device with no internet or electricity provided**.

  | Criterion | Weight |
  |---|---|
  | Presentation | x2 |
  | Organization | x1 |
  | Team Participation | x1 |
  | Knowledge | x1 |
  | Articulation (design process, leadership, 21st-century skills) | x1 |

- **Bonus:** up to 10 points for unique or exceptional features, or exemplary educational and social value.
- **Rule violations:** a 20% deduction.
- **Total:** 180 points.

## The existing project (starting point)

- **Project:** the Unity 2022.3.43f1 project at `C:\Users\jimmy\OneDrive\Documents\GitHub\TSAVIDEOGAME26-27\TSAPROJECTSIGNALLOST`.
  - Read `GAME_BREAKDOWN.md` and `README.md` in that folder first. They cover the plot, every mechanic and the design reasoning.
- **Content:** data-driven JSON in `Assets/StreamingAssets/Data/`: `balance.json`, `tree.json`, `mail.json`, `events.json`, `cutscenes.json`, `tutorial.json`.
- **Code:** C# under `Assets/Scripts/`. The folders are Core, Gameplay, Systems, Systems/Events, UI and Juice.
- **Tech:** URP, Input System 1.7, TextMeshPro. The UI is built in code. The scenes are built by Editor scripts.
- **Genre:** an idle/incremental "space janitor" game set on a deep-space relay station.
  - **Core loop:** click to pop static "blobs", sweep them, sort them into colored chutes (with a combo multiplier), and crunch them in a compressor for "Data".
  - **Progression:** Data is spent in a skill tree (with Antenna levels gating upgrades).
  - **Story:** told through day-by-day mail with characters, where reply choices change trust scores. It ends in 3 endings, plus a rebirth system (Echoes / Deep Signal).
  - **Puzzle events:** short timed mini-events (mash, patch, rush, sequence, swarm).
- **Current state**
  - A Windows `.exe` build exists. **No WebGL or browser build exists yet.**
  - There is an automated playtest bot. In the last balance pass, a full run reached the finale around day 12–26 depending on play style.
- **Known weak fit with the theme**
  - Progression is mainly earning currency and buying upgrades, not solving puzzles.
  - There are no explicit character stats or levels that the player uses to solve puzzles.
  - The mail choices exist, but they are not stat checks.

## Constraints

- The team is high-school students. The plan must be realistic for a small student team working until the mid-May deadline.
- The plan may recommend keeping, changing, reworking or replacing parts of the existing game. Changing or replacing must be justified against the rubric and the theme.
- Do not change any files. Produce the plan only.

## What done looks like

A plan the team can act on directly. It should be specific to this project and this rubric, cover every kind of judge, and say what to build, change and cut, in what order, and why.
