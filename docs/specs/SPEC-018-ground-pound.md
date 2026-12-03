# SPEC-018 — Ground Pound

- Status: draft
- Milestone: M3 (precision landing)
- Depends on: [SPEC-002](SPEC-002-jump.md), [SPEC-012](SPEC-012-runner-animation.md)

## Fantasy

Tap crouch/pound mid-air to flip, freeze horizontal momentum over a tiny target, and slam straight down onto the platform—ending a soaring triple jump or side flip with razor-sharp precision.

## In scope

- Mid-air Ground Pound input (new `PoundPressed` command or dedicated binding while airborne and `Upright`).
- Brief mid-air hang (`groundPoundHangTime`) that zeroes horizontal velocity before accelerating downward at `groundPoundSpeed`.
- Short landing recovery (`groundPoundRecoverTime`), with an optional jump out of recovery.

## Out of scope

- Shockwave attacks, breaking blocks, ground-pound-jump boost (can be added as a follow-up rule once the slam feels crisp).

## Rules

1. `PoundPressed` while airborne and `Upright` (at least `groundPoundMinHeight` above ground) enters `GroundPounding`: horizontal velocity is zeroed, vertical velocity is held at 0 for `groundPoundHangTime`, and `Visual` performs a rapid forward flip.
2. After `groundPoundHangTime`, vertical velocity is set to `-groundPoundSpeed` straight down until `Grounded` becomes true.
3. On landing, `Landed` fires with peak impact speed, triggering heavy squash + dust ring, and the runner settles for `groundPoundRecoverTime` before returning to `Upright`.
4. Pressing `Jump` during `groundPoundRecoverTime` exits immediately into a stage 1 jump (or high bounce if desired in tuning).

## Acceptance

Run in `Assets/_Project/Scenes/Gym.unity`.

- [ ] At the apex of a triple jump or side flip, pressing Ground Pound stalls horizontal drift and drops straight onto the 1 m pad (`Pad_1m`).
- [ ] Pressing Ground Pound right near the floor does not misfire on normal hops.

## Open questions

- Pick the keyboard/gamepad binding (`LeftCtrl` / `C` and `<Gamepad>/leftShoulder` or `buttonEast`) and whether to add a `MotorState.GroundPounding` enum value in `contracts.md`.
