# LAST STOP — Game design baseline

Genre: 2D bus survival roguelike, Unity 6, C#.
This file has three parts: **approved rules** (director-approved, binding), **current build vs. approved design** (what the code does today), and **open questions and proposals** (not approved). Detailed specs live in `Docs/Specs/`. The release plan lives in `Docs/Roadmap.md`.

---

## 1. Approved rules

### 1.1 Core loop
- **Exterior:** top-down view. The moving bus fires its weapons automatically at approaching enemies. The character fights only inside the bus. The exterior simulation continues while the interior is shown.
- **Interior:** top-down manual combat inside the bus (8-direction movement). Enemies breach the bus while the exterior simulation continues. The player switches views to fight intruders, then returns outside while both simulations continue.
- **Intrusion:** each exterior enemy touching the bus enters the interior one-for-one **while the interior has free capacity**. Capacity is above the 50-enemy warning (example value 60, not final).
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
- Enemy spawning follows travel progress (distance), with a minimum spawn rate while the bus is stopped. Exact rates remain subject to review.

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
- Exact designs need model-sheet approval. Art spec: `Docs/Sprint1/Art.md`.

All exact numbers (damage, timings, ranges, capacity, slowdown) remain subject to director review unless a spec marks them approved.

---

## 2. Current build vs. approved design

The playable prototype (Windows build of 2026-11-19) implements the earlier baseline. The following approved changes are **not implemented yet**:

| Area | Current build | Approved design |
|---|---|---|
| Interior view | Side-view, left/right movement | Top-down, 8 directions (`Docs/Specs/InteriorTopDown.md`) |
| Intrusion | Always 1:1, no capacity | 1:1 while capacity remains, clinging when full |
| Arrival | 480 s timer (`DemoDurationSeconds`, `Assets/Scripts/LastStopPrototype.cs:44`) | Distance-based, slowed by clinging enemies |
| Enemy targeting | Fixed attack distances, no detection range | Per-creature detection range (interior only) |
| Player/enemy collision | Pass through | Enemies block the player |
| Rapid-fire card | +1 damage | Faster fire rate |
| Art | Downscaled AI images, side-view interior sprites | HD pixel art, 8 directions |
| Hit feedback | Basic sound and pose | Shake, flash, hit-stop, simultaneous-hit accent |

---

## 3. Open questions and proposals (not approved)

Decide these before or during implementation. Each spec lists its own questions with recommendations.

- **Capacity, slowdown and minimum spawn numbers:** capacity 60, 8% per clinging enemy, stop at 13 are proposals; the minimum spawn rate while stopped is not yet proposed.
- **Top-down interior details still open:** bat arc angles and range, interior-hit feedback while viewing the exterior, camera resolution, combo animation sharing. `Docs/Specs/InteriorTopDown.md` section 8.
- **Exterior engagement:** with a fully automatic exterior, players may stay inside. Proposed active exterior actions (focus fire, short engine boost, priority target marking, timed resource pickup) are new mechanics and need approval. See `Docs/Roadmap.md`.
- **Follow-up systems:** endless driving, intermediate stops, resources, facilities, route choice, manual bus steering, bus customization, difficulty levels. Timing and effects require director approval.
