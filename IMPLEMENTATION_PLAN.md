# BoxingGame implementation plan

## Technical architecture

- Build for macOS and Windows desktop with Unity 6000.7.1f1, URP 17.7.0, Input System 6.7.0, and Unity 3D physics. The arena camera uses a dedicated URP Forward renderer. The existing template uses its 2D renderer.
- Use `Bootstrap` as the first build scene. It loads `MainMenu`. The future session flow opens `BoxingArena` and provides the selected game mode and AI difficulty or LAN connection information. The arena references the shared gameplay configuration and Input Actions asset.
- Use a single simulation for both modes. Local keyboard, AI, and validated remote input feed the same movement and combat systems through `IBoxerInputSource`. `BoxerInput` carries movement and independently held punch intents. Future input adapters should retain ordered press and release transitions across simulation ticks so short taps are preserved.
- In Single Player, the local simulation owns both fighters and match state. In LAN, the host owns spawning, movement, charge timing, hit validation, scoring, stun, round timing, and results. Bind remote commands to the assigned fighter, validate command values and order, and replicate state and confirmed events to clients. Clients render local camera and presentation from that state.
- Separate visual models, rig and animation from body colliders, combat volumes, and simulation. Use replaceable visual children and explicit glove, hurtbox, effect, and camera anchors. Keep ScriptableObjects as read-only tuning inputs at runtime and keep match state per session.
- Use Test Framework 1.9.0 for later Edit Mode and Play Mode coverage. In Phase 9, resolve compatible Netcode for GameObjects and Unity Transport releases for the installed Editor before changing the manifest. Use direct LAN IP with configurable port 7777. A custom camera can use the installed packages.

## Twelve-phase roadmap

The master prompt lists nine phases. This roadmap gives charging and stun, AI and match completion, and presentation separate verification milestones. Phase scope follows the current request and is tracked in PROGRESS.md.

| Phase | Depends on | Deliverable and acceptance |
| --- | --- | --- |
| 1. Project Foundation | Existing Unity project | Modular assets, scene order and bootstrap, Input Actions, collision filtering, shared configuration and input contracts. Compile and check asset wiring. |
| 2. Boxing Environment | 1 | Modular 6 × 6 m ring and reference gym with blue mat, colored ropes, padded corners, concrete walls, bags, logos, and lighting. Verify ring bounds and 3D rendering. |
| 3. Character Modeling and Rigging | 2 | Shared rounded golden-yellow boxer model and articulated rig, red and blue equipment variants, raised guard and visual idle, shared body collider, and glove, head, camera, and effect anchors. Verify both prefabs and their appearance in the arena. |
| 4. Character Movement and Elevated Third-Person Camera | 3 | WASD, normalized diagonal movement, opponent-facing strafing, body and boundary collision, procedural footwork, and a local third-person camera near 35° down, 5 m, and 55° FOV. Verify movement, camera framing, and obstruction response. |
| 5. Normal Punch and Arm Animation | 4 | Independent J/K press and release states, articulated torso and arm motion, timed normal punches, recovery, cooldown, unique attack IDs, and active-window events. Verify the guard returns and footwork stays independent. |
| 6. Hit Detection and Normal Scoring | 5 | Activate glove collision through the punch window, sweep against opponent hurtboxes, and validate each hit once per attack ID. Award +1 for a valid normal punch and present a hit reaction. Verify misses, self-contact, and duplicate overlaps. |
| 7. Special Charge, Special Scoring, and Stun | 6 | Per-hand charging and release, special scoring at +3, and 1.5-second stun with movement and combat lockout. Verify charge interruption and stun recovery. |
| 8. Match Management | 7 | Authoritative match states, corner spawns, 3-second countdown, configurable rounds, cumulative scoring, results, rematch, and a temporary match HUD. Verify input gates and clean session resets. |
| 9. AI Opponent and Single Player Mode | 8 | Implement the AI decision states using the shared input and match paths. Select Easy, Normal, or Hard from Single Player, then verify full matches, results, and rematch. |
| 10. Host-Authoritative LAN | 8, 9 | Resolve compatible NGO and Transport, implement direct-IP host and join, assign two fighters, and replicate authoritative state. Verify two instances, each with a local camera, plus disconnect and rematch. |
| 11. UI, Settings and Presentation Polish | 6, 9, 10 | Complete menus, connection status, HUD, settings, and results. Refine animation, impacts, camera, lighting, visuals, and audio cues while preserving replaceable art. |
| 12. Testing and Desktop Builds | 10, 11 | Run automated regression tests and end-to-end Single Player and LAN tests. Validate macOS and Windows desktop builds and document outstanding limitations. |
