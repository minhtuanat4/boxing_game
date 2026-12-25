# EXTENSION — CHARACTER VISUAL DESIGN AND ANIMATION

## 1. Visual References

Inspect the following reference images before implementing character models and environment assets:

- `References/BoxingArenaReference.webp`: Primary reference for the boxing gym and ring environment.
- `References/BoxerCharacterReference.webp`: Primary reference for character appearance, body proportions, boxing equipment, materials, stance, and third-person camera composition.

The character reference must override previous generic character design instructions. Do not replace the boxing gym environment with the arena shown in the character reference.

## 2. Character Art Direction

Create two stylized 3D cartoon boxing characters inspired by the supplied character reference.

The characters must have a cute, chubby, exaggerated, toy-like appearance rather than realistic human anatomy.

Character characteristics:

- Compact and rounded body.
- Wide rounded shoulders.
- Thick upper arms.
- Rounded forearms.
- Large cartoon boxing gloves.
- Short and thick legs.
- Small rounded feet.
- Rounded chest and abdomen.
- Compact head with protective boxing headgear.
- Smooth and seamless body surfaces.
- Simplified facial features.
- Exaggerated cartoon muscle shapes.
- Slightly glossy plastic or rubber-like materials.
- Bright and saturated colors.
- Friendly, playful, and expressive appearance.

Avoid realistic human proportions, realistic muscle textures, sharp anatomical details, or aggressive facial expressions.

## 3. Character Color Configuration

Player 1:

- Golden yellow body.
- Red boxing gloves.
- Red protective headgear.
- Red or complementary boxing shorts.
- White waistband.

Player 2:

- Golden yellow body.
- Blue boxing gloves.
- Blue protective headgear.
- Blue boxing shorts.
- White waistband.

Both characters must share the same base model, rig, animations, gameplay attributes, and collision configuration.

Use separate material configurations to distinguish the players. Do not duplicate the entire character implementation.

## 4. Character Model Construction

If production-ready character models are unavailable, construct a high-quality temporary character using rounded Unity meshes or procedurally generated geometry.

Use smooth, overlapping, rounded geometry to approximate the supplied character reference.

The temporary character must visually resemble a complete stylized boxer rather than a collection of disconnected primitive objects.

Avoid visible gaps between the shoulders, upper arms, forearms, gloves, torso, and legs.

Create articulated joints for:

- Spine.
- Head.
- Left shoulder.
- Right shoulder.
- Left elbow.
- Right elbow.
- Left wrist.
- Right wrist.
- Left hip.
- Right hip.
- Left knee.
- Right knee.
- Left ankle.
- Right ankle.

Maintain compatibility with future rigged Blender FBX models.

## 5. Boxing Stance

The default idle stance must resemble the supplied character reference:

- Both boxing gloves raised in front of the face.
- Elbows slightly bent.
- Shoulders slightly raised.
- Knees slightly bent.
- Body leaning slightly forward.
- Feet positioned in a stable boxing stance.
- Head facing the opponent.

Add subtle breathing, body bouncing, and weight-shifting animations while idle.

The character must remain visually alive even when the player provides no input.

## 6. Arm Animation

Both arms must be independently controllable.

Implement natural cartoon boxing motion involving:

- Shoulder rotation.
- Elbow extension.
- Wrist alignment.
- Upper-body rotation.
- Glove movement.
- Torso recoil.
- Arm retraction.

Do not implement punching by simply translating the glove forward while keeping the rest of the arm static.

Normal punches must be quick, responsive, and visually readable.

Special punches must include exaggerated preparation, stronger torso rotation, greater visual impact, and a distinct recovery animation.

Use procedural animation or Animation Rigging when appropriate until production animation clips become available.

## 7. Special Attack Animation

During the 3-second charging period:

- Pull the selected arm slightly backward.
- Gradually rotate the upper body.
- Display energy particles around the charging glove.
- Increase the visual intensity according to charge progress.
- Add a subtle body vibration near full charge.
- Display a clear special attack ready effect.

When the fully charged attack is released:

- Execute an exaggerated forward punch.
- Apply a short visual stretch to the punching arm if appropriate.
- Play a stylized impact effect only when a valid collision occurs.
- Return the arm to the default boxing stance after recovery.

Visual stretching must not independently increase the authoritative attack range or bypass hit validation.

## 8. Stunned Animation

When a character receives a successful special punch:

- Stop movement and combat actions for 1.5 seconds.
- Cancel the current attack or charging animation.
- Play a cartoon stunned animation.
- Display rotating yellow stars above the character's head.
- Allow subtle head wobbling and visual body swaying.
- Disable gameplay movement and rotation throughout the stun duration.

Visual animation must not move the authoritative gameplay root.

Restore the default boxing stance when the stun duration expires.

## 9. Third-Person Camera Composition

Use the supplied character reference as inspiration for an elevated third-person combat camera.

The camera must be positioned behind and above the locally controlled character, looking downward toward both fighters.

Initial configurable camera settings:

- Vertical viewing angle: approximately 35 degrees downward.
- Camera distance: approximately 5 meters.
- Field of view: 55 degrees.
- Smooth position tracking.
- Smooth rotation tracking.
- Dynamic framing based on the distance between both fighters.

The controlled character should normally appear in the lower-center region of the screen, while the opponent appears in the upper-center region.

Keep both fighters visible whenever possible.

Avoid first-person views, excessively close over-the-shoulder views, and completely vertical top-down views.

Each multiplayer client must have its own local camera perspective.

## 10. Rendering and Lighting

Use URP-compatible materials and lighting.

Implement:

- Smooth surface shading.
- Soft shadows.
- Slightly glossy character materials.
- Rounded specular highlights.
- Soft ambient lighting.
- Subtle rim lighting.
- Clear visual separation between characters and the environment.

Avoid excessive bloom, photorealistic skin shaders, or complex rendering effects that unnecessarily reduce desktop performance.

## 11. Asset Replacement

Separate the visual character model from the gameplay root, movement controller, combat controller, network components, and collision system.

Allow future Blender models to replace the temporary visual models without changing gameplay code.

Use configurable bone anchors for gloves, headgear, hitboxes, hurtboxes, and visual effects.

## 12. Scope Preservation

Preserve all existing gameplay requirements from MASTER_PROMPT.md, including:

- Single Player against AI.
- Two-player LAN Multiplayer.
- WASD movement.
- Independent left and right punches.
- Three-second special attack charging.
- Collision-based scoring.
- 1.5-second stun duration.
- No kicking mechanics.
- Point-based match results.

The character reference is a visual reference only. Do not introduce health bars, knockout mechanics, stamina depletion, or additional combat mechanics simply because they appear in the reference image.

Implement the updated character design directly in the Unity project. Verify the character appearance from the gameplay camera and update PROGRESS.md with implementation details and remaining limitations.
