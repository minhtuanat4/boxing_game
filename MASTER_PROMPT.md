# MASTER PROMPT — 3D CASUAL BOXING GAME

## 1. Role and Objective

You are a senior Unity Game Developer, Gameplay Engineer, Multiplayer Network Engineer, Technical Artist, and Game Designer.

Build a fully playable 3D third-person casual boxing game featuring two cute, slightly chubby cartoon-style boxing characters. The game must support Single Player against an AI opponent and two-player LAN Multiplayer using two computers connected to the same local network.

Do not simply provide implementation instructions or code examples. Inspect the existing Unity project, create the necessary scripts, scenes, prefabs, materials, animations, UI components, configurations, and gameplay systems directly inside the project.

Prioritize functional gameplay, maintainable architecture, stable collision detection, responsive controls, and future asset replacement.

## 2. Technical Requirements

- Engine: Unity 6.
- Programming Language: C#.
- Rendering Pipeline: Universal Render Pipeline (URP).
- Target Platforms: macOS and Windows Desktop.
- Game Type: 3D third-person boxing fighting game.
- Input System: Unity Input System.
- Multiplayer: Netcode for GameObjects and Unity Transport.
- Network Type: Local Area Network (LAN).
- Physics: Unity 3D Physics.
- Camera: Cinemachine or a custom third-person camera controller.
- Asset Format: FBX, Blender-exported models, textures, materials, and animation clips.
- No mandatory cloud services, online matchmaking, external backend, or paid assets.

Inspect the installed Unity version and package compatibility before installing or modifying dependencies. Do not upgrade the Unity Editor without explicit approval.

## 3. Reference Environment

Inspect the provided reference image:

`References/san-thi-dau-boxing.webp`

Reconstruct the boxing gym and boxing ring shown in the reference image as closely as reasonably possible using Unity 3D objects.

The reference image contains:

- A square boxing ring.
- Dark blue boxing ring flooring.
- Red, blue, and white boxing ropes.
- Four padded corner posts.
- Red and blue corner protection pads.
- White neutral corner pads.
- Gray concrete gym walls.
- Black lower wall panels.
- Hanging black punching bags.
- Yellow and black teardrop punching bags.
- Metal frames supporting the punching bags.
- A circular logo at the center of the boxing ring.
- A circular wall logo.
- Indoor gym lighting.

Use the reference image as the primary visual source for environment layout, proportions, colors, and object placement.

Reconstruct the environment in actual 3D geometry. Do not simply display the reference image as a background.

Use a stylized, slightly cartoon-like visual style consistent with the character design.

If exact logo assets are unavailable, use temporary placeholder logos with replaceable textures.

## 4. Boxing Ring Environment

Create a modular boxing arena containing:

- Boxing ring platform.
- Boxing ring floor.
- Four corner posts.
- Corner protection pads.
- Four horizontal ropes on each side.
- Vertical rope connectors.
- Gym walls.
- Gym flooring.
- Punching bags.
- Metal support structures.
- Lighting and shadows.
- Decorative gym equipment.

Use an initial configurable ring size of approximately 6 × 6 meters.

Create invisible boundary colliders to prevent characters from leaving the ring or passing through the ropes.

Keep decorative objects separate from gameplay collision objects.

Organize all environment objects under a dedicated BoxingArena GameObject.

Create reusable prefabs for environment components so they can later be replaced with high-quality Blender models.

## 5. Character Design

Create two boxing characters with the following characteristics:

- Cute and friendly cartoon appearance.
- Slightly chubby body proportions.
- Rounded body and facial features.
- Short, thick arms.
- Rounded legs.
- Oversized boxing gloves.
- Protective boxing headgear.
- Boxing shorts.
- Boxing shoes.
- Expressive facial reactions.

Player 1 uses red boxing equipment.

Player 2 uses blue boxing equipment.

Both characters must have identical gameplay capabilities and collision properties.

The character architecture must support future replacement with custom rigged Blender models without rewriting gameplay logic.

Separate the visual model, animation rig, movement controller, combat controller, hitboxes, hurtboxes, and networking components.

Use temporary stylized character models if production-ready assets are unavailable. Do not block gameplay development because of missing art assets.

## 6. Game Modes

Implement two game modes.

### Mode A — Single Player

The human player fights against an AI-controlled boxing opponent.

Support three configurable difficulty levels:

- Easy.
- Normal.
- Hard.

The AI opponent must use the same movement, attack, collision, charging, scoring, and stun systems as the human player.

### Mode B — LAN Multiplayer

Allow two players on separate computers connected to the same local network to fight each other in real time.

Provide the following options:

- Host Game.
- Join Game.
- Enter Host IP Address.
- Enter Port.
- Connection Status.
- Disconnect.
- Return to Main Menu.

Use port 7777 as the configurable default.

The host controls Player 1, and the connected client controls Player 2.

Each player must have an independent third-person camera following their own character.

Do not require Internet access, Unity Relay, cloud authentication, or an external matchmaking server.

## 7. Player Movement

Implement keyboard-based movement:

- W: Move forward.
- S: Move backward.
- A: Move left.
- D: Move right.

Movement must support:

- Forward movement.
- Backward movement.
- Left and right strafing.
- Diagonal movement.
- Smooth acceleration.
- Smooth deceleration.
- Smooth character rotation.
- Configurable movement speed.
- Collision with the opponent.
- Collision with boxing ring boundaries.

Normalize diagonal movement to prevent increased movement speed.

Use opponent-facing movement during combat so characters can circle each other naturally.

The legs are used exclusively for movement.

Do not implement kicking, jumping, leg attacks, grappling, or other martial arts techniques.

## 8. Third-Person Camera

Create a third-person camera system positioned behind and slightly above the controlled character.

The camera must:

- Follow the local player smoothly.
- Keep the opponent visible whenever possible.
- Maintain a configurable distance from the player.
- Support smooth rotation.
- Avoid clipping through walls and environment objects.
- Prevent excessive camera shaking.
- Adjust naturally when players move close to each other.
- Support optional combat camera lock-on.

In Multiplayer, only activate the camera and AudioListener belonging to the locally controlled player.

## 9. Boxing Combat System

Implement independent left-hand and right-hand attacks.

Default controls:

- J: Left Punch.
- K: Right Punch.

Each arm must have its own animation, attack state, hitbox, charging state, and configurable cooldown.

Support the following attack types:

- Normal Left Punch.
- Normal Right Punch.
- Special Left Punch.
- Special Right Punch.

A normal punch consists of:

1. Attack preparation.
2. Punch extension.
3. Active collision window.
4. Arm retraction.
5. Attack recovery.

The glove hitbox must only be active during the valid collision window.

Prevent attack animation cancellation, attack spamming, duplicate collision events, and invalid simultaneous attack states.

Allow alternating left and right punches when the current combat state permits.

Do not allow both special punches to execute simultaneously.

## 10. Special Punch Charging System

Implement a charge-based special attack system for both hands.

When the player presses and holds J or K:

- Start charging the corresponding arm.
- Display a charging progress indicator.
- Increase the charge progress according to elapsed gameplay time.
- Play a charging animation.
- Display progressively stronger visual effects around the corresponding boxing glove.

If the player releases the attack key before reaching 3 seconds, execute a normal punch.

If the player holds the attack key for at least 3 seconds, mark the special punch as ready.

When the player releases the fully charged attack key, execute the corresponding special punch.

Charge duration: 3 seconds.

Maximum charge progress: 100%.

The special punch must not execute repeatedly while the key remains held.

Reset the charging state after attack execution, stun, round completion, or disconnection.

Cancel charging immediately when the character becomes stunned.

Provide separate charging indicators for the left and right hands.

Use configurable values rather than hardcoded combat constants.

## 11. Collision Detection and Hit Validation

Implement a dedicated hitbox and hurtbox system.

Each character must contain:

- LeftGloveHitbox.
- RightGloveHitbox.
- HeadHurtbox.
- TorsoHurtbox.
- CharacterBodyCollider.

Use appropriate Unity collision layers and trigger colliders.

A valid hit requires:

- The attacker is executing a valid punch.
- The punch is inside its active collision window.
- The glove hitbox intersects an opponent hurtbox.
- The target is not the attacker.
- The current attack has not already registered a hit against the target.
- The match is currently active.

Each punch must generate a unique attack identifier.

A single punch can award points only once, even if it touches multiple opponent hurtboxes or generates multiple collision callbacks.

Use swept collision detection or an equivalent reliable technique for fast glove movement to reduce collision tunneling.

Do not award points for punches that miss the opponent.

Do not award points when the glove touches boxing ropes, walls, decorative objects, or the attacker's own body.

## 12. Hit Reaction and Visual Effects

When a normal punch successfully hits an opponent:

- Play a hit reaction animation.
- Display a stylized impact particle effect.
- Play an appropriate punch impact sound.
- Apply a small visual recoil.
- Award points to the attacker.

When a special punch successfully hits an opponent:

- Display a stronger impact effect.
- Play a stronger impact sound.
- Display a short camera shake for the appropriate local player.
- Play a special hit reaction animation.
- Award special attack points.
- Apply the stun effect to the target.

Use cartoon-style effects rather than realistic injuries.

Do not implement blood, gore, broken bones, or graphic violence.

## 13. Stun System

A successful special punch must stun the target for exactly 1.5 seconds by default.

During the stun state, the target cannot:

- Move.
- Rotate through player input.
- Execute normal punches.
- Execute special punches.
- Charge an attack.
- Receive movement commands from AI.
- Execute queued combat inputs.

Display a visible stun effect, such as rotating cartoon stars above the character's head.

Play a dedicated stunned animation.

After 1.5 seconds:

- Remove the stun effect.
- Restore normal movement.
- Restore attack controls.
- Restore AI behavior if applicable.
- Return the character to its boxing stance.

Prevent indefinite stun locking by ignoring additional stun applications while the target is already stunned.

The stun duration must be configurable.

In Multiplayer, the host must control the authoritative stun start time and end time.

## 14. Scoring and Match Rules

Implement a point-based boxing match system.

Initial default scoring:

- Successful normal punch: +1 point.
- Successful special punch: +3 points.
- Missed punch: 0 points.
- Invalid collision: 0 points.

The initial prototype uses a single 120-second round.

The player with the highest score when the timer expires wins the match.

If both players have equal scores, display a Draw result.

Make the following settings configurable:

- Round duration.
- Number of rounds.
- Normal punch points.
- Special punch points.
- Attack cooldowns.
- Charge duration.
- Stun duration.
- Movement speed.
- AI difficulty.

Do not implement health depletion or knockout mechanics in the initial version.

The match must support the following states:

- Waiting.
- Countdown.
- Playing.
- RoundEnded.
- MatchEnded.

Disable movement and combat before the match begins and after the match ends.

## 15. Character Animation System

Create an Animator Controller supporting:

- Boxing Idle.
- Walk Forward.
- Walk Backward.
- Strafe Left.
- Strafe Right.
- Left Punch.
- Right Punch.
- Charge Left Punch.
- Charge Right Punch.
- Special Left Punch.
- Special Right Punch.
- Normal Hit Reaction.
- Special Hit Reaction.
- Stunned.
- Victory.
- Defeat.

Use animation layers or Avatar Masks where appropriate to separate upper-body boxing animations from lower-body movement.

Allow movement and upper-body combat animations to work together when permitted by the combat state.

Use animation events or a dedicated combat timing system to control hitbox activation.

If animation clips are unavailable, implement temporary procedural animations that can later be replaced with imported Blender animations.

## 16. AI Opponent System

Implement an AI opponent using a finite state machine or a modular decision system.

AI states:

- Idle.
- ApproachTarget.
- MaintainDistance.
- CircleTarget.
- Retreat.
- NormalAttack.
- ChargeSpecialAttack.
- SpecialAttack.
- Recover.
- Stunned.

The AI must:

- Detect the opponent's position.
- Calculate attack distance.
- Approach the opponent when outside attack range.
- Maintain a reasonable boxing distance.
- Circle the opponent.
- Alternate between left and right punches.
- Retreat when appropriate.
- Occasionally charge special attacks.
- Respect attack cooldowns.
- Respect stun restrictions.
- Avoid leaving the boxing ring.

Difficulty settings should affect reaction time, attack frequency, movement decisions, and special attack probability.

The AI must not cheat by bypassing collision detection, attack cooldowns, charge duration, or stun duration.

Use the same CharacterCombatController for both AI and human-controlled characters.

## 17. LAN Multiplayer Architecture

Use Netcode for GameObjects with Unity Transport.

Implement a host-authoritative gameplay architecture.

The host is responsible for:

- Match state.
- Player spawning.
- Authoritative player movement validation.
- Attack validation.
- Charge duration validation.
- Collision detection.
- Score calculation.
- Stun state.
- Round timer.
- Match results.

Clients send input commands rather than directly modifying authoritative gameplay values.

Synchronize:

- Character position.
- Character rotation.
- Movement state.
- Attack state.
- Animation state.
- Charge progress.
- Hit reactions.
- Stun state.
- Player scores.
- Round timer.
- Match result.

Use interpolation and appropriate local visual prediction to reduce perceived network latency.

Do not allow clients to directly award points, modify stun duration, or report unvalidated successful hits.

Prevent duplicate network events and duplicate score calculation.

Handle:

- Host creation.
- Client connection.
- Connection timeout.
- Invalid IP address.
- Client disconnection.
- Host disconnection.
- Returning to Main Menu.
- Cleaning up network objects.
- Starting a new match.

Limit the match to two players.

Support direct LAN IP connection as the initial implementation. Automatic LAN discovery may be implemented later as an optional feature.

## 18. User Interface

Create a clean, stylized, game-oriented UI.

Main Menu:

- Game title.
- Single Player.
- LAN Multiplayer.
- Settings.
- Exit Game.

Single Player Menu:

- Easy.
- Normal.
- Hard.
- Start Match.
- Back.

Multiplayer Menu:

- Host Game.
- Join Game.
- Host IP Address.
- Port.
- Connection Status.
- Back.

In-game HUD:

- Player 1 score.
- Player 2 score.
- Round timer.
- Left-hand charge progress.
- Right-hand charge progress.
- Special Attack Ready indicator.
- Stunned indicator.
- Match countdown.

Result Screen:

- Winner.
- Loser.
- Final scores.
- Draw result when applicable.
- Rematch.
- Return to Main Menu.

Settings:

- Master Volume.
- Sound Effects Volume.
- Music Volume.
- Camera Sensitivity.
- Screen Resolution.
- Fullscreen Mode.
- Keyboard bindings.

## 19. Audio System

Implement a reusable audio manager.

Support:

- Background gym ambience.
- Main menu music.
- Match music.
- Normal punch sound.
- Special punch sound.
- Missed punch sound.
- Charging sound.
- Stun sound.
- Round start bell.
- Round end bell.
- Victory sound.
- Defeat sound.

Use placeholder audio assets if necessary.

Separate audio playback logic from combat logic.

## 20. Project Architecture

Organize the project using the following structure:

```text
Assets/
  _Game/
    Art/
      Characters/
      Environment/
      Materials/
      Textures/
      Animations/
      VFX/
    Audio/
      Music/
      SFX/
    Prefabs/
      Characters/
      Environment/
      Combat/
      UI/
      Network/
    Scenes/
      Bootstrap.unity
      MainMenu.unity
      BoxingArena.unity
    Scripts/
      Core/
      Input/
      Characters/
      Movement/
      Combat/
      AI/
      Camera/
      Networking/
      Match/
      UI/
      Audio/
      Utilities/
    ScriptableObjects/
      Characters/
      Combat/
      Match/
      AI/
    Tests/
      EditMode/
      PlayMode/
    Editor/
References/
  san-thi-dau-boxing.webp
MASTER_PROMPT.md
IMPLEMENTATION_PLAN.md
PROGRESS.md
README.md
```

Use modular components and clear separation of responsibilities.

Recommended core components:

- GameManager
- MatchManager
- MatchStateMachine
- CharacterController
- CharacterMovementController
- CharacterCombatController
- CharacterAnimationController
- PlayerInputController
- PunchController
- PunchChargeController
- HitboxController
- HurtboxController
- HitValidationService
- StunController
- ScoreManager
- AIBoxerController
- ThirdPersonCameraController
- NetworkGameManager
- NetworkBoxerController
- NetworkMatchManager
- UIManager
- AudioManager

Use ScriptableObjects for configurable gameplay data.

Avoid unnecessarily large scripts and tightly coupled systems.

## 21. Blender Asset Replacement Compatibility

Design the project so all temporary visual assets can later be replaced by Blender-created assets.

The following assets must be independently replaceable:

- Character body.
- Character head.
- Boxing gloves.
- Protective headgear.
- Boxing shorts.
- Boxing shoes.
- Boxing ring.
- Boxing ropes.
- Corner posts.
- Punching bags.
- Gym equipment.
- Animation clips.
- Materials and textures.

Keep the gameplay root separate from the visual model hierarchy.

Recommended character prefab hierarchy:

```text
BoxerRoot
  Gameplay
    BodyCollider
    MovementController
    CombatController
    StunController
  VisualRoot
    CharacterModel
      Armature
        LeftHand
        RightHand
    Animator
  Combat
    LeftGloveHitbox
    RightGloveHitbox
    HeadHurtbox
    TorsoHurtbox
  Effects
    ChargeEffectLeft
    ChargeEffectRight
    StunEffect
  CameraTarget
  NetworkComponents
```

Attach glove hitboxes to configurable hand-bone anchors.

Ensure imported character rigs can be connected to the existing gameplay components through Inspector references.

Do not make gameplay dependent on the exact geometry or naming of temporary visual assets.

## 22. Implementation Phases

Implement the game incrementally.

### Phase 1 — Project Foundation

- Inspect the existing Unity project.
- Verify Unity version and installed packages.
- Configure project folders.
- Configure Input System.
- Configure physics layers.
- Create Bootstrap and MainMenu scenes.
- Create gameplay configuration assets.

### Phase 2 — Boxing Environment

- Inspect the reference image.
- Reconstruct the boxing ring.
- Create the gym environment.
- Configure materials and lighting.
- Add ring boundary collision.
- Create environment prefabs.

### Phase 3 — Characters and Movement

- Create two temporary chubby boxing characters.
- Add protective headgear and boxing gloves.
- Configure character prefabs.
- Implement WASD movement.
- Implement opponent-facing rotation.
- Implement third-person camera.
- Validate movement collision.

### Phase 4 — Combat

- Implement left and right punches.
- Implement attack timing.
- Implement glove hitboxes and character hurtboxes.
- Implement hit validation.
- Implement normal punch scoring.
- Implement hit reactions and effects.

### Phase 5 — Special Attack

- Implement independent hand charging.
- Implement the 3-second charge threshold.
- Implement special punch execution.
- Implement special attack scoring.
- Implement the 1.5-second stun system.
- Implement charging and stun visual indicators.

### Phase 6 — Single Player

- Implement AI opponent.
- Implement AI difficulty levels.
- Implement match timer.
- Implement match results.
- Complete the Single Player gameplay loop.

### Phase 7 — LAN Multiplayer

- Install compatible networking packages.
- Implement Host and Join functionality.
- Implement network player spawning.
- Synchronize movement and combat.
- Implement authoritative scoring and stun.
- Test two-player LAN gameplay.

### Phase 8 — UI and Polish

- Complete menus.
- Complete gameplay HUD.
- Add sound effects.
- Improve character animation.
- Improve environment visuals.
- Improve camera behavior.
- Add match result screens.

### Phase 9 — Testing and Build

- Resolve compilation errors.
- Validate gameplay systems.
- Run available automated tests.
- Test Single Player.
- Test Multiplayer with two game instances.
- Validate Desktop build configuration.
- Document remaining limitations.

## 23. Acceptance Criteria

The implementation is considered successful when:

- The boxing arena visually resembles the supplied reference image.
- Two cute, slightly chubby boxing characters are visible in the arena.
- Both characters wear boxing gloves and protective headgear.
- The player can move using WASD.
- The player can independently punch using J and K.
- Releasing an attack key before 3 seconds executes a normal punch.
- Releasing an attack key after charging for at least 3 seconds executes a special punch.
- Missed punches do not award points.
- Valid punches award points exactly once.
- Special punches stun the target for 1.5 seconds.
- Stunned characters cannot move, attack, or charge.
- Characters cannot leave the boxing ring.
- Single Player against AI is fully playable.
- Two computers on the same LAN can connect and play against each other.
- Both players receive synchronized scores, combat states, and match results.
- Each player has an independent third-person camera.
- The game can be built for the configured Desktop platform.
- Temporary visual assets can be replaced without rewriting gameplay systems.

## 24. Development Rules

Before implementation, inspect the current project and identify existing assets, scripts, scenes, and packages.

Do not delete or overwrite existing unrelated project files.

Do not introduce unnecessary third-party dependencies.

Do not install incompatible packages.

Do not implement features outside the defined scope without documenting the decision.

Do not claim a feature is working unless it has been implemented and verified.

Use Unity Editor scripts when necessary to automatically create scenes, prefabs, materials, colliders, and configuration assets.

After completing each phase:

1. Check for compilation errors.
2. Run relevant available tests.
3. Update PROGRESS.md.
4. Record created and modified files.
5. Record known issues and limitations.
6. Continue to the next phase if there are no blocking issues.

If Unity Editor execution or runtime testing is unavailable, clearly document what could not be verified and provide the exact manual verification steps.

Maintain a playable project throughout development.

## 25. Initial Execution Instruction

Read this entire MASTER_PROMPT.md file.

Inspect the existing Unity project and the reference image located at References/san-thi-dau-boxing.webp.

Create IMPLEMENTATION_PLAN.md containing the technical architecture, required packages, implementation phases, dependencies, and acceptance criteria.

Create PROGRESS.md to track implementation status.

Begin implementing Phase 1 and Phase 2.

Do not stop after generating the implementation plan. Create the actual Unity scripts, scenes, prefabs, materials, and environment objects.

Continue incrementally while preserving project stability and verifying each completed phase.
