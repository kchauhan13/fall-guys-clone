# Tuning log

Append a row when a value in [game-feel.md](game-feel.md) changes. The Start column in that file is the current value. This log is why it changed.

| Date | Field | From | To | Scene | Reason |
|---|---|---:|---:|---|---|
| 2026-10-19 | `stumbleSpeedThreshold` | 8 | 10 | Gym | Runner knocked down by ordinary movement bumps; raised above run speed (7) so only fast hits (dive, sweeper) stumble. |
| 2026-10-19 | `lowJumpGravityMultiplier` | (new) | 4 | Gym | New field for the variable-height (Mario-style) jump: gravity while rising after an early release, cutting a tap into a short hop. See SPEC-002. |
| 2026-10-19 | sweeper `angularSpeed` (Gym `StumbleTestBar`, not a profile field) | 2.5 | 3.25 | Gym | Peak sweep speed raised from ~10 to ~13 m/s to stay clearly above the new `stumbleSpeedThreshold`. |
| 2026-10-26 | `RunnerAnimationProfile` (all fields) | (new) | see game-feel.md, Animation | Gym | New presentation profile for SPEC-012 runner animation. Cycle speeds are first guesses pending real clips; calibrate per clip. |
| 2026-11-04 | `walkCycleSpeed` | 1.5 | 0.85 | Gym | Calibrated to the Mixamo Walk clip: root speed 1.68 m/s × avatar human scale 0.51. |
| 2026-11-04 | `runCycleSpeed` | 3.5 | 2.3 | Gym | Calibrated to the Mixamo Run clip: root speed 4.47 m/s × 0.51. |
| 2026-11-04 | Physics `autoSimulation` (project setting, not a profile field) | off | on | Gym | Was off with no script calling `Physics.Simulate`, so the runner never moved. Fixed step 0.02 and gravity unchanged. |
| 2026-11-25 | `jumpSpeed` | 7.5 | 9.6 | Gym | Playtest feedback: the jump was not high or bouncy enough, and the target feel is Super Mario Sunshine. Full-hold apex 1.62 m to 2.26 m, tap 0.74 m to 1.18 m, still under the 2.5 m wall. Measured by stepping the real motor and physics, standing and running, tap and hold. |
| 2026-11-25 | `riseGravityMultiplier` | 1.7 | 2.0 | Gym | Keeps the time to apex near 0.46 s despite the higher launch speed. |
| 2026-11-25 | `fallGravityMultiplier` | 2.4 | 2.2 | Gym | Rise and fall closer to symmetric for hang time. Air time 0.76 s to 0.88 s. |
| 2026-11-25 | `airControlMultiplier` | 0.35 | 0.6 | Gym | Stronger air steering so the longer jump is steerable. Running full-hold jump now covers 6.2 m (was 5.3 m). |
| 2026-11-25 | `jumpStretch` / `jumpStretchDuration` (Animation) | (new) | 0.18 / 0.20 | Gym | Takeoff stretch for a springier jump. See SPEC-012 rule 10. |
| 2026-11-25 | `landSquash` | 0.15 | 0.28 | Gym | Stronger squash, now followed by a rebound stretch. |
| 2026-11-25 | `landSquashFullImpact` | 12 | 8 | Gym | A full-hold jump now lands at 8.4 m/s, so the old value never reached full squash. |
| 2026-11-25 | `landSquashDuration` | 0.18 | 0.32 | Gym | Room for squash, rebound and settle. |
| 2026-11-25 | `doubleJumpSpeed` / `tripleJumpSpeed` | (new) | 11.9 / 15.8 | Gym | SPEC-013 jump chain. Mario 64 launch ratios 42:52:69 applied to `jumpSpeed`. Measured: 2.25 m, 4.02 m, 6.56 m apex at a run. |
| 2026-11-25 | `jumpChainWindow` / `tripleJumpMinSpeed` | (new) | 0.15 / 4.5 | Gym | SPEC-013. Window on top of the 0.10 s jump buffer. Triple needs about 65% of run speed. |
| 2026-11-25 | `chainStretchBonus` / `tripleFlipDuration` / `flipPivotHeight` (Animation) | (new) | 0.5 / 0.75 / 0.9 | Gym | SPEC-013 presentation: bigger stretch per stage, front flip on the triple. |
| 2026-11-25 | `jumpSpeed` | 9.6 | 10.0 | Gym | Playtest: chain felt much better, asked for slightly higher. Apex 2.25 m to 2.45 m; 10.0 is the most that keeps the single jump under the 2.5 m wall (SPEC-002). |
| 2026-11-25 | `doubleJumpSpeed` / `tripleJumpSpeed` | 11.9 / 15.8 | 12.4 / 16.4 | Gym | Kept the 42:52:69 ratios to the new `jumpSpeed`. Apex 4.16 m and 7.00 m. |
| 2026-11-25 | side flip fields (SPEC-014) | (new) | 14.8 / 1.9 / 3 / 120 / 0.10 | Gym | `sideFlipSpeed`, `sideFlipForwardSpeed`, `sideFlipMinSpeed`, `sideFlipTurnAngle`, `sideFlipWindow`. Mario 64 side flip ratios (62 up, 8 forward). Apex 5.43 m. |
| 2026-11-25 | `sideFlipDuration` (Animation) | (new) | 0.70 | Gym | Somersault finishes at the apex. |
