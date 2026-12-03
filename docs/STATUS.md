---
working_title: Tumble
unity_version: 2021.3.25f1
render_pipeline: built-in
active_milestone: M2
next_milestone: M3
implementation_allowed: true
netcode: deferred
session_size_target: 8
---

# Status

This file is the on/off switch for implementation. If it disagrees with another doc, this file wins until a human updates it.

## Now

**M2 — Dive and recover — is implemented and awaiting the human feel playtest.** Specs: [SPEC-003](specs/SPEC-003-dive.md), [SPEC-004](specs/SPEC-004-stumble.md), and the M2 side-tracks opened by the human: [SPEC-012](specs/SPEC-012-runner-animation.md), [SPEC-013](specs/SPEC-013-jump-chain.md), [SPEC-014](specs/SPEC-014-side-flip.md), [SPEC-015](specs/SPEC-015-dive-rollout.md).

M1 passed its feel playtest and is done.

Done so far in M2:

- `PlayerMotor` runs the full state machine: `Diving` (burst speed, authored belly-dive pitch, weak steer, cooldown, upward kick, dive rollout), and `GettingUp` (the automatic post-dive recovery, slerp upright then locks return), all timed off `RoundClock`. There is no knock-down state; ADR-0008 is implemented.
- The dive ends by itself: burst, slide under `groundDeceleration`, then `GettingUp` once the slide is slower than `diveRecoverSpeed`, then `Upright` with `GotUp`. No input and no delay, so the runner never keeps sliding on with the controls gone.
- Ground detection probes the capsule collider's own bounds instead of the rigidbody root, with a ray fallback for a cast that starts inside the floor. The old root probe missed the floor once the body pitched, which left the dive holding `diveSpeed` forever.
- Jump chain (`doubleJumpSpeed`, `tripleJumpSpeed`, `jumpChainWindow`), side flip (`sideFlip*`), and the dive rollout (`rolloutSpeed`, `rolloutDelay`) on top of the dive.
- Runner animation: `RunnerAnimator` drives locomotion, an airborne blend tree, dive, get-up, takeoff stretch, landing squash with rebound, the triple-jump front flip, the side flip, and the rollout roll. `A_Runner_Dive` and `A_Runner_GetUp` are Blender-authored FBX clips; the air poses and the Flip tuck are Unity-authored `RunnerPoseClips` `.anim` assets.
- The M2 knock-down sweeper is gone with the stumble. M3's obstacle returns as a pushing hazard (SPEC-009).
- Edit Mode tests pass. A Play Mode suite (`Tumble.Tests.PlayMode`) proves the dive starts on the edge, resolves to `Upright` on its own, ends stopped and upright, covers more ground than a run over the dive window, and respects the cooldown.

Tuning passes are in [tuning-log.md](tuning-log.md): the variable-height jump (2026-10-19), the higher Sunshine-style jump and the jump chain / side flip numbers (2026-11-25), and the dive recovery fields.

Remaining before advancing to M3:

1. Human playtests `Assets/_Project/Scenes/Gym.unity`: the dive pitches, slides, and gets up on its own; a jump during the dive rolls out; ordinary movement never knocks the runner down.
2. Log any further feel changes in [game-feel.md](game-feel.md) + [tuning-log.md](tuning-log.md).
3. Then set `active_milestone` to M3 and move the M2 specs (and SPEC-002) to `done`.

## Next

**M3 — Camera, fall, one real obstacle.** Specs: [SPEC-006](specs/SPEC-006-camera.md), [SPEC-008](specs/SPEC-008-fall-respawn.md), [SPEC-009](specs/SPEC-009-obstacle-clock.md). Do not start until the M2 gate passes and this file names M3.

## Off limits until their milestone is named here

- Grab, camera polish, obstacles, round flow, UI, netcode, matchmaking, cosmetics.
- Changing the render pipeline.
- Replacing the fixed timestep (`0.02`) or gravity (`-9.81`).

## How to advance

1. Finish the active milestone's acceptance checks.
2. Set `active_milestone` to the next id from [milestones.md](milestones.md).
3. Point `next_milestone` one step further.
4. Leave `implementation_allowed` as the human set it.
