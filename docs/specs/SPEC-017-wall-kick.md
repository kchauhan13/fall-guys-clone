# SPEC-017 — Wall Kick

- Status: draft
- Milestone: M3 (vertical platforming)
- Depends on: [SPEC-001](SPEC-001-locomotion.md), [SPEC-002](SPEC-002-jump.md), [SPEC-012](SPEC-012-runner-animation.md)

## Fantasy

Jump into a steep wall, feel the runner catch and slide down for a beat, and press jump to kick off upward and away—turning vertical shafts and walls into Sunshine-style climbing playgrounds.

## In scope

- Detecting airborne contact with a near-vertical `Ground` or `Obstacle` wall (normal angle above `slopeLimit`, near horizontal).
- Brief wall-slide friction (`wallSlideMaxFallSpeed`) while pressing into the wall.
- `wallKickGraceTime` after touching/leaving a wall where `JumpPressed` fires a Wall Kick (`wallKickUpSpeed`, `wallKickAwaySpeed` along wall normal).
- Snapping `facingYaw` away from the wall on kick and suppressing instant re-steering back into the wall for `wallKickSteerLock`.

## Out of scope

- Ledge mantling/grabbing, sliding up walls, diving into a wall to bonk/wall-kick (that can be evaluated separately after base wall kick feels good).

## Rules

1. While airborne and `Upright` (with downward or low upward velocity below `wallSlideEngageSpeed`), touching a wall collider whose surface normal is within `wallNormalTolerance` of horizontal puts the runner into a wall-contact state while stick input points toward the wall.
2. During wall contact, downward speed is clamped to `wallSlideMaxFallSpeed`.
3. `JumpPressed` during wall contact or within `wallKickGraceTime` launches the runner with vertical velocity `wallKickUpSpeed` and horizontal velocity `wallKickAwaySpeed` along the flat wall normal, snaps `facingYaw` to that direction, and raises `Jumped`.
4. For `wallKickSteerLock` seconds after a Wall Kick, air acceleration cannot steer back toward the kicked wall normal, preventing accidental single-wall climbing.
5. Wall Kick resets `jumpChain` to stage 1 so landing after a wall kick allows normal ground jumping without unintended triple jumps.

## Acceptance

Run in `Assets/_Project/Scenes/Gym.unity` against `Wall_2.5m` or `Slab_70`.

- [ ] Jumping into the 2.5 m wall and pressing jump kicks cleanly upward and away.
- [ ] Jumping between two parallel walls allows chaining alternating wall kicks upward.
- [ ] Walking along a wall on the ground never triggers a wall slide or wall kick.

## Open questions

- Whether jumping into a wall while `Diving` should rebound into a brief bonk or immediately allow wall slide.
