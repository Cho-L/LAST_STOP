# LAST STOP — Game design baseline

Genre: 2D bus survival roguelike, Unity 6, C#.
This file has three parts: **approved rules** (director-approved, binding), **current build vs. approved design** (what the code does today), and **open questions and proposals** (not approved). Detailed specs live in `Docs/Specs/`. The release plan lives in `Docs/Roadmap.md`.

---

## 1. Approved rules

### 1.1 Core loop
- **Exterior:** top-down view. The moving bus fires its weapons automatically at approaching enemies. The character fights only inside the bus. The exterior simulation continues while the interior is shown.
- **Interior:** top-down manual combat inside the bus (8-direction movement). Enemies breach the bus while the exterior simulation continues. The player switches views to fight intruders, then returns outside while both simulations continue.
- **Intrusion:** each exterior enemy touching the bus enters the interior one-for-one **while the interior has free capacity**. Capacity starts at 60, above the 50-enemy warning (approved starting value 2026-11-30, tunable after playtests).
- **Full interior:** when the interior is full, exterior enemies that touch the bus cannot enter and **cling to the bus** instead. The bus slows down in proportion to the number of clinging enemies and stops above a threshold. Removing them restores speed. When interior space frees up, clinging enemies enter one-for-one. See `Docs/Specs/BusCapacity.md`.
- **No sealing mechanic.** Capacity is a full interior, not a closed door.
- **50 interior enemies** is a warning threshold, not an instant defeat.

### 1.2 Health and defeat
- Player and the visible interior core share one survival HP pool.
- Only actual enemy hits reduce shared HP, once per hit. Enemy count, surrounding, clinging and bus slowdown never reduce HP by themselves.
- Shared HP <= 0 is defeat. R restarts after defeat or arrival.

### 1.3 Arrival and spawning
- Arrival is **distance-based**: at full bus speed the run reaches the next stop in eight minutes (480 s). A slowed or stopped bus arrives later.
- Level-up pauses the whole game, including arrival progress, so a run can take longer than eight minutes of real time.
- Enemy spawning follows travel progress (distance), with a minimum spawn rate while the bus is stopped (starting value: 30% of the normal rate, approved 2026-11-30). Exact rates remain subject to playtest tuning.

### 1.4 Interior enemies and the player
- An interior enemy moves toward the core. Each creature type has a **detection range**. When the player enters it, that enemy chases the player; otherwise it attacks the core on arrival. Detection applies only inside the bus. **Exterior enemies always chase the bus.**
- Enemies **block the player's movement**, so the player can be surrounded and isolated.
- The player starts behind the core and can move forward to intercept intruders.
- Exterior projectiles stop tracking an enemy once it enters the bus.
- **Interior entry stagger** will depend on a future difficulty setting: Easy 2 s, Hard 1 s, highest ("impossible") 0 s. Until the difficulty system exists, the current 0.6 s stays.

### 1.4a Top-down interior details (2026-11-30)
- Layout A: straight aisle, fixed camera showing the whole bus, driver on the right.
- Aiming: facing direction first, snapping to a nearby enemy when nothing is in front.
- Enemies separate softly so they do not stack (target: about 10 can attack the core at once).
- Attack distances use body size (player 0.75, core edge 0.35); exact values remain tunable.
- The doorway counter-attack on staggered entering enemies stays.
- Bat arcs: 120° for strikes 1 and 2, 180° for strike 3; ranges stay 1.35 / 1.55 / 2.0. Strike 1 adds a 0.15 knockback. Strike 2 reuses the strike-1 animation mirrored; only strike 3 has its own animation.
- While the player views the exterior, interior hits show an edge vignette, sound and the red action bar; the exterior camera does not shake.
- Camera: 960x540 virtual resolution, PPU 48, orthographic size 5.625.
- PR-2 details (2026-12-01): placeholder colour blocks until the interior art arrives; until PR-3 enemies walk straight from the door to the core; the sweep hits the nearest three; body radii player 0.35 / enemy 0.30 and core footprint 0.85 x 0.45 (tunable); move speed stays 5; after a level-up closes, Space must be released once before the next swing.

### 1.5 Combat feel and upgrades
- Hit feedback (dealing and taking damage) should feel strong: accented audio for simultaneous hits, plus screen feedback such as shake, flash and hit-stop. Simultaneous hits use the S-B aggregated accent (0.35 s window). Global hit-stop only on the third combo strike and when the player is hit (it also pauses arrival progress and the exterior); other hits use local hit-stop.
- The rapid-fire upgrade card ("콩알 연발포") increases fire rate, as its name says, instead of adding damage. Each pick adds +50% of the base fire rate (approved 2026-11-30; may be tuned after playtests).
- Demo scope: three weapons and two support abilities. The full game targets at least seven weapon techs and combinations that can include five parts.

### 1.6 Art direction
- High-resolution pixel art (chosen over high-resolution 2D illustration for crowd readability and animation cost). Characters roughly 64-96 px tall, 8 directions (5 drawn plus mirroring).
- Player: subculture-style (anime-inspired) female character.
- Enemies: zombie-like creatures (replacing the skunk-like critter).
- Bus: the current yellow bus for now. Bus appearance customization is a planned feature, so bus art keeps body, wheels and roof mounts as separate layers.
- Reference mood image: `Docs/Media/StyleReference/A_HD_PixelArt_Interior_Mockup.webp` (AI-generated, not production art).
- Approved model sheets (2026-11-30): `Docs/Media/ModelSheets/Player_ModelSheet_v1.webp`, `Docs/Media/ModelSheets/Zombie_ModelSheet_v2.webp` (AI-generated design references; production sprites still need cleanup). Art spec: `Docs/Sprint1/Art.md`.

All exact numbers (damage, timings, ranges, capacity, slowdown) remain subject to director review unless a spec marks them approved.

---

## 2. Current build vs. approved design

The playable prototype (Windows build of 2026-11-19) implements the earlier baseline. The following approved changes are **not implemented yet**:

| Area | Current build | Approved design |
|---|---|---|
| Interior view | Side-view, left/right movement. **In review (top-down PR-2):** layout A blocks, 8-way movement, bat arcs; camera 5.625 and art still pending | Top-down, 8 directions (`Docs/Specs/InteriorTopDown.md`) |
| Intrusion | Always 1:1, no capacity | 1:1 while capacity remains, clinging when full |
| Arrival | 480 s timer (`DemoDurationSeconds`, `Assets/Scripts/LastStopPrototype.cs:44`) | Distance-based, slowed by clinging enemies |
| Enemy targeting | Fixed attack distances, no detection range | Per-creature detection range (interior only) |
| Player/enemy collision | Pass through | Enemies block the player |
| Art | Downscaled AI images, side-view interior sprites | HD pixel art, 8 directions |
| Hit feedback | Basic sound and pose | Shake, flash, hit-stop, simultaneous-hit accent |

Implemented since that build:
- Rapid-fire card: raises fire rate (+50% of the base rate per pick) instead of damage. Merged in PR #7 (2026-11-30); covered by PlayMode tests T28a and T28b.

Current-build behaviour that these changes will replace is pinned by PlayMode tests in the `CurrentBuild` category, and current numbers that are not director-approved by the `Tuning` category (`Assets/Tests/PlayMode`). Rewrite or delete them in the rework PRs; `Rule` tests must keep passing.

---

## 3. Open questions and proposals (not approved)

Decide these before or during implementation. Each spec lists its own questions with recommendations.

- **Capacity and difficulty:** whether capacity varies by difficulty is deferred until the difficulty system is designed.
- **Exterior engagement:** with a fully automatic exterior, players may stay inside. Proposed active exterior actions (focus fire, short engine boost, priority target marking, timed resource pickup) are new mechanics and need approval. See `Docs/Roadmap.md`.
- **Follow-up systems:** endless driving, intermediate stops, resources, facilities, route choice, manual bus steering, bus customization, difficulty levels. Timing and effects require director approval.
