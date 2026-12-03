# SPEC-014 — Side flip

- Status: in-progress
- Milestone: M2 (opened by the human on 2026-11-25 with the Sunshine-style jump pass)
- Depends on: [SPEC-002](SPEC-002-jump.md), [SPEC-013](SPEC-013-jump-chain.md), [SPEC-012](SPEC-012-runner-animation.md)

## Fantasy

Run one way, yank the stick back, and jump during the turn: the runner snaps around and flips high into the air in the new direction, like the side somersault in Super Mario 64 and Sunshine.

## In scope

- A turnaround check in the motor: grounded, moving at least `sideFlipMinSpeed`, stick pushed at least `sideFlipTurnAngle` away from the current velocity.
- A grace window `sideFlipWindow` after the last tick that passed the check.
- The side flip launch: `sideFlipSpeed` up, `sideFlipForwardSpeed` along the new stick direction, facing snapped to the stick.
- `SideFlip` on the motor and on `PlayerSnapshot`.
- Presentation: a sideways somersault of the visual over `sideFlipDuration`, using the tuck pose.

## Out of scope

- Backflip, long jump, wall jump.
- A skid animation for the turnaround itself.

## Rules

1. Each grounded upright tick, the turnaround check passes when horizontal speed is at least `sideFlipMinSpeed`, the stick is deflected at least halfway, and the angle between the stick direction and horizontal velocity is at least `sideFlipTurnAngle`.
2. A jump that fires while grounded, within `sideFlipWindow` of the last passing check, with the stick still deflected, is a side flip instead of a chain jump.
3. A side flip sets vertical velocity to `sideFlipSpeed`, replaces horizontal velocity with `sideFlipForwardSpeed` along the stick direction, snaps facing to the stick, and raises `Jumped`.
4. A side flip cannot be cut short by releasing the button.
5. A side flip breaks the jump chain (SPEC-013). The jump after its landing is a first jump.
6. A coyote jump, a dive and a teleport never side flip, and a dive or teleport clears the window.
7. Presentation only: the visual rolls through one sideways somersault over `sideFlipDuration`, pivoting at the body centre, and plays the `Flip` tuck pose. The capsule never rotates for it.

## Acceptance

Run in `Assets/_Project/Scenes/Gym.unity`.

- [ ] Running forward, pull the stick back and press jump: the runner turns around and flips high, moving the new way.
- [ ] Pulling the stick only sideways (a 90° turn) and jumping gives an ordinary jump.
- [ ] Standing still, pulling back and jumping gives an ordinary jump.
- [ ] The side flip is higher than a double jump and lower than a triple jump.
- [ ] The flip never changes where the runner lands compared with the same jump without the visual flip.

## Open questions

None.
