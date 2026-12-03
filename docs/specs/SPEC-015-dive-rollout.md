# SPEC-015 — Dive rollout

- Status: in-progress
- Milestone: M2 (opened by the human on 2026-11-25)
- Depends on: [SPEC-003](SPEC-003-dive.md), [SPEC-002](SPEC-002-jump.md), [SPEC-013](SPEC-013-jump-chain.md), [SPEC-012](SPEC-012-runner-animation.md)

## Fantasy

Dive, and the moment your belly hits the ground, press jump to roll out of it forward and keep your speed, like the forward rollout in Super Mario 64 and Sunshine. Dive again from the rollout to chain dives across a level.

## In scope

- A rollout out of `Diving` once the runner is grounded, and out of `GettingUp`.
- `rolloutSpeed` (vertical launch) and `rolloutDelay` (shortest dive before a rollout).
- `Rollout` on the motor and on `PlayerSnapshot`.
- Presentation: the visual keeps rotating forward from the dive pitch through a full flip, with the tuck pose.

## Out of scope

- Backward rollout (Mario 64 uses it when sliding backward; the dive here only slides forward).
- Jump kick, belly slides down slopes.

## Rules

1. While `Diving` or `GettingUp`, a jump press is remembered for `jumpBufferTime`.
2. A remembered press rolls out on the first tick the runner is grounded and has been diving for at least `rolloutDelay`. A dive on flat ground counts as grounded throughout, so `rolloutDelay` is what keeps a dive from being cancelled on its first frame.
3. A rollout sets state `Upright`, restores the X/Z rotation locks, snaps the body upright facing the dive direction, keeps horizontal velocity, sets vertical velocity to `rolloutSpeed`, and raises `Jumped`.
4. A rollout cannot be cut short by releasing the button.
5. A rollout ends the dive: `diveCooldown` starts at the rollout. Once it clears, the runner may dive again from the air (SPEC-003 rule 9), which makes dive, rollout, dive a chain.
6. A rollout enters or advances the jump chain (SPEC-013): rolling out from a ground dive counts as stage 1 (so landing chains into a double jump and then a triple jump), and rolling out from an air dive launched out of a jump counts as stage 2 (so landing chains straight into a triple jump). Chained jump takeoffs preserve rollout horizontal speed when the stick is held.
8. Air steering aims at the stick direction at the larger of `maxGroundSpeed` and the current horizontal speed, so it steers speed from a rollout without braking it. At or below run speed this is the same as SPEC-001.
7. Presentation only: the visual continues the forward rotation from `divePitch` to a full turn over `rolloutFlipDuration`, pivoting at the body centre, with the `Flip` tuck pose. The capsule never rotates for it.

## Acceptance

Run in `Assets/_Project/Scenes/Gym.unity`.

- [ ] Dive on flat ground and press jump: the runner rolls out forward and keeps most of the dive speed.
- [ ] Dive off a ledge, press jump just before landing: the rollout fires on touchdown.
- [ ] Dive, rollout, land and press jump within `jumpChainWindow`: chains directly into a double jump and then a triple jump, carrying forward momentum.
- [ ] Dive, rollout, dive, rollout covers a straight faster than dive and get-up.
- [ ] Mashing dive then jump instantly does not cancel the dive before `rolloutDelay`.

## Open questions

- Whether diving out of a rollout should be allowed (it is here). Decide after playtest.
