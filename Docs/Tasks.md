# Work queue

Status values: TODO / IN PROGRESS / BLOCKED / REVIEW / DONE. Mark DONE only with evidence (Unity compile, test results or play capture).
Milestones are defined in `Docs/Roadmap.md`. Past verification records (side-view prototype, 2026-11-11 to 2026-11-19) are in `Docs/Verification/History-2026-11.md`.

## Now — M1 setup (Unity on the director's PC)
- DONE - Development: test foundation PR-2 merged (PR #16, 2026-12-01; EditMode 5/5, PlayMode 32/32 on the director's PC), reflection-based PlayMode rule baseline (T03 to T25, rapid-fire T28a to T28c, extra rule tests E1, E2, E3, E5). Categories Rule / CurrentBuild / Tuning, one per test; Rule tests never assert Tuning numbers. Arrival is reached through `PrototypeProbe.ArrivalProgress` / `ForceArrivalOnNextFrame()`, to be replaced in the distance-based arrival PR. Decisions 2026-12-01: 0.8 s interval locked as "0.8 s plus at most one frame" (Tuning); 7 damage, 0.8 s and target-change reset are not approved numbers (Tuning); same-frame defeat vs. arrival left untested; R key not simulated (Restart() by reflection).
- TODO - Development: test foundation PR-3 (optional, needs approval): rule-logic refactor plus EditMode tests (`Docs/Sprint1/Development.md` section 4).

## Next — M1 core system rework (`Docs/Roadmap.md`)
- IN PROGRESS - Development: top-down interior in small PRs (PR-0 to PR-7 in `Docs/Specs/InteriorTopDown.md`). PR-0 (baseline tests) done via PR #15 and #16. PR-1 (constants in `LastStopInteriorLayout`) merged in PR #17. PR-2 (layout A blocks, 8-way movement, bat arcs, aim snap, vector knockback, Space-release rule; decisions 2026-12-01 in InteriorTopDown section 8 item 13) in REVIEW.
- TODO - Development: interior capacity, clinging, bus slowdown and distance-based arrival (`Docs/Specs/BusCapacity.md`).
- TODO - Development/Sound: stronger hit feedback (shake, flash, hit-stop, simultaneous-hit accent).
- TODO - UI: the intrusion hint ("Tab으로 내부를 확인하고 Space로 막으세요", `LastStopPrototype.cs`) has no movement hint, and the left loadout panel covers part of the door in layout A (InteriorTopDown 2.5). Needs UI copy and placement.
- TODO - Producer: first playtest against `Docs/Playtest.md` once the top-down interior is playable.

## Waiting on director decisions
- REVIEW - Top-down interior spec: all questions decided (2026-11-27/30) (`Docs/Specs/InteriorTopDown.md` section 8).
- REVIEW - Bus capacity spec: direction, distance-based spawning, capacity 60 and 8% slowdown approved; minimum spawn 30% approved; capacity-difficulty link deferred (`Docs/Specs/BusCapacity.md` section 5).
- REVIEW - Art spec: open questions at the end of `Docs/Sprint1/Art.md`; MVP asset scope at its top.
- TODO - Planning: proposal for exterior engagement (why players should look outside); see `Docs/Roadmap.md` proposals.
- TODO - Planning: difficulty system proposal (entry stagger values already set); timing needs approval.

## Art and audio (needs image or audio tools, not text-only agents)
- DONE - Art: player and zombie model sheets approved 2026-11-30 (`Docs/Media/ModelSheets/`).
- REVIEW - Art: zombie MVP animation drafts (Walk, Attack, Hit × 5 directions, Death D) complete (2026-11-30); need post-processing.
- REVIEW - Art: player MVP animation drafts (Walk, Idle, AttackA, Hurt) for all 5 drawn directions (2026-11-30, `Docs/Media/AnimationDrafts/`); need post-processing.
- TODO - Art: MVP animation rows (Idle, Walk, AttackA, Hurt / Walk, Attack, Hit, Death) from the approved sheets (`Docs/Sprint1/Art.md`).
- BLOCKED - Roof weapon art: earlier 4-direction side-view concept failed review; respecified as 8-direction top-down in `Docs/Sprint1/Art.md` A6.
- TODO - Sound: arrival cue and isolated game-audio listening check (`Docs/Sprint1/Sound.md`).

## Known code issues (from Sprint 1 reports)
- TODO - `LastStopPrototype.cs:281-282` loads `Art/LastStop_BusBody_v2` and `Art/LastStop_BusWheels_v2`, which are not in `Assets/Resources/Art`.
- TODO - `exteriorPlayer` (`LastStopPrototype.cs:63`) is never assigned but is used at `:1084` (currently unreachable).
- TODO - Interior enemies copy the exterior top-down sprite in `SeparateInteriorEnemyVisual` (`LastStopPrototype.cs:807`).

## Done
- DONE - 2026-11-19 submission build (side-view prototype, 480 s timer arrival). Evidence: `Docs/SubmissionVerification.md`, `Docs/Verification/`.
- DONE - 2026-11-27 Claude/Codex collaboration workflow (`Docs/Collaboration.md`) and Sprint 1 team reports (`Docs/Sprint1/`).
- DONE - 2026-11-27 director decisions recorded in `Docs/GameDesign.md`; art style chosen from two AI mockups (`Docs/Media/StyleReference`).
- DONE - 2026-11-30 local Claude session on the director's PC; Unity 6000.3.15f1 batchmode compile of main `f84fc59`: 0 errors. Editor path on this PC: `D:\Unity\Unity Hub\edtior\6000.3.15f1\Editor\Unity.exe`. Evidence: PR #7 comment (issuecomment-7281710717).
- DONE - 2026-11-30 rapid-fire card raises fire rate (+50% per pick), merged in PR #7. Evidence: compile 0 errors and Play Mode check (interval 0.55 s → 0.367 s → 0.275 s, HUD Lv 2/3, level-up pause, R restart), PR #7 comments issuecomment-7281710717 and issuecomment-7281990564.
- DONE - 2026-12-01 test foundation PR-1 merged (PR #15): `LastStop.Runtime` asmdef, EditMode and PlayMode test asmdefs, T01, T02, T26, T27. Evidence: EditMode 5/5, PlayMode 1/1 on the director's PC (PR #15 description).
