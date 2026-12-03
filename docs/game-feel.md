# Game feel

This is the only place feel numbers live. [contracts.md](contracts.md) names the fields. When a playtest changes a number, edit the **Start** column here and append a row to [tuning-log.md](tuning-log.md).

These starts are hypotheses for the Gym. They are not sacred. The adjectives below are sacred until the vision changes.

## Adjectives

Weighty. Loose. Committed. Recoverable. Readable.

A good second of motion: the runner eases up to speed, drifts through a turn, hops lower than a cartoon mascot platformer, and stops a little faster than it starts so landings still obey the player.

A bad second of motion: instant full speed, ice with no control, a floaty hang, or a dive that leaves the runner sliding on with no way back to the controls.

## Verbs

### Move

Stick deflection sets a wish speed from zero up to max ground speed. Acceleration is constant while speeding up, so the first steps feel heavy. Deceleration is stronger than acceleration, so releasing the stick stops the runner before a full second passes. Turning lags behind the stick: sharp flicks slide outward, then catch. Slopes up to the slope limit are walkable. Steeper contacts are not sticky walls: the runner keeps control and stays upright.

Air control uses the same wish direction at `airControlMultiplier` of ground acceleration. You can steer a jump. You cannot stop it.

### Jump

A variable-height hop in the style of a classic platformer: tap for a low hop, hold to float up to a capped maximum. The press sets the initial `jumpSpeed`; while rising, holding the button uses the lighter `riseGravityMultiplier`, and releasing early switches to the heavier `lowJumpGravityMultiplier` which cuts the arc short. Holding for about the whole ascent reaches the maximum; you cannot exceed it. Falling always uses the largest `fallGravityMultiplier`. Releasing latches the cut for the rest of that rise, so a mid-air re-press cannot restore the float. Coyote time and a jump buffer forgive lips and early presses. One jump until grounded. The buffer, coyote, and cut all live in the motor so a later server can own them.

Jumping again within `jumpChainWindow` of landing chains into a higher double jump, and a third at a run into a triple jump with a front flip ([SPEC-013](specs/SPEC-013-jump-chain.md)). Running, pulling the stick back and jumping during the turn gives a side flip: the runner snaps around and somersaults high the new way ([SPEC-014](specs/SPEC-014-side-flip.md)).

### Dive

The fastest way across a gap and the easiest way to overshoot a landing. A dive impulse replaces horizontal velocity with `diveSpeed` along the flat look direction, plus a small upward kick so it clears a lip. The body pitches forward into a belly dive over `divePitchTime`, up to `divePitch` degrees: an authored pose the motor drives, not a physics flop. Control during the dive is almost none: stick input can nudge the facing, it cannot cancel the speed. When the duration ends, a grounded runner slides, bleeding speed with ground deceleration. Airborne divers keep their momentum until they land, then slide. When the slide is slow (below `diveRecoverSpeed`), the runner **gets back up by themselves**: the motor slerps the body upright over `getUpDuration` and hands control back. No input, no delay, no knock-down.

Dive is an edge. It cannot restart until `diveCooldown` has passed after the dive ends. Jump does not cancel a dive in the prototype.

### Getting up

There is no knock-down (ADR-0008). The only way to reach `GettingUp` is the end of a dive. The motor slerps the body upright over `getUpDuration`, damps the angular velocity, bleeds off the remaining slide speed, then locks pitch and roll and returns to `Upright`. The runner never loses control to a hit: obstacles shove the upright body, and the body stays upright.

### Grab

A held reach, about a body-width in front of the chest. On contact with another runner or a grabbable prop, a joint holds until the button releases, the distance exceeds `grabBreakDistance`, or either body is mid-dive. Grab is specified in [SPEC-005](specs/SPEC-005-grab.md) and is not part of the first Gym sessions.

## Camera

Third person, behind the runner, orbiting with the mouse or right stick. Movement is relative to camera yaw, and that yaw is written into the command so simulation does not need a camera object.

The camera sits `cameraDistance` back and `cameraHeight` up, with a slight look-ahead along horizontal velocity. Position damping is short, so hits have a beat of weight and then catch up. Dive adds `diveFovKick` for `diveFovDuration`, then returns. The rig pulls closer when geometry blocks the view. It never clips inside the runner.

M1 may use a stiff orbit with no FOV kick. The adjectives still apply: the runner stays readable in frame, and the horizon does not roll.

## Course readability

- Ground, hazard, and finish use three distinct blockout colors, documented in [content-pipeline.md](content-pipeline.md).
- A hazard telegraphs its path with its shape and a repeating motion. No instant-on hitboxes.
- The safe line is visible from the round start camera for at least the first obstacle.
- Failures in the Gym respawn at the last checkpoint in under a second, with no results screen.

## Juice hooks

Presentation listens. It does not decide gameplay. The motor raises these moments: started moving, jumped, dived, landed, got up, grabbed, grab broke, qualified, fell.

M1 needs no VFX. The hooks exist in the API so later juice does not reach into the motor and write velocity.

## Starting profile

Units are seconds, meters, and meters per second unless noted. Gravity in Project Settings stays **−9.81**. Extra heft on jumps is the multiplier on the motor, applied as additional downward acceleration.

| Field | Start | Acceptable | Feel note |
|---|---:|---|---|
| `maxGroundSpeed` | 8.5 | 5–10 | Brisk Sunshine run stride |
| `groundAcceleration` | 30 | 12–40 | ~0.28 s to full speed; snappy start without instant snap |
| `groundDeceleration` | 34 | 14–45 | Crisp stop on release |
| `turnResponsiveness` | 14 | 4–20 | Higher catches the stick faster; 14 carves turns crisply while keeping >120° reversals for side flips |
| `airControlMultiplier` | 0.75 | 0.2–0.9 | Firm Sunshine mid-air steering; light neutral drag settles tight landings |
| `slopeLimit` | 50 | 40–55 | Degrees |
| `jumpSpeed` | 12.6 | 6–14 | Initial upward speed on press. Full-hold apex ~3.4 m (~1.9× body height), snappy ~1.07 s air time |
| `riseGravityMultiplier` | 2.3 | 1.2–2.8 | Total gravity scale while rising and the button is held (full-height jump) |
| `lowJumpGravityMultiplier` | 5 | 3–6 | Total gravity scale while rising after an early release. Cuts the hop short for a tap |
| `fallGravityMultiplier` | 2.8 | 1.8–3.2 | Total gravity scale while falling. Snappy bounce cadence |
| `doubleJumpSpeed` | 15.6 | 10–17 | Second jump in a chain (SPEC-013). Mario 64 ratio (52/42) on `jumpSpeed`. Apex ~5.2 m |
| `tripleJumpSpeed` | 20.6 | 13–22 | Third jump in a chain. Mario 64 ratio (69/42). Apex ~9.1 m, cannot be cut short |
| `jumpChainWindow` | 0.22 | 0.08–0.30 | Seconds after landing in which the next jump continues the chain |
| `tripleJumpMinSpeed` | 5 | 3–6 | m/s at takeoff the triple needs. Slower gives a first jump |
| `sideFlipSpeed` | 18.6 | 12–20 | Side flip launch (SPEC-014). Mario 64 ratio (62/42). Apex ~7.4 m, cannot be cut short |
| `sideFlipForwardSpeed` | 2.4 | 1–4 | m/s along the new stick direction. Mario 64 ratio of forward to vertical (8/62) |
| `sideFlipMinSpeed` | 3 | 2–5 | Ground speed a turnaround needs |
| `sideFlipTurnAngle` | 120 | 100–150 | Degrees between stick and velocity. A 90° turn does not count |
| `sideFlipWindow` | 0.10 | 0.05–0.2 | Grace after the turnaround. In practice a press up to 0.3 s after pulling back still flips |
| `coyoteTime` | 0.10 | 0.05–0.15 | |
| `jumpBufferTime` | 0.12 | 0.06–0.18 | |
| `diveSpeed` | 11.8 | 9–16 | Clearly faster than `maxGroundSpeed` without overshooting the course |
| `diveUpImpulse` | 3.2 | 1–4.5 | Snappy dive pop under `riseGravityMultiplier` |
| `diveDuration` | 0.28 | 0.20–0.8 | Matches the ground dive air arc so landing transitions straight into the slide |
| `diveCooldown` | 0.18 | 0.1–0.7 | Short enough for fluid dive → rollout → dive chains |
| `diveRecoverSpeed` | 2 | 1–3.5 | Slide speed under which the runner gets up on their own. Must be nearly settled |
| `divePitch` | 75 | 55–90 | Degrees of forward pitch for the belly dive. Near 90 the body lies flat on the slide |
| `divePitchTime` | 0.12 | 0.06–0.25 | Seconds for the body to reach the full pitch. Snappy, or the dive reads as a stumble |
| `rolloutSpeed` | 10.2 | 5–12 | Vertical launch out of a dive rollout ([SPEC-015](specs/SPEC-015-dive-rollout.md)). Bouncy hop that chains into Double/Triple Jump |
| `rolloutDelay` | 0.08 | 0.05–0.3 | Shortest dive before a jump press rolls out, so mashing cannot cancel the dive on its first frame |
| `getUpDuration` | 0.24 | 0.2–0.5 | Slerp from flat to upright after the slide |
| `grabRange` | 1.1 | 0.8–1.5 | From chest origin |
| `grabBreakDistance` | 2.2 | 1.6–3 | |
| `cameraDistance` | 6.2 | 4–8 | Framing distance behind runner |
| `cameraHeight` | 1.35 | 1.0–2.5 | Chest/shoulder pivot height (keeps runner centered, not in lower third) |
| `defaultPitch` | 20 | 10–30 | Degrees downward pitch on start and recenter |
| `cameraPositionDamp` | 0.045 | 0.02–0.15 | Crisp horizontal follow for fast dives |
| `verticalDeadzone` | 0.55 | 0.2–1.0 | Meters of vertical play before camera tracks upward/downward |
| `verticalFollowDamp` | 0.08 | 0.04–0.20 | Vertical smoothing outside the deadzone so triple jumps stay framed |
| `airZoomOut` | 1.6 | 0–3.0 | Extra distance when high above ground |
| `airPitchBias` | 10 | 0–20 | Extra downward pitch degrees when high above ground so drop shadow stays visible |
| `autoFollowSpeed` | 55 | 0–120 | Deg/s lateral auto-chase when strafing without moving camera |
| `autoFollowDelay` | 0.45 | 0.2–1.5 | Seconds after manual look input before auto-follow resumes |
| `recenterDuration` | 0.18 | 0.1–0.35 | Seconds to snap behind runner on Recenter press |
| `cameraFov` | 62 | 55–70 | Degrees |
| `diveFovKick` | 6 | 0–12 | Added to FOV |
| `diveFovDuration` | 0.25 | 0.1–0.35 | |

## Animation

Fields on `RunnerAnimationProfile` (Presentation), behavior in [SPEC-012](specs/SPEC-012-runner-animation.md). The two cycle speeds are calibration, not feel: set each to the ground speed where that clip's feet stop sliding, and re-measure whenever a clip changes. Above `runCycleSpeed` the run plays faster instead of sliding.

| Field | Start | Acceptable | Feel note |
|---|---:|---|---|
| `walkCycleSpeed` | 0.85 | calibrate | Mixamo Walk root speed 1.68 × avatar human scale 0.51 |
| `runCycleSpeed` | 2.3 | calibrate | Mixamo Run root speed 4.47 × 0.51. At `maxGroundSpeed` the run plays ~3× for a scurry |
| `locomotionBlendDamp` | 0.08 | 0.03–0.15 | Seconds. Keeps the wind-up readable without lagging the stop |
| `airBlendSpeedBand` | 3 | 1.5–5 | m/s of vertical speed for full Rise or Fall pose; apex sits between |
| `airPoseDelay` | 0.1 | 0.05–0.15 | Seconds off the ground before a walk-off shows the fall pose. Jumps skip it |
| `stateCrossfade` | 0.08 | 0.04–0.15 | Seconds, every transition, no exit times |
| `maxTurnLean` | 12 | 0–20 | Degrees of roll into a turn |
| `leanFullLateralAccel` | 30 | 15–50 | m/s² of turn for full lean (a full-speed 90° turn is about 28) |
| `turnLeanResponsiveness` | 12 | 6–20 | Higher snaps the lean in and out faster |
| `jumpStretch` | 0.24 | 0–0.3 | Fraction of height gained on the takeoff frame, volume preserved, settles over `jumpStretchDuration` |
| `jumpStretchDuration` | 0.20 | 0.1–0.35 | Seconds |
| `chainStretchBonus` | 0.5 | 0–1 | Extra takeoff stretch per chain stage, as a multiple of `jumpStretch` |
| `tripleFlipDuration` | 0.75 | 0.5–1.0 | Seconds for the triple jump front flip. Finishes before the apex |
| `flipPivotHeight` | 0.9 | fixed | Body centre; the flip spins around it so the capsule path is unchanged |
| `sideFlipDuration` | 0.70 | 0.5–1.0 | Seconds for the side flip's sideways somersault |
| `rolloutFlipDuration` | 0.42 | 0.2–0.6 | Seconds for the forward roll out of a dive, continuing smoothly from `divePitch` |
| `landSquash` | 0.32 | 0–0.4 | Fraction of height lost on the hardest landing, volume preserved. Followed by a small rebound stretch (the bounce), then rest |
| `landSquashFullImpact` | 10.5 | 6–16 | m/s of fall speed for full squash |
| `landSquashDuration` | 0.32 | 0.15–0.5 | Seconds for squash, rebound and settle |

## Body size

Gameplay capsule: **radius 0.45 m**, **height 1.8 m** (Unity height includes the caps), center at `(0, 0.9, 0)` on a root at the feet. Mass **1**. Self-motion uses velocity change, so this mass only affects collisions with other bodies. Cosmetic mesh may be wider than the capsule; it does not collide.

Rigidbody interpolation **Interpolate**. Collision detection **Continuous Dynamic**. Max depenetration velocity stays at the project default until a Gym test shows tunneling or explosive pops.

## Playtest questions

Ask these in the Gym before calling a milestone fun:

- Can you stop on a 1 m platform after a full run, on purpose, three times in a row?
- Does a tap-jump and a full hop feel like the same verb at two heights, with the full hop still short?
- Does the dive feel faster than running the same straight, and scary to use near an edge?
- After a dive, are you back on your feet and steering again without touching the stick?
- Can a new watcher point at the safe line without playing?

If an answer is no, change a Start value or a spec behavior. Do not add a new verb to paper over it.
