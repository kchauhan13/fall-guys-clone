# SPEC-013 — Jump chain (double and triple jump)

- Status: in-progress
- Milestone: M2 (opened by the human on 2026-11-25 as part of the Sunshine-style jump pass)
- Depends on: [SPEC-002](SPEC-002-jump.md), [SPEC-012](SPEC-012-runner-animation.md)

## Fantasy

Jumping again the moment you land springs you higher, like the double and triple jump in Super Mario Sunshine. A third jump at a run goes highest and flips.

## In scope

- A chain stage (1, 2, 3) on each jump, kept in the motor next to the jump gate.
- A launch speed per stage: `jumpSpeed`, `doubleJumpSpeed`, `tripleJumpSpeed`.
- The chain window after landing (`jumpChainWindow`) and the run speed the triple needs (`tripleJumpMinSpeed`).
- `JumpStage` on the motor and on `PlayerSnapshot`, so presentation and a later network layer can read it.
- Presentation: a bigger takeoff stretch for later stages, and a front flip with a tuck pose on the triple.

## Out of scope

- Long jump, backflip, side flip, wall jump, ground pound.
- Launch speed growing with run speed (the Mario 64 rule). That would put the single jump over the Gym's 2.5 m wall; it needs its own decision.
- Any change to the dive.

## Rules

1. Every jump has a stage. A jump is stage 1 unless rule 2 or 3 applies.
2. A jump is stage 2 if the previous jump was stage 1, the runner landed from it, and this jump fires within `jumpChainWindow` of that landing.
3. A jump is stage 3 if the previous jump was stage 2, the same landing-and-window test holds, and horizontal speed at takeoff is at least `tripleJumpMinSpeed`. If the speed is too low it is stage 1.
4. After a stage 3 jump, the next jump is stage 1.
5. A landing that did not come from a jump (walking off a ledge), a dive, or a teleport breaks the chain.
6. The launch speed is `jumpSpeed`, `doubleJumpSpeed` or `tripleJumpSpeed` for stages 1, 2 and 3. Coyote time and the jump buffer work the same as in SPEC-002; a buffered press that fires on the landing tick counts as inside the window.
7. Stages 1 and 2 keep the variable-height cut from SPEC-002. Stage 3 always uses the held rise gravity: it cannot be cut short.
8. Presentation only (SPEC-012): later stages stretch more on takeoff, by `chainStretchBonus` per stage. A stage 3 jump plays a tuck pose and rotates the visual through one forward flip over `tripleFlipDuration`, pivoting at the body centre. The capsule and rigidbody never rotate for it.

## Acceptance

Run in `Assets/_Project/Scenes/Gym.unity`.

- [ ] Jump, then press jump again as you land: the second jump is clearly higher. A third press at a run is higher still and flips.
- [ ] Waiting a beat after landing gives an ordinary first jump again.
- [ ] Standing still, the third press gives an ordinary jump, not a flip.
- [ ] Walking off a ledge and jumping on landing starts a new chain at stage 1.
- [ ] The flip never changes where the runner lands compared with the same jump without the flip.

## Open questions

- Whether the triple should need the stick held forward (Mario 64) or only speed (this spec). Decide after playtest.
