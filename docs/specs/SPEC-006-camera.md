# SPEC-006 — Camera

- Status: tuning
- Milestone: M3
- Depends on: [SPEC-001](SPEC-001-locomotion.md), [SPEC-003](SPEC-003-dive.md)

## Fantasy

You always know where the runner is facing and where the next hazard is. Hits have a hint of weight. The horizon stays level.

## In scope

Orbit camera, camera-relative motion already provided by `LookYaw`, collision pull-in, dive FOV kick. Cinemachine **2.x** is the rig. A hand-written orbit is allowed only if it still writes the same `LookYaw` the motor already uses.

## Out of scope

Photo mode, split screen, first person, camera shake on every footstep.

## Rules

1. The rig follows the runner chest, not the feet, at `cameraDistance`, `cameraHeight`, and `defaultPitch` from `CameraProfile`.
2. Mouse and right-stick look update yaw and a clamped pitch. Yaw is copied into the command each tick. Pitch never goes into the motor.
3. Horizontal position smoothing uses `cameraPositionDamp`. Vertical tracking uses a bounded `verticalDeadzone` and `verticalFollowDamp` so small hops stay calm while high jumps keep the runner in frame, plus height-aware `airZoomOut` and `airPitchBias` when high above ground so the drop shadow and landing target remain visible.
4. When moving laterally without manual camera input for `autoFollowDelay`, the camera gently orbits toward the travel direction at up to `autoFollowSpeed` (suppressed when running toward the camera so side-flip setups stay steady).
5. Pressing Recenter (`Right Mouse` / `R` / `Gamepad Left Shoulder`) smoothly snaps yaw behind the runner and eases pitch toward `defaultPitch` over `recenterDuration`. Manual look input cancels it immediately.
6. A collision along the view line from the runner's actual chest pulls the camera in immediately and eases back out when clear. It does not pass through walls or into the capsule.
7. On `Dived`, FOV becomes `cameraFov + diveFovKick` and returns over `diveFovDuration`. The rig keeps its yaw and does not roll with the belly dive.
8. Qualifying or falling does not blend to a different camera in this spec.

## Acceptance

- [ ] Moving the mouse or right stick turns the run direction without a separate rotate key.
- [ ] Running around turns gently swings the camera behind you after `autoFollowDelay`, while running back toward the camera does not spin it.
- [ ] Pressing Recenter snaps behind the runner cleanly.
- [ ] During high double/triple jumps and dives, the runner stays cleanly framed and the drop shadow remains visible.
- [ ] Standing against a wall does not leave the camera inside the wall or inside the runner.
- [ ] A dive widens FOV briefly and returns; the horizon stays level.

## Open questions

None.
