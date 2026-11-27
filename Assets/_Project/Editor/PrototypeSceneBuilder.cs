using System.IO;
using FleshToFuel.Core;
using FleshToFuel.Data;
using FleshToFuel.Entities;
using FleshToFuel.Interactables;
using FleshToFuel.Player;
using FleshToFuel.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FleshToFuel.Editor
{
    public static class PrototypeSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/FleshToFuel.unity";
        private const string DataDir = "Assets/_Project/Data";
        private const string ArtDir = "Assets/_Project/Art";

        [MenuItem("FleshToFuel/Build Prototype Scene")]
        public static void BuildPrototype()
        {
            EnsureDirectories();
            EnsureTMPEssentials();

            Sprite whiteSprite = CreateOrLoadSprite("WhiteSquare.png", false);
            Sprite ringSprite = CreateOrLoadSprite("RadialRing.png", true);

            // 1. Create ScriptableObjects
            var gameConfig = CreateOrLoadAsset<GameConfigSO>($"{DataDir}/GameConfig.asset");
            var turretData = CreateOrLoadAsset<FacilityDataSO>($"{DataDir}/MannedTurretData.asset");
            var waveData = CreateOrLoadAsset<WaveDataSO>($"{DataDir}/WaveData.asset");

            var traitNormal = CreateOrLoadAsset<SurvivorTraitSO>($"{DataDir}/Trait_Normal.asset");
            traitNormal.traitId = "Normal";
            traitNormal.displayName = "Normal";
            traitNormal.fireRateMultiplier = 1.0f;
            traitNormal.grindBiomassAmount = 15f;
            traitNormal.bodyColor = new Color(0.25f, 0.72f, 0.92f, 1f);
            EditorUtility.SetDirty(traitNormal);

            var traitHunter = CreateOrLoadAsset<SurvivorTraitSO>($"{DataDir}/Trait_Hunter.asset");
            traitHunter.traitId = "Hunter";
            traitHunter.displayName = "Hunter";
            traitHunter.fireRateMultiplier = 1.5f;
            traitHunter.grindBiomassAmount = 15f;
            traitHunter.bodyColor = new Color(0.95f, 0.65f, 0.18f, 1f);
            EditorUtility.SetDirty(traitHunter);

            var traitHighCal = CreateOrLoadAsset<SurvivorTraitSO>($"{DataDir}/Trait_HighCalorie.asset");
            traitHighCal.traitId = "HighCalorie";
            traitHighCal.displayName = "HighCal";
            traitHighCal.fireRateMultiplier = 0.8f;
            traitHighCal.grindBiomassAmount = 45f;
            traitHighCal.bodyColor = new Color(0.92f, 0.35f, 0.75f, 1f);
            EditorUtility.SetDirty(traitHighCal);

            AssetDatabase.SaveAssets();

            // 2. Create New Scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting
            var lightGo = new GameObject("Directional Light");
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(1f, 0.96f, 0.88f, 1f);
            dirLight.intensity = 1.15f;
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            RenderSettings.ambientLight = new Color(0.28f, 0.32f, 0.36f, 1f);

            // Camera (Quarter-view)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 44f;
            cam.backgroundColor = new Color(0.11f, 0.13f, 0.15f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.transform.position = new Vector3(0f, 25f, -18f);
            camGo.transform.LookAt(new Vector3(0f, 0f, -0.5f));
            camGo.AddComponent<AudioListener>();

            // 3. Environment & Base Walls (16.4 x 16.4 base, top at Y = 0)
            var envRoot = new GameObject("Environment");
            CreateBox("WastelandGround", envRoot.transform, new Vector3(0f, -0.52f, 0f), new Vector3(55f, 1f, 55f), new Color(0.18f, 0.21f, 0.19f), true);
            CreateBox("BaseFloor", envRoot.transform, new Vector3(0f, -0.50f, 0f), new Vector3(16.2f, 1f, 16.2f), new Color(0.27f, 0.29f, 0.32f), true);

            Color wallColor = new Color(0.38f, 0.42f, 0.46f);
            CreateBox("Wall_North", envRoot.transform, new Vector3(0f, 0.75f, 8.3f), new Vector3(17.2f, 1.5f, 0.6f), wallColor, true);
            CreateBox("Wall_South", envRoot.transform, new Vector3(0f, 0.75f, -8.3f), new Vector3(17.2f, 1.5f, 0.6f), wallColor, true);
            CreateBox("Wall_East", envRoot.transform, new Vector3(8.3f, 0.75f, 0f), new Vector3(0.6f, 1.5f, 16.0f), wallColor, true);
            CreateBox("Wall_West", envRoot.transform, new Vector3(-8.3f, 0.75f, 0f), new Vector3(0.6f, 1.5f, 16.0f), wallColor, true);

            // 4. Core Managers
            var systemsRoot = new GameObject("GameSystems");
            var gm = systemsRoot.AddComponent<GameManager>();
            var resMgr = systemsRoot.AddComponent<ResourceManager>();
            var baseHealth = systemsRoot.AddComponent<BaseHealth>();
            var spawner = systemsRoot.AddComponent<WaveSpawner>();

            gm.Configure(gameConfig, resMgr, baseHealth);
            resMgr.Initialize(gameConfig);
            baseHealth.Initialize(gameConfig);
            spawner.Configure(gameConfig, waveData, new[] { traitNormal, traitHunter, traitHighCal });

            // 5. Player
            var playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(0f, 0f, -1.2f);
            var cc = playerGo.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.height = 1.8f;
            cc.radius = 0.4f;

            var playerBody = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.DestroyImmediate(playerBody.GetComponent<Collider>());
            playerBody.name = "Body";
            playerBody.transform.SetParent(playerGo.transform, false);
            playerBody.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            SetColor(playerBody, new Color(0.95f, 0.85f, 0.35f));

            var visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(visor.GetComponent<Collider>());
            visor.name = "Visor";
            visor.transform.SetParent(playerGo.transform, false);
            visor.transform.localPosition = new Vector3(0f, 1.35f, 0.35f);
            visor.transform.localScale = new Vector3(0.55f, 0.22f, 0.3f);
            SetColor(visor, new Color(0.15f, 0.2f, 0.25f));

            var stackAnchor = new GameObject("StackAnchor").transform;
            stackAnchor.SetParent(playerGo.transform, false);
            stackAnchor.localPosition = new Vector3(0f, 0.8f, -0.55f);

            var carryAnchor = new GameObject("CarryAnchor").transform;
            carryAnchor.SetParent(playerGo.transform, false);
            carryAnchor.localPosition = new Vector3(0f, 1.6f, -0.4f);

            var playerRing = CreateWorldRing(playerGo.transform, new Vector3(0f, 0.06f, 0f), 1.8f, ringSprite, new Color(0.3f, 0.95f, 0.5f, 0.9f));
            var pc = playerGo.AddComponent<PlayerController>();
            pc.Configure(gameConfig, stackAnchor, carryAnchor, playerRing, new Vector3(0f, 0f, -1.2f));

            // 6. Central Interactable Zones
            var zonesRoot = new GameObject("InteractableZones");

            // Escape Rocket (North Center)
            var rocketZoneGo = CreateZoneObject<EscapeRocketZone>("Zone_EscapeRocket", zonesRoot.transform, new Vector3(0f, 0f, 3.0f), new Color(0.85f, 0.88f, 0.94f), ringSprite, out var rocketRing, out var rocketLabel, 3.6f);
            CreateCylinder("RocketBody", rocketZoneGo.transform, new Vector3(0f, 1.2f, 0f), new Vector3(0.85f, 1.2f, 0.85f), new Color(0.88f, 0.9f, 0.94f));
            CreateCylinder("RocketTip", rocketZoneGo.transform, new Vector3(0f, 2.6f, 0f), new Vector3(0.55f, 0.4f, 0.55f), new Color(0.9f, 0.28f, 0.24f));
            rocketZoneGo.GetComponent<EscapeRocketZone>().ConfigureVisuals(rocketRing, rocketLabel, 1.8f);

            // Generator (West Center)
            var genZoneGo = CreateZoneObject<GeneratorZone>("Zone_Generator", zonesRoot.transform, new Vector3(-3.2f, 0f, 0f), new Color(0.2f, 0.85f, 0.45f), ringSprite, out var genRing, out var genLabel, 2.1f);
            CreateBox("GeneratorTank", genZoneGo.transform, new Vector3(0f, 0.65f, 0f), new Vector3(1.0f, 1.3f, 1.0f), new Color(0.18f, 0.75f, 0.45f), false);
            genZoneGo.GetComponent<GeneratorZone>().ConfigureVisuals(genRing, genLabel, 1.6f);

            // Grinder (East Center)
            var grindZoneGo = CreateZoneObject<GrinderZone>("Zone_Grinder", zonesRoot.transform, new Vector3(3.2f, 0f, 0f), new Color(0.92f, 0.28f, 0.22f), ringSprite, out var grindRing, out var grindLabel, 2.1f);
            CreateBox("GrinderMachine", grindZoneGo.transform, new Vector3(0f, 0.6f, 0f), new Vector3(1.0f, 1.2f, 1.0f), new Color(0.75f, 0.22f, 0.2f), false);
            grindZoneGo.GetComponent<GrinderZone>().ConfigureVisuals(grindRing, grindLabel, 1.6f);

            // Wave Start Pad (South Center)
            var waveZoneGo = CreateZoneObject<WaveStartZone>("Zone_WaveStart", zonesRoot.transform, new Vector3(0f, 0f, -3.0f), new Color(0.95f, 0.72f, 0.18f), ringSprite, out var waveRing, out var waveLabel, 0.4f);
            waveZoneGo.GetComponent<WaveStartZone>().ConfigureVisuals(waveRing, waveLabel, 1.6f);

            // 7. 4 Cardinal Turret Build Zones
            CreateTurretBuildSlot("TurretSlot_North", zonesRoot.transform, new Vector3(0f, 0f, 6.5f), turretData, ringSprite);
            CreateTurretBuildSlot("TurretSlot_South", zonesRoot.transform, new Vector3(0f, 0f, -6.5f), turretData, ringSprite);
            CreateTurretBuildSlot("TurretSlot_East", zonesRoot.transform, new Vector3(6.5f, 0f, 0f), turretData, ringSprite);
            CreateTurretBuildSlot("TurretSlot_West", zonesRoot.transform, new Vector3(-6.5f, 0f, 0f), turretData, ringSprite);

            // 8. UI & EventSystem
            CreateEventSystem();
            CreateHUD(whiteSprite, dirLight);

            // Save Scene & Add to Build Settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.Refresh();
            Debug.Log("[FleshToFuel] Prototype scene built and saved to " + ScenePath);
        }

        private static void EnsureDirectories()
        {
            Directory.CreateDirectory("Assets/_Project/Scenes");
            Directory.CreateDirectory(DataDir);
            Directory.CreateDirectory(ArtDir);
        }

        private static void EnsureTMPEssentials()
        {
            if (Directory.Exists("Assets/TextMesh Pro/Resources")) return;
            string tmpPackagePath = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
            if (File.Exists(tmpPackagePath))
            {
                AssetDatabase.ImportPackage(tmpPackagePath, false);
            }
        }

        private static T CreateOrLoadAsset<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var instance = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(instance, path);
            return instance;
        }

        private static Sprite CreateOrLoadSprite(string fileName, bool isRing)
        {
            string assetPath = $"{ArtDir}/{fileName}";
            if (!File.Exists(assetPath))
            {
                int size = isRing ? 128 : 16;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float center = (size - 1) * 0.5f;
                float outerR = size * 0.48f;
                float innerR = size * 0.34f;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        if (!isRing)
                        {
                            tex.SetPixel(x, y, Color.white);
                        }
                        else
                        {
                            float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                            bool inside = d <= outerR && d >= innerR;
                            tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                        }
                    }
                }
                tex.Apply();
                File.WriteAllBytes(assetPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(assetPath);
            }

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Color color, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            SetColor(go, color);
            return go;
        }

        private static GameObject CreateCylinder(string name, Transform parent, Vector3 localPos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            SetColor(go, color);
            return go;
        }

        private static void SetColor(GameObject go, Color color)
        {
            var rend = go.GetComponent<Renderer>();
            if (rend == null) return;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader) { color = color };
            rend.sharedMaterial = mat;
        }

        private static GameObject CreateZoneObject<T>(string name, Transform parent, Vector3 pos, Color padColor, Sprite ringSprite, out Image ring, out TMP_Text label, float labelHeight = 0.4f) where T : InteractableZoneBase
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            CreateCylinder("Pad", go.transform, new Vector3(0f, 0.02f, 0f), new Vector3(2.4f, 0.02f, 2.4f), padColor);
            ring = CreateWorldRing(go.transform, new Vector3(0f, 0.06f, 0f), 2.8f, ringSprite, Color.white);
            label = CreateWorldLabel(go.transform, new Vector3(0f, labelHeight, -1.25f));

            go.AddComponent<T>();
            return go;
        }

        private static void CreateTurretBuildSlot(string name, Transform parent, Vector3 pos, FacilityDataSO turretData, Sprite ringSprite)
        {
            var zoneGo = CreateZoneObject<TurretBuildZone>(name, parent, pos, new Color(0.32f, 0.56f, 0.85f), ringSprite, out var ring, out var label, 0.45f);
            var zone = zoneGo.GetComponent<TurretBuildZone>();
            zone.ConfigureVisuals(ring, label, 1.6f);

            var turretGo = new GameObject("MannedTurret");
            turretGo.transform.SetParent(zoneGo.transform, false);
            turretGo.transform.localPosition = Vector3.zero;

            CreateCylinder("Base", turretGo.transform, new Vector3(0f, 0.35f, 0f), new Vector3(1.1f, 0.35f, 1.1f), new Color(0.25f, 0.3f, 0.36f));

            var head = new GameObject("Head").transform;
            head.SetParent(turretGo.transform, false);
            head.localPosition = new Vector3(0f, 0.9f, 0f);

            var gunBox = CreateBox("GunBody", head, new Vector3(0f, 0f, 0.25f), new Vector3(0.45f, 0.35f, 1.1f), new Color(0.18f, 0.22f, 0.26f), false);
            gunBox.transform.localPosition = new Vector3(0f, 0f, 0.25f);

            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(head, false);
            muzzle.localPosition = new Vector3(0f, 0f, 0.85f);

            var seat = new GameObject("SeatAnchor").transform;
            seat.SetParent(turretGo.transform, false);
            seat.localPosition = new Vector3(0f, 0.4f, -0.55f);

            var lr = turretGo.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.08f;
            lr.endWidth = 0.03f;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = new Color(1f, 0.88f, 0.3f, 1f);
            lr.endColor = new Color(1f, 0.45f, 0.1f, 0.4f);

            var turret = turretGo.AddComponent<MannedTurret>();
            turret.ConfigureAnchors(head, muzzle, seat, lr);
            zone.ConfigureTurret(turretData, turret);
        }

        private static Image CreateWorldRing(Transform parent, Vector3 localPos, float size, Sprite ringSprite, Color color)
        {
            var canvasGo = new GameObject("RingCanvas");
            canvasGo.transform.SetParent(parent, false);
            canvasGo.transform.localPosition = localPos;
            canvasGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var rect = canvasGo.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(size, size);

            var imgGo = new GameObject("ProgressRing");
            imgGo.transform.SetParent(canvasGo.transform, false);
            var img = imgGo.AddComponent<Image>();
            img.sprite = ringSprite;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Top;
            img.color = color;
            img.fillAmount = 0f;
            img.rectTransform.anchorMin = Vector2.zero;
            img.rectTransform.anchorMax = Vector2.one;
            img.rectTransform.offsetMin = Vector2.zero;
            img.rectTransform.offsetMax = Vector2.zero;
            return img;
        }

        private static TMP_Text CreateWorldLabel(Transform parent, Vector3 localPos)
        {
            var canvasGo = new GameObject("LabelCanvas");
            canvasGo.transform.SetParent(parent, false);
            canvasGo.transform.localPosition = localPos;
            canvasGo.transform.localRotation = Quaternion.Euler(52f, 0f, 0f);
            canvasGo.transform.localScale = Vector3.one * 0.014f;
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(canvasGo.transform, false);
            var tmp = txtGo.AddComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 28f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(280f, 80f);
            return tmp;
        }

        private static void CreateEventSystem()
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private static void CreateHUD(Sprite whiteSprite, Light dirLight)
        {
            var canvasGo = new GameObject("HUDCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            var hud = canvasGo.AddComponent<GameHUD>();

            // Top bar background
            var topBar = CreateUIPanel("TopBar", canvasGo.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -110f), new Vector2(0f, 0f), new Color(0.08f, 0.1f, 0.12f, 0.85f), whiteSprite);

            var phaseWaveTxt = CreateUIText("PhaseWaveText", topBar.transform, new Vector2(24f, -10f), new Vector2(560f, 40f), 28f, TextAlignmentOptions.Left, Color.white);
            var resourcesTxt = CreateUIText("ResourcesText", topBar.transform, new Vector2(24f, -55f), new Vector2(680f, 36f), 22f, TextAlignmentOptions.Left, new Color(0.85f, 0.92f, 0.95f));

            CreateBar("WallBar", topBar.transform, new Vector2(-460f, -55f), new Vector2(210f, 28f), new Color(0.85f, 0.25f, 0.25f), whiteSprite, out var wallFill, out var wallTxt);
            CreateBar("BatteryBar", topBar.transform, new Vector2(-235f, -55f), new Vector2(210f, 28f), new Color(0.22f, 0.85f, 0.45f), whiteSprite, out var batFill, out var batTxt);
            CreateBar("EscapeBar", topBar.transform, new Vector2(-15f, -55f), new Vector2(210f, 28f), new Color(0.32f, 0.72f, 0.98f), whiteSprite, out var escFill, out var escTxt);

            // Blackout Banner
            var blackoutGo = CreateUIPanel("BlackoutBanner", canvasGo.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-180f, -165f), new Vector2(180f, -120f), new Color(0.85f, 0.12f, 0.12f, 0.9f), whiteSprite);
            var blackoutTxt = CreateUIText("BlackoutText", blackoutGo.transform, Vector2.zero, new Vector2(360f, 45f), 24f, TextAlignmentOptions.Center, Color.white);
            blackoutTxt.text = "BLACKOUT! TURRETS OFFLINE!";
            StretchRect(blackoutTxt.rectTransform);
            blackoutGo.SetActive(false);

            // Speed Panel (Bottom Center)
            var speedPanel = CreateUIPanel("SpeedPanel", canvasGo.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-170f, 20f), new Vector2(170f, 84f), new Color(0.08f, 0.1f, 0.12f, 0.85f), whiteSprite);
            var b1x = CreateUIButton("Btn1x", speedPanel.transform, new Vector2(-105f, 0f), new Vector2(95f, 46f), "1x", whiteSprite);
            var b2x = CreateUIButton("Btn2x", speedPanel.transform, new Vector2(0f, 0f), new Vector2(95f, 46f), "2x", whiteSprite);
            var b3x = CreateUIButton("Btn3x", speedPanel.transform, new Vector2(105f, 0f), new Vector2(95f, 46f), "3x", whiteSprite);
            speedPanel.SetActive(false);

            // End Screen Panel
            var endPanel = CreateUIPanel("EndPanel", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.06f, 0.08f, 0.88f), whiteSprite);
            var endTitle = CreateUIText("EndTitle", endPanel.transform, new Vector2(0f, 50f), new Vector2(800f, 180f), 46f, TextAlignmentOptions.Center, Color.white);
            endTitle.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            endTitle.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            var restartBtn = CreateUIButton("RestartButton", endPanel.transform, new Vector2(0f, -80f), new Vector2(240f, 64f), "RESTART", whiteSprite);
            endPanel.SetActive(false);

            hud.WireUI(
                phaseWaveTxt, resourcesTxt,
                wallFill, wallTxt,
                batFill, batTxt,
                escFill, escTxt,
                blackoutGo,
                speedPanel, b1x, b2x, b3x,
                endPanel, endTitle, restartBtn,
                dirLight
            );
        }

        private static GameObject CreateUIPanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color, Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            var rect = img.rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return go;
        }

        private static TMP_Text CreateUIText(string name, Transform parent, Vector2 anchoredPos, Vector2 size, float fontSize, TextAlignmentOptions align, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.color = color;
            var rect = tmp.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
            return tmp;
        }

        private static void CreateBar(string name, Transform parent, Vector2 anchoredPos, Vector2 size, Color fillColor, Sprite whiteSprite, out Image fillImg, out TMP_Text labelTxt)
        {
            var bg = new GameObject(name);
            bg.transform.SetParent(parent, false);
            var bgImg = bg.AddComponent<Image>();
            bgImg.sprite = whiteSprite;
            bgImg.color = new Color(0.16f, 0.18f, 0.22f, 1f);
            var bgRect = bgImg.rectTransform;
            bgRect.anchorMin = new Vector2(1f, 0.5f);
            bgRect.anchorMax = new Vector2(1f, 0.5f);
            bgRect.pivot = new Vector2(1f, 0.5f);
            bgRect.anchoredPosition = anchoredPos;
            bgRect.sizeDelta = size;

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(bg.transform, false);
            fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = whiteSprite;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.color = fillColor;
            StretchRect(fillImg.rectTransform);

            var txtGo = new GameObject("Text");
            txtGo.transform.SetParent(bg.transform, false);
            labelTxt = txtGo.AddComponent<TextMeshProUGUI>();
            labelTxt.fontSize = 18f;
            labelTxt.fontStyle = FontStyles.Bold;
            labelTxt.alignment = TextAlignmentOptions.Center;
            labelTxt.color = Color.white;
            StretchRect(labelTxt.rectTransform);
        }

        private static Button CreateUIButton(string name, Transform parent, Vector2 anchoredPos, Vector2 size, string text, Sprite whiteSprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = whiteSprite;
            img.color = new Color(0.22f, 0.25f, 0.30f, 1f);
            var rect = img.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var btn = go.AddComponent<Button>();

            var txtGo = new GameObject("Text");
            txtGo.transform.SetParent(go.transform, false);
            var tmp = txtGo.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 22f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            StretchRect(tmp.rectTransform);

            return btn;
        }

        private static void StretchRect(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
