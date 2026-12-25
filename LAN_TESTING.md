# Two-player LAN verification

## Prepare matching builds

1. Open the project with Unity **6000.7.1f1**. Let Package Manager resolve **Netcode for GameObjects 3.3.1** and **Unity Transport 6.7.0** from the project manifest. Verify both appear in Package Manager and check the Console for compile errors. A fresh project import needs access to the Unity package registry. Running the completed builds on LAN does not need Internet access.
2. In **File > Build Profiles**, select the appropriate desktop platform and confirm the scene list includes **Bootstrap**, **MainMenu**, and **BoxingArena**, with Bootstrap first. Build the same project revision for both computers. For local testing, use one standalone build and one Play Mode instance starting from Bootstrap or MainMenu. Both instances must use the same networking tick-rate configuration.
3. Connect both devices to the same LAN. Find the host computer's IPv4 address in its network settings. On macOS, open **System Settings > Network**, select the active interface, then open **Details > TCP/IP**. On Windows, run **ipconfig** and find the IPv4 address under the active adapter.

## Connect

1. On the host, open **LAN Multiplayer**, set the UDP port to **7777** or another available port, then choose **Host Game**. Keep the host open while it waits for Player 2. If the OS firewall prompts, allow inbound traffic for the host build on the test network.
2. On the second computer, open **LAN Multiplayer**, enter the host's IPv4 address and matching port, then choose **Join Game**. For two instances on one computer, enter **127.0.0.1**.
3. Both devices should enter the same arena once both have loaded it. Check the three-second countdown. The host should control Red, and the guest should control Blue. Each device should see its fighter from behind. Use **WASD** and **J/K** on each device in turn and confirm that only its assigned fighter responds.

## Verify the match

- Move both fighters around the ropes and into each other. Check that the host's collision outcome is reflected on the guest. In a crowded exchange, each confirmed blow should score once on both displays.
- Release J or K quickly for a normal punch, then hold the other key until **READY** for a special. Check that misses award zero, validated normals award 1 point, and validated specials award 3 points with a stun. While stunned, the target should stop moving and punching and see the same hit feedback as the other device.
- Let the timer expire. Compare both players' scores, timer, and match result. Choose **Rematch** on either device. Confirm both players return to their corners, scores reset, and a new countdown starts.
- While hosting a match with two players, try to join from a third instance. It should receive a rejection. Try an invalid address such as **999.1.1.1**, a valid but unreachable LAN address, and a mismatched port. Confirm the first is rejected immediately and the others return a timeout or connection failure.
- Select **Leave LAN** on the guest. Both devices should return to MainMenu and show why the session ended. Repeat by leaving from the host. Start another session on the same port to check cleanup.
- After a LAN session ends, start **Single Player** and verify the selected AI profile, scoring, and rematch.

## Implementation and verification notes

The arena uses its existing two fighter slots. Unity Netcode connection approval reserves one remote player, and NGO named messages on Unity Transport carry ordered commands and snapshots. The sender's connection identifies the guest's fighter. The guest sends movement intent and button transitions, and the host alone runs movement physics, charge timing, collisions, scoring, stun, and the match clock. The guest interpolates authoritative positions and predicts only local footwork while waiting for the next snapshot.

The workspace could not resolve the Unity package registry. Runtime two-instance and two-computer testing is pending Package Manager resolution and a live Unity run.
