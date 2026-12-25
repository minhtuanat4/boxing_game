using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace BoxingGame.Editor
{
    internal static class ArenaVerificationRunner
    {
        private const string ArenaPath = "Assets/_Game/Scenes/BoxingArena.unity";
        private const string ReportPath = "Logs/ArenaVerification.txt";
        private const string ScreenshotPath = "Logs/ArenaVerification.png";
        private const string PendingKey = "BoxingGame.VerifyArena";

        [MenuItem("Boxing Game/Verify Arena")]
        private static void StartVerification() => StartVerification(false);

        [MenuItem("Boxing Game/Verify Normal Punches")]
        private static void StartPunchVerification() => StartVerification(true);

        private static void StartVerification(bool punchesOnly)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before running arena verification.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            File.WriteAllText(ReportPath, "Opening arena and entering Play Mode.\n");
            EditorSceneManager.OpenScene(ArenaPath);
            SessionState.SetInt(PendingKey, punchesOnly ? 2 : 1);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        private static void Register()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            int request = SessionState.GetInt(PendingKey, 0);
            if (state != PlayModeStateChange.EnteredPlayMode || request == 0)
                return;

            SessionState.SetInt(PendingKey, 0);
            double after = EditorApplication.timeSinceStartup + 1.5;
            void VerifyWhenReady()
            {
                if (!EditorApplication.isPlaying)
                {
                    EditorApplication.update -= VerifyWhenReady;
                    return;
                }

                if (EditorApplication.timeSinceStartup < after ||
                    (Object.FindAnyObjectByType<MatchManager>() is MatchManager match && match.State != MatchState.Playing))
                    return;

                EditorApplication.update -= VerifyWhenReady;
                try
                {
                    if (request == 1)
                    {
                        VerifyScene();
                        VerifyBoxers();
                    }
                    RunInputVerification(request == 2);
                }
                catch (Exception error)
                {
                    File.AppendAllText(ReportPath, error + "\n");
                    Debug.LogException(error);
                }
            }

            EditorApplication.update += VerifyWhenReady;
        }

        private static void VerifyScene()
        {
            Scene arena = SceneManager.GetActiveScene();
            Require(arena.path == ArenaPath, "BoxingArena is the active Play Mode scene");
            GameObject root = arena.GetRootGameObjects().Single();
            Require(root.name == "BoxingArena", "BoxingArena is the single root");
            Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root) == 0 &&
                root.GetComponentsInChildren<Transform>(true).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0),
                "All scene scripts resolve");

            var readers = root.GetComponentsInChildren<MeshFilter>();
            Require(readers.Length > 50 && readers.All(x => x.sharedMesh && x.sharedMesh.vertexCount > 0),
                $"All {readers.Length} visible mesh filters resolve");
            var renderers = root.GetComponentsInChildren<MeshRenderer>();
            Require(renderers.All(x => x.sharedMaterials.All(m => m && m.shader && m.shader.isSupported)),
                $"Materials and shaders resolve on {renderers.Length} mesh renderers");
            foreach ((string assetName, string materialName) in new[]
            {
                ("RingHouseBadge", "BadgeInk"), ("ConcreteGrain", "GymConcrete"), ("CanvasWeave", "NavyCanvas")
            })
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Game/Art/Textures/Arena/{assetName}.png");
                var material = AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Game/Art/Materials/Arena/{materialName}.mat");
                Require(texture && material && material.GetTexture("_BaseMap") == texture,
                    $"{assetName} imports and resolves on {materialName}");
            }
            Require(Camera.main && Camera.main.name == "Arena Combat Camera", "Arena combat camera is active");
            Require(root.GetComponentsInChildren<Light>().Any(l => l.shadows == LightShadows.Soft),
                "Soft-shadow light resolves");

            Transform collision = root.transform.Find("Ring/Gameplay Collision");
            var boxes = collision.GetComponentsInChildren<BoxCollider>();
            Require(boxes.Length == 5 && boxes.All(b => b.enabled && !b.isTrigger), "Five solid gameplay colliders resolve");
            var floor = boxes.Single(b => b.gameObject.layer == LayerMask.NameToLayer("RingSurface"));
            Require(Mathf.Approximately(floor.bounds.size.x, 6f) && Mathf.Approximately(floor.bounds.size.z, 6f),
                "Default floor measures 6 × 6 meters");

            Scene probeScene = SceneManager.CreateScene("Arena Physics Verification", new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            try
            {
                GameObject testRing = Object.Instantiate(collision.gameObject);
                SceneManager.MoveGameObjectToScene(testRing, probeScene);
                var probe = new GameObject("Boxer Body Verification Probe") { layer = LayerMask.NameToLayer("BoxerBody") };
                SceneManager.MoveGameObjectToScene(probe, probeScene);
                CapsuleCollider capsule = probe.AddComponent<CapsuleCollider>();
                capsule.radius = 0.3f;
                capsule.height = 1.6f;
                Rigidbody body = probe.AddComponent<Rigidbody>();
                body.constraints = RigidbodyConstraints.FreezeRotation;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                PhysicsScene physics = probeScene.GetPhysicsScene();

                foreach (Vector3 direction in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back,
                    (Vector3.forward + Vector3.right).normalized, (Vector3.back + Vector3.left).normalized })
                {
                    body.position = new Vector3(0f, 1.1f, 0f);
                    body.linearVelocity = Vector3.zero;
                    body.WakeUp();
                    for (int step = 0; step < 75; step++)
                    {
                        body.linearVelocity = direction * 8f + Vector3.up * body.linearVelocity.y;
                        physics.Simulate(0.02f);
                    }

                    Vector3 position = body.position;
                    Require(Mathf.Abs(position.x) <= 2.75f && Mathf.Abs(position.z) <= 2.75f &&
                        Vector3.Dot(position, direction) >= 2.6f && Mathf.Abs(position.y - 0.8f) < 0.08f,
                        $"Physics probe stayed on the floor and inside the ring after moving {direction}: {position}");
                }
            }
            finally
            {
                SceneManager.UnloadSceneAsync(probeScene);
            }

        }

        private static void RunInputVerification(bool punchesOnly)
        {
            IEnumerator<float> checks = (punchesOnly ? VerifyPunches() : VerifyMovementAndPunches()).GetEnumerator();
            double next = Time.fixedTimeAsDouble;
            void Advance()
            {
                if (!EditorApplication.isPlaying)
                {
                    EditorApplication.update -= Advance;
                    checks.Dispose();
                    return;
                }

                if (Time.fixedTimeAsDouble < next)
                    return;

                try
                {
                    if (checks.MoveNext())
                    {
                        next = Time.fixedTimeAsDouble + checks.Current;
                        return;
                    }

                    EditorApplication.update -= Advance;
                    checks.Dispose();
                    ScreenCapture.CaptureScreenshot(ScreenshotPath, 1);
                    File.AppendAllText(ReportPath, "All automated Play Mode checks passed. Game View screenshot requested.\n");
                }
                catch (Exception error)
                {
                    EditorApplication.update -= Advance;
                    checks.Dispose();
                    File.AppendAllText(ReportPath, error + "\n");
                    Debug.LogException(error);
                }
            }
            EditorApplication.update += Advance;
        }

        private static IEnumerable<float> VerifyMovement()
        {
            var rigs = Object.FindObjectsByType<BoxerRig>();
            BoxerRig red = rigs.Single(rig => rig.transform.parent.name.Contains("Red", StringComparison.Ordinal));
            BoxerRig blue = rigs.Single(rig => rig != red);
            Rigidbody player = red.GetComponent<Rigidbody>();
            Rigidbody opponent = blue.GetComponent<Rigidbody>();
            Require(player && opponent && red.BodyCollider.attachedRigidbody == player &&
                blue.BodyCollider.attachedRigidbody == opponent, "Both movement bodies own their solid capsules");
            Camera camera = Camera.main;
            BoxingCombatCamera follow = camera.GetComponent<BoxingCombatCamera>();
            AudioListener listener = camera.GetComponent<AudioListener>();
            Require(follow && listener.enabled && Mathf.Approximately(camera.fieldOfView, 55f), "Local camera and AudioListener are active at 55° FOV");

            Vector3 originalPlayer = player.position;
            Vector3 originalOpponent = opponent.position;
            Vector3 start = new Vector3(0f, 0f, -1.4f);
            Vector3 target = new Vector3(0f, 0f, 1.7f);
            float maxSpeed = red.Configuration.Movement.Speed;
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            void SetKeys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            void ResetFighters(Vector3 p, Vector3 o)
            {
                player.position = p;
                opponent.position = o;
                player.linearVelocity = Vector3.zero;
                opponent.linearVelocity = Vector3.zero;
                Physics.SyncTransforms();
            }

            try
            {
                foreach ((Key key, Vector3 axis) in new[] {
                    (Key.W, Vector3.forward), (Key.S, Vector3.back),
                    (Key.A, Vector3.left), (Key.D, Vector3.right) })
                {
                    ResetFighters(start, target);
                    yield return 0.32f;
                    Quaternion leftBefore = red.LeftLeg.Upper.localRotation;
                    Quaternion rightBefore = red.RightLeg.Upper.localRotation;
                    Quaternion armBefore = red.LeftArm.Upper.localRotation;
                    SetKeys(key);
                    yield return 0.08f;
                    float earlySpeed = player.linearVelocity.magnitude;
                    Require(earlySpeed > 0.1f && earlySpeed < maxSpeed * 0.85f, $"{key} ramps up instead of starting at full speed");
                    yield return 0.24f;
                    Vector3 displacement = player.position - start;
                    Require(Vector3.Dot(displacement, axis) > 0.45f && Mathf.Abs(displacement.y) < 0.01f, $"{key} moves in the commanded ring direction");
                    Require(Quaternion.Angle(leftBefore, red.LeftLeg.Upper.localRotation) +
                        Quaternion.Angle(rightBefore, red.RightLeg.Upper.localRotation) > 2f &&
                        Quaternion.Angle(armBefore, red.LeftArm.Upper.localRotation) < 0.01f,
                        $"{key} animates the legs while preserving the guard pose");
                    SetKeys();
                    yield return 0.06f;
                    Require(player.linearVelocity.magnitude > 0.1f && player.linearVelocity.magnitude < maxSpeed, $"{key} decelerates on release");
                    yield return 0.24f;
                    Require(player.linearVelocity.magnitude < 0.1f, $"{key} settles at idle");
                }

                ResetFighters(start, target);
                SetKeys(Key.W, Key.D);
                yield return 0.34f;
                float diagonalSpeed = player.linearVelocity.magnitude;
                Require(player.position.x > 0.28f && player.position.z > start.z + 0.28f &&
                    Mathf.Abs(diagonalSpeed - maxSpeed) < 0.12f, "W+D combines forward and strafe at the configured speed");
                SetKeys();
                yield return 0.28f;
                Vector3 toOpponent = opponent.position - player.position;
                Require(Vector3.Dot(red.transform.forward, toOpponent.normalized) > 0.95f,
                    "The boxer turns to face the opponent after strafing");

                ResetFighters(start, new Vector3(0f, 0f, 0.35f));
                SetKeys(Key.W);
                yield return 0.78f;
                Require(opponent.position.z - player.position.z >= red.BodyCollider.radius + blue.BodyCollider.radius - 0.06f &&
                    opponent.position.z - player.position.z < 1.02f, "Boxer capsules make contact and prevent pass-through");
                SetKeys();
                yield return 0.28f;

                ResetFighters(start, target);
                SetKeys(Key.S);
                yield return 0.85f;
                Require(player.position.z > -3f + red.BodyCollider.radius - 0.08f && player.position.z < -2.49f,
                    "WASD movement stops at the ring boundary");
                SetKeys();
                yield return 0.28f;

                ResetFighters(new Vector3(0f, 0f, 2.5f), new Vector3(0f, 0f, 0.7f));
                yield return 1.05f;
                Require(camera.transform.position.z > 3.2f && camera.transform.position.z < 4.5f,
                    "Camera boom contracts before crossing the north gym wall");

                ResetFighters(originalPlayer, originalOpponent);
                yield return 1.10f;
                Vector3 localFrame = camera.WorldToViewportPoint(red.CameraTarget.position);
                Vector3 opponentFrame = camera.WorldToViewportPoint(blue.CameraTarget.position);
                Require(InFrame(localFrame) && InFrame(opponentFrame) && localFrame.y < 0.51f &&
                    opponentFrame.y > localFrame.y && camera.transform.position.y > red.CameraTarget.position.y + 1f,
                    "Camera framing stays above and behind the local boxer with the opponent higher in view");
                follow.SetLocalTargets(null, null);
                Require(!camera.enabled && !listener.enabled, "Unassigned local camera and listener disable together");
                follow.SetLocalTargets(red.CameraTarget, blue.CameraTarget);
                yield return 0.08f;
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                if (player && opponent)
                    ResetFighters(originalPlayer, originalOpponent);
            }
        }

        private static IEnumerable<float> VerifyMovementAndPunches()
        {
            foreach (float interval in VerifyMovement())
                yield return interval;
            foreach (float interval in VerifyPunches())
                yield return interval;
        }

        private static IEnumerable<float> VerifyPunches()
        {
            var red = Object.FindObjectsByType<BoxerRig>().Single(rig =>
                rig.transform.parent.name.Contains("Red", StringComparison.Ordinal));
            CharacterCombatController combat = red.GetComponent<CharacterCombatController>();
            Require(combat && combat.GetHitboxAnchor(PunchHand.Left) == red.LeftGlove.Hitbox &&
                combat.GetHitboxAnchor(PunchHand.Right) == red.RightGlove.Hitbox, "Both punch attachment points resolve");
            Quaternion chestRest = red.Chest.localRotation;
            Quaternion leftRest = red.LeftArm.Upper.localRotation;
            Quaternion rightRest = red.RightArm.Upper.localRotation;
            Quaternion leftElbowRest = red.LeftArm.Lower.localRotation;
            Quaternion leftWristRest = red.LeftArm.End.localRotation;
            Quaternion rightElbowRest = red.RightArm.Lower.localRotation;
            Quaternion rightWristRest = red.RightArm.End.localRotation;
            var windows = new List<(PunchAttack Attack, bool Active)>();
            void Record(PunchAttack attack, bool active) => windows.Add((attack, active));
            combat.HitWindowChanged += Record;
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            void SetKeys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            var blue = Object.FindObjectsByType<BoxerRig>().Single(rig => rig != red);
            Rigidbody redBody = red.GetComponent<Rigidbody>();
            Rigidbody blueBody = blue.GetComponent<Rigidbody>();
            Vector3 start = new Vector3(0f, 0f, -0.7f);
            redBody.position = start;
            blueBody.position = new Vector3(0f, 0f, 1.6f);
            redBody.linearVelocity = Vector3.zero;
            blueBody.linearVelocity = Vector3.zero;
            Physics.SyncTransforms();

            try
            {
                yield return 0.22f;
                SetKeys(Key.J, Key.K, Key.S);
                yield return 0.15f;
                Require(combat.LeftHandPhase == PunchPhase.Held && combat.RightHandPhase == PunchPhase.Held &&
                    !combat.Attack.HasValue, "Pressing or holding J and K arms each hand");
                SetKeys(Key.K, Key.S);
                yield return 0.06f;
                PunchAttack left = combat.Attack ?? throw new InvalidOperationException("J release did not start a punch.");
                Require(left.Hand == PunchHand.Left && left.Id != 0 && combat.RightHandPhase == PunchPhase.Held,
                    "J release starts a uniquely identified left punch");
                SetKeys(Key.S);
                yield return 0.05f;
                Require(combat.Attack?.Id == left.Id, "K release during windup preserves the running left punch");
                float bestLeft = 0f;
                float leftElbow = 0f;
                float leftWrist = 0f;
                float twist = 0f;
                while (combat.Attack?.Id == left.Id)
                {
                    bestLeft = Mathf.Max(bestLeft, Quaternion.Angle(leftRest, red.LeftArm.Upper.localRotation));
                    leftElbow = Mathf.Max(leftElbow, Quaternion.Angle(leftElbowRest, red.LeftArm.Lower.localRotation));
                    leftWrist = Mathf.Max(leftWrist, Quaternion.Angle(leftWristRest, red.LeftArm.End.localRotation));
                    twist = Mathf.Max(twist, Quaternion.Angle(chestRest, red.Chest.localRotation));
                    yield return 0.02f;
                }
                SetKeys();
                Require(bestLeft > 10f && leftElbow > 5f && leftWrist > 5f && twist > 12f &&
                    Quaternion.Angle(leftRest, red.LeftArm.Upper.localRotation) < 1f, "Left shoulder, elbow, wrist and torso articulate and return to guard");
                Require(Vector3.Distance(start, red.transform.position) > 0.25f, "Holding a movement key continues to move the boxer during a punch");
                Require(windows.Count == 2 && windows[0].Attack.Id == left.Id && windows[0].Active &&
                    windows[1].Attack.Id == left.Id && !windows[1].Active, "Left punch emits one paired active window");
                Require(combat.LeftHandPhase == PunchPhase.Cooldown, "The left hand enters its configured cooldown");

                SetKeys(Key.J);
                yield return 0.04f;
                SetKeys();
                yield return 0.04f;
                Require(!combat.Attack.HasValue && windows.Count == 2, "Releasing J during cooldown does not restart an attack");

                SetKeys(Key.K);
                yield return 0.04f;
                SetKeys();
                yield return 0.06f;
                PunchAttack right = combat.Attack ?? throw new InvalidOperationException("K release did not start a punch.");
                Require(right.Hand == PunchHand.Right && right.Id != left.Id, "K release alternates to the right hand during left cooldown");
                float bestRight = 0f;
                float rightElbow = 0f;
                float rightWrist = 0f;
                twist = 0f;
                while (combat.Attack?.Id == right.Id)
                {
                    bestRight = Mathf.Max(bestRight, Quaternion.Angle(rightRest, red.RightArm.Upper.localRotation));
                    rightElbow = Mathf.Max(rightElbow, Quaternion.Angle(rightElbowRest, red.RightArm.Lower.localRotation));
                    rightWrist = Mathf.Max(rightWrist, Quaternion.Angle(rightWristRest, red.RightArm.End.localRotation));
                    twist = Mathf.Max(twist, Quaternion.Angle(chestRest, red.Chest.localRotation));
                    yield return 0.02f;
                }
                Require(bestRight > 10f && rightElbow > 5f && rightWrist > 5f && twist > 12f &&
                    Quaternion.Angle(rightRest, red.RightArm.Upper.localRotation) < 1f &&
                    Quaternion.Angle(chestRest, red.Chest.localRotation) < 1f, "Right shoulder, elbow, wrist and torso articulate and return to guard");
                Require(windows.Count == 4 && windows[2].Attack.Id == right.Id && windows[2].Active &&
                    windows[3].Attack.Id == right.Id && !windows[3].Active, "Right punch emits one paired active window");
            }
            finally
            {
                combat.HitWindowChanged -= Record;
                InputSystem.RemoveDevice(keyboard);
            }
        }

        private static bool InFrame(Vector3 point) =>
            point.z > 0f && point.x > 0.05f && point.x < 0.95f && point.y > 0.04f && point.y < 0.96f;

        private static void VerifyBoxers()
        {
            var boxers = Object.FindObjectsByType<BoxerRig>();
            Require(boxers.Length == 2 && boxers[0].Configuration && boxers[0].Configuration == boxers[1].Configuration,
                "Both staged boxers resolve and use the same gameplay configuration");
            foreach (BoxerRig rig in boxers)
            {
                string label = rig.transform.parent.name;
                Require(rig.GameplayRoot && rig.VisualRoot && rig.BodyCollider &&
                    rig.BodyCollider.transform.IsChildOf(rig.GameplayRoot) &&
                    rig.BodyCollider.gameObject.layer == LayerMask.NameToLayer("BoxerBody") &&
                    !rig.BodyCollider.isTrigger && rig.Pelvis.IsChildOf(rig.VisualRoot) &&
                    rig.Spine.IsChildOf(rig.Pelvis) && rig.Chest.IsChildOf(rig.Spine) && rig.Head.IsChildOf(rig.Chest),
                    $"{label}: separate gameplay collider and articulated visual spine");
                foreach (BoxerRig.Limb limb in new[] { rig.LeftArm, rig.RightArm, rig.LeftLeg, rig.RightLeg })
                {
                    Require(limb.Upper && limb.Lower && limb.End && limb.Upper.IsChildOf(rig.VisualRoot) &&
                        limb.Lower.parent == limb.Upper && limb.End.parent == limb.Lower, $"{label}: articulated {limb.Upper?.name}");
                }
                Require(rig.LeftGlove.Hand.parent == rig.LeftArm.End && rig.RightGlove.Hand.parent == rig.RightArm.End &&
                    rig.LeftGlove.Hitbox.IsChildOf(rig.LeftGlove.Hand) && rig.RightGlove.Hitbox.IsChildOf(rig.RightGlove.Hand) &&
                    rig.LeftGlove.Effect.IsChildOf(rig.LeftGlove.Hand) && rig.RightGlove.Effect.IsChildOf(rig.RightGlove.Hand) &&
                    rig.HeadgearAnchor.IsChildOf(rig.Head) && rig.HeadHurtboxAnchor.IsChildOf(rig.Head) &&
                    rig.TorsoHurtboxAnchor.IsChildOf(rig.Chest) && rig.StunEffectAnchor.IsChildOf(rig.Head) &&
                    rig.CameraTarget.IsChildOf(rig.GameplayRoot), $"{label}: replaceable anchor references resolve");
                string color = label.Contains("Blue", StringComparison.Ordinal) ? "Blue" : "Red";
                Require(rig.GetComponentsInChildren<MeshRenderer>().Any(r =>
                    r.sharedMaterials.Any(m => m && m.name == color + "Lacquer")),
                    $"{label}: {color} equipment material resolves");
            }
            Require(boxers[0].BodyCollider.radius == boxers[1].BodyCollider.radius &&
                boxers[0].BodyCollider.height == boxers[1].BodyCollider.height,
                "Both boxers share collision dimensions");
            CaptureBoxerCloseup();
        }

        private static void CaptureBoxerCloseup()
        {
            Camera camera = Camera.main;
            Transform pose = camera.transform;
            Vector3 originalPosition = pose.position;
            Quaternion originalRotation = pose.rotation;
            float originalFov = camera.fieldOfView;
            RenderTexture previous = RenderTexture.active;
            RenderTexture target = RenderTexture.GetTemporary(1280, 800, 24);
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                var closeupPosition = new Vector3(3.05f, 1.69f, -0.72f);
                pose.SetPositionAndRotation(closeupPosition,
                    Quaternion.LookRotation(new Vector3(0f, 0.92f, 0.02f) - closeupPosition));
                camera.fieldOfView = 40f;
                RenderPipeline.SubmitRenderRequest(camera,
                    new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                File.WriteAllBytes("Logs/BoxerVerification.png", image.EncodeToPNG());
            }
            finally
            {
                pose.SetPositionAndRotation(originalPosition, originalRotation);
                camera.fieldOfView = originalFov;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(image);
            }
        }

        private static void Require(bool condition, string label)
        {
            File.AppendAllText(ReportPath, (condition ? "PASS " : "FAIL ") + label + "\n");
            if (!condition)
                throw new InvalidOperationException(label);
        }
    }
}
