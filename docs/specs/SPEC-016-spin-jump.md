# SPEC-016 — Spin Jump

- Status: draft
- Milestone: M2 (Sunshine moveset expansion)
- Depends on: [SPEC-002](SPEC-002-jump.md), [SPEC-012](SPEC-012-runner-animation.md)

## Fantasy

Twirl the stick in a circle (or tap the spin input) and jump: the runner corkscrews high into the air with a slow, floaty descent—Super Mario Sunshine's signature stall jump for lining up tight landings without FLUDD.

## In scope

- Detecting a full stick rotation (`spinWindow`) while grounded and upright (plus an optional keyboard-friendly spin modifier/action in `LocalCommandSource`).
- Launching at `spinJumpSpeed` with lighter descent gravity (`spinFallGravityMultiplier`) and full `airControlMultiplier` steering.
- `SpinJumping` flag on `PlayerMotor` and `PlayerSnapshot`.
- Presentation: rapid yaw spin of `Visual` over the ascent and descent, plus spiral dust puffs.

## Out of scope

- FLUDD hover nozzle, spinning attack hitboxes.

## Rules

1. Rotating `Move` through at least 270° of stick angle within `spinWindow` while grounded and `Upright` arms a spin state for `spinArmDuration`.
2. Pressing `Jump` while armed launches a Spin Jump: vertical velocity becomes `spinJumpSpeed`, horizontal speed is preserved up to `maxGroundSpeed`, and `Jumped` is raised.
3. A Spin Jump cannot be cut short by releasing the jump button, and uses `spinFallGravityMultiplier` while falling so the runner descends slowly and readably.
4. A Spin Jump breaks the jump chain (SPEC-013), and diving out of a Spin Jump cancels the slow fall.
5. Presentation only: `Visual` spins around Y at `spinVisualDegreesPerSecond` until landing; the capsule and `LookYaw` do not spin for it.

## Acceptance

Run in `Assets/_Project/Scenes/Gym.unity`.

- [ ] Twirling the stick and pressing jump launches higher than a single jump with a floaty, steerable descent.
- [ ] Normal curved running turns do not accidentally arm a Spin Jump.
- [ ] Diving out of a Spin Jump immediately transitions into the normal dive arc.

## Open questions

- Decide keyboard fallback binding (`Q` or double-tap turn) for players without an analog stick.
