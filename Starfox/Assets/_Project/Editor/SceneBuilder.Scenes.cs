using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Starfox.Core;
using Starfox.Enemies;
using Starfox.Level;
using Starfox.Player;
using Starfox.UI;

namespace Starfox.EditorTools
{
    public static partial class SceneBuilder
    {
        private const string ScenesDir = ProjectRoot + "/Scenes";
        private const float RailHeight = 12f;
        private const float BossArenaZ = 6375f;
        private const float WaveActivationDistance = 140f;

        private static readonly Color FogColor = new Color(0.62f, 0.71f, 0.84f);
        private static readonly Color UIAccent = new Color(0.45f, 0.95f, 1f);

        private static TMP_FontAsset titleFont;
        private static TMP_FontAsset bodyFont;
        private static System.Random rng;
        private static SceneryKit sceneryKit;

        [MenuItem("Starfox/Generar prefabs i escenes")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            materialCache.Clear();
            EnsureFolder(GeneratedDir);
            ConfigureTextureImporters();
            if (!EnsureTextMeshProResources())
            {
                Debug.LogWarning("[SceneBuilder] S'estan important els recursos de TextMesh Pro. Torna a executar el generador quan acabi.");
                return;
            }
            titleFont = CreateFontAsset("Audiowide-Regular", "Audiowide SDF");
            bodyFont = CreateFontAsset("Orbitron-Variable", "Orbitron SDF");

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabSet prefabs = BuildPrefabs();
            sceneryKit = BuildSceneryKit();

            BuildGameplayScene(prefabs);
            BuildMainMenuScene(prefabs);
            BuildCreditsScene(prefabs);

            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene($"{ScenesDir}/MainMenu.unity");
            Debug.Log("[SceneBuilder] Prefabs i escenes generats correctament.");
        }

        #region TextMesh Pro
        private static bool EnsureTextMeshProResources()
        {
            if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset")) return true;

            var ugui = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
            string package = Path.Combine(ugui.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
            UnityEditor.AssetPackage.Package.Import(package, false);
            return false;
        }

        private static TMP_FontAsset CreateFontAsset(string ttfName, string assetName)
        {
            string path = $"{ProjectRoot}/UI/Fonts/{assetName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null) return existing;

            var font = Load<Font>($"{ProjectRoot}/UI/Fonts/{ttfName}.ttf");
            var fontAsset = TMP_FontAsset.CreateFontAsset(font, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
            fontAsset.name = assetName;
            AssetDatabase.CreateAsset(fontAsset, path);

            fontAsset.atlasTextures[0].name = assetName + " Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
            fontAsset.material.name = assetName + " Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

            fontAsset.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~·ÀÈÉÍÏÒÓÚÜÇàèéíïòóúüç", out _);
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }
        #endregion

        #region Escena de joc
        private static void BuildGameplayScene(PrefabSet p)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            rng = new System.Random(64);

            SetupLighting(new Vector3(48f, -35f, 0f));
            PrefabUtility.InstantiatePrefab(p.managers);

            var systems = new GameObject("GameSystems");
            var pool = systems.AddComponent<ObjectPool>();
            ConfigurePool(pool, new (string, GameObject, int)[]
            {
                ("PlayerLaser", p.playerLaser, 40),
                ("PlayerBomb", p.playerBomb, 4),
                ("EnemyLaser", p.enemyLaser, 40),
                ("LaserImpactVFX", p.laserImpactVFX, 20),
                ("BombExplosionVFX", p.explosionVFX, 12)
            });
            var checkpoints = systems.AddComponent<CheckpointManager>();
            systems.AddComponent<DebugHotkeys>();
            var levelController = systems.AddComponent<LevelController>();

            var rail = new GameObject("Rail");
            rail.transform.position = new Vector3(0f, RailHeight, 0f);
            var railMover = rail.AddComponent<RailMover>();
            var player = (GameObject)PrefabUtility.InstantiatePrefab(p.player, rail.transform);
            player.transform.localPosition = Vector3.zero;
            Set(railMover, "playerShip", player.transform);

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = FogColor;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 620f;
            RenderSettings.skybox = CreateSkyMaterial();
            camera.fieldOfView = 62f;
            cameraGo.AddComponent<AudioListener>();
            cameraGo.transform.position = new Vector3(0f, RailHeight + 2.5f, -9f);
            var follower = cameraGo.AddComponent<RailCameraFollower>();
            Set(follower, "railTransform", rail.transform);
            Set(follower, "shipTransform", player.transform);
            cameraGo.AddComponent<CameraShake>();

            var bossGo = (GameObject)PrefabUtility.InstantiatePrefab(p.boss);
            bossGo.transform.SetPositionAndRotation(new Vector3(0f, RailHeight + 2f, BossArenaZ + 85f), Quaternion.Euler(0f, 180f, 0f));
            var boss = bossGo.GetComponent<BossController>();

            Set(levelController, "railMover", railMover);
            Set(levelController, "bossController", boss);
            Set(checkpoints, "railMover", railMover);
            Set(checkpoints, "playerShip", player.GetComponent<PlayerShipController>());
            Set(checkpoints, "cameraFollower", follower);
            Set(checkpoints, "playerHealth", player.GetComponent<PlayerHealthShield>());

            BuildLevel(p);
            BuildGameplayUI(player, camera);
            CreateEventSystem();

            SaveScene(scene, "Gameplay");
        }

        private static void ConfigurePool(ObjectPool pool, (string key, GameObject prefab, int size)[] entries)
        {
            var so = new SerializedObject(pool);
            var list = so.FindProperty("poolConfigurations");
            list.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("poolKey").stringValue = entries[i].key;
                element.FindPropertyRelative("prefab").objectReferenceValue = entries[i].prefab;
                element.FindPropertyRelative("initialSize").intValue = entries[i].size;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupLighting(Vector3 sunEuler)
        {
            var sun = new GameObject("Directional Light");
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.95f, 0.86f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(sunEuler);
            RenderSettings.sun = light;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.68f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.48f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.27f, 0.25f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogStartDistance = 170f;
            RenderSettings.fogEndDistance = 520f;
            RenderSettings.skybox = null;

            var volumeGo = new GameObject("Global Volume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
        }

        private static void SaveScene(Scene scene, string name)
        {
            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/{name}.unity");
        }
        #endregion

        #region Nivell
        private static float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);
        private static float Side() => rng.Next(2) == 0 ? -1f : 1f;

        private static GameObject Place(GameObject prefab, Transform parent, Vector3 position, float yaw = 0f, Vector3? scale = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            if (scale.HasValue) go.transform.localScale = scale.Value;
            return go;
        }

        private static Transform Wave(Transform parent, float z)
        {
            var go = new GameObject($"Wave_{z:0000}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, 0f, z);
            var contents = new GameObject("Contents");
            contents.transform.SetParent(go.transform, false);
            var trigger = go.AddComponent<WaveTrigger>();
            Set(trigger, "triggerZ", z);
            Set(trigger, "activationDistanceThreshold", WaveActivationDistance);
            Set(trigger, "preplacedWaveRoot", contents);
            return contents.transform;
        }

        private static void BuildLevel(PrefabSet p)
        {
            var level = new GameObject("Level").transform;

            BuildScenery(p, sceneryKit, level);
            BuildCorridorObstacles(p, level);
            BuildWaves(p, level);

            var cp1 = Place(p.checkpointGate, level, new Vector3(0f, RailHeight, 2375f));
            cp1.name = "Checkpoint_1";
            Set(cp1.GetComponent<CheckpointTrigger>(), "checkpointIndex", 1);
            var cp2 = Place(p.checkpointGate, level, new Vector3(0f, RailHeight, 4750f));
            cp2.name = "Checkpoint_2";
            Set(cp2.GetComponent<CheckpointTrigger>(), "checkpointIndex", 2);
        }

        private static void BuildCorridorObstacles(PrefabSet p, Transform level)
        {
            var obstacles = new GameObject("CorridorBuildings").transform;
            obstacles.SetParent(level, false);

            // Gratacels al mig de l'avinguda i torres a la base
            foreach (float z in new[] { 300f, 560f, 840f, 1320f, 1600f, 1880f, 2160f })
            {
                Place(sceneryKit.skyscraperObstacle, obstacles, new Vector3(Side() * Range(5f, 10f), 0f, z), rng.Next(4) * 90f);
            }
            foreach (float z in new[] { 5150f, 5920f })
            {
                Place(p.tower, obstacles, new Vector3(Side() * Range(3f, 10f), 0f, z), 0f, Vector3.one * Range(9f, 12f));
            }

            // Portals que només deixen passar pel centre
            foreach (float z in new[] { 720f, 1750f, 5400f })
            {
                Place(p.arch, obstacles, new Vector3(0f, 0f, z), 0f, Vector3.one * 36f);
            }

            // Barreres làser alternant meitat superior i inferior del corredor
            float[] gateZ = { 5050f, 5650f, 6080f };
            for (int i = 0; i < gateZ.Length; i++)
            {
                float y = i % 2 == 0 ? RailHeight + 4.5f : RailHeight - 4.5f;
                Place(p.laserGate, obstacles, new Vector3(0f, y, gateZ[i]));
            }
        }

        private static void Interceptors(PrefabSet p, Transform wave, float z, params Vector2[] offsets)
        {
            for (int i = 0; i < offsets.Length; i++)
            {
                Place(p.interceptor, wave, new Vector3(offsets[i].x, RailHeight + offsets[i].y, z + i * 12f), 180f);
            }
        }

        private static void Asteroids(PrefabSet p, Transform wave, float z, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var pos = new Vector3(Range(-15f, 15f), RailHeight + Range(-7f, 8f), z + Range(0f, 120f));
                var asteroid = Place(p.asteroid, wave, pos, Range(0f, 360f), Vector3.one * Range(4f, 8f));
                if (rng.NextDouble() < 0.35)
                {
                    Set(asteroid.GetComponent<AsteroidObstacle>(), "driftVelocity", new Vector3(Side() * Range(1.5f, 4f), Range(-1f, 1f), 0f));
                }
            }
        }

        private static void BuildWaves(PrefabSet p, Transform level)
        {
            var waves = new GameObject("Waves").transform;
            waves.SetParent(level, false);
            Transform w;

            // Tram 1: ciutat
            w = Wave(waves, 400f);
            Interceptors(p, w, 460f, new Vector2(-8f, 2f), new Vector2(0f, 5f), new Vector2(8f, 1f));

            w = Wave(waves, 650f);
            Place(p.groundVehicle, w, new Vector3(-10f, 0f, 720f), 180f);
            Place(p.groundVehicle, w, new Vector3(10f, 0f, 760f), 180f);
            Place(p.supplyRing, w, new Vector3(0f, RailHeight, 700f));

            w = Wave(waves, 950f);
            Interceptors(p, w, 1010f, new Vector2(0f, 4f), new Vector2(-7f, 0f), new Vector2(7f, 0f), new Vector2(0f, -4f));

            w = Wave(waves, 1220f);
            Place(p.turret, w, new Vector3(-12f, 0f, 1290f), 180f);
            Place(p.turret, w, new Vector3(12f, 0f, 1320f), 180f);
            Place(p.bombPickup, w, new Vector3(-5f, RailHeight + 3f, 1300f));

            w = Wave(waves, 1480f);
            Interceptors(p, w, 1540f, new Vector2(-10f, 3f), new Vector2(-3f, 6f), new Vector2(4f, 3f));

            w = Wave(waves, 1760f);
            Place(p.groundVehicle, w, new Vector3(-6f, 0f, 1830f), 180f);
            Place(p.groundVehicle, w, new Vector3(9f, 0f, 1860f), 180f);
            Interceptors(p, w, 1850f, new Vector2(-6f, 5f), new Vector2(6f, 5f));

            w = Wave(waves, 2040f);
            Interceptors(p, w, 2100f, new Vector2(-9f, 0f), new Vector2(-3f, 4f), new Vector2(3f, 4f), new Vector2(9f, 0f));

            w = Wave(waves, 2250f);
            Place(p.supplyRing, w, new Vector3(4f, RailHeight - 2f, 2320f));

            // Tram 2: canó d'asteroides
            w = Wave(waves, 2480f);
            Asteroids(p, w, 2540f, 8);

            w = Wave(waves, 2760f);
            Asteroids(p, w, 2820f, 6);
            Place(p.laserUpgrade, w, new Vector3(0f, RailHeight + 2f, 2880f));

            w = Wave(waves, 3020f);
            Interceptors(p, w, 3080f, new Vector2(-8f, -2f), new Vector2(0f, 3f), new Vector2(8f, -2f));

            w = Wave(waves, 3260f);
            Asteroids(p, w, 3320f, 7);
            Place(p.groundVehicle, w, new Vector3(-8f, 0f, 3360f), 180f);
            Place(p.groundVehicle, w, new Vector3(8f, 0f, 3400f), 180f);

            w = Wave(waves, 3520f);
            Asteroids(p, w, 3580f, 6);
            Place(p.supplyRing, w, new Vector3(-6f, RailHeight + 1f, 3640f));

            w = Wave(waves, 3800f);
            Interceptors(p, w, 3860f, new Vector2(-10f, 4f), new Vector2(-4f, 0f), new Vector2(4f, 0f), new Vector2(10f, 4f));

            w = Wave(waves, 4060f);
            Asteroids(p, w, 4120f, 9);
            Place(p.laserUpgrade, w, new Vector3(6f, RailHeight - 3f, 4180f));

            w = Wave(waves, 4320f);
            Place(p.groundVehicle, w, new Vector3(-9f, 0f, 4390f), 180f);
            Place(p.turret, w, new Vector3(12f, 0f, 4420f), 180f);
            Place(p.turret, w, new Vector3(-12f, 0f, 4450f), 180f);

            w = Wave(waves, 4560f);
            Asteroids(p, w, 4610f, 6);
            Place(p.supplyRing, w, new Vector3(0f, RailHeight + 3f, 4680f));

            // Tram 3: base militar
            w = Wave(waves, 4900f);
            Place(p.turret, w, new Vector3(-11f, 0f, 4970f), 180f);
            Place(p.turret, w, new Vector3(11f, 0f, 4990f), 180f);
            Interceptors(p, w, 5000f, new Vector2(-5f, 5f), new Vector2(5f, 5f));

            w = Wave(waves, 5230f);
            Place(p.turret, w, new Vector3(-12f, 0f, 5300f), 180f);
            Place(p.turret, w, new Vector3(0f, 0f, 5330f), 180f);
            Place(p.turret, w, new Vector3(12f, 0f, 5360f), 180f);
            Place(p.bombPickup, w, new Vector3(6f, RailHeight + 2f, 5320f));

            w = Wave(waves, 5480f);
            Interceptors(p, w, 5540f, new Vector2(-9f, 2f), new Vector2(0f, 6f), new Vector2(9f, 2f));

            w = Wave(waves, 5760f);
            Place(p.turret, w, new Vector3(-12f, 0f, 5830f), 180f);
            Place(p.turret, w, new Vector3(12f, 0f, 5850f), 180f);
            Place(p.groundVehicle, w, new Vector3(-5f, 0f, 5870f), 180f);
            Place(p.groundVehicle, w, new Vector3(5f, 0f, 5900f), 180f);

            w = Wave(waves, 6000f);
            Interceptors(p, w, 6060f, new Vector2(-8f, -3f), new Vector2(-3f, 3f), new Vector2(3f, 3f), new Vector2(8f, -3f));

            w = Wave(waves, 6200f);
            Place(p.supplyRing, w, new Vector3(0f, RailHeight, 6270f));
            Place(p.bombPickup, w, new Vector3(-7f, RailHeight + 3f, 6300f));

            // El contingut s'activa en temps d'execució quan el raïl s'hi acosta
            foreach (var trigger in waves.GetComponentsInChildren<WaveTrigger>(true))
            {
                trigger.transform.Find("Contents").gameObject.SetActive(false);
            }
        }
        #endregion

        #region UI comuna
        private static Canvas CreateCanvas(string name, int sortOrder = 0)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        private static RectTransform Stretch(Transform parent, string name)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static TextMeshProUGUI Label(Transform parent, string name, string text, float size, Vector2 anchor, Vector2 position, Vector2 box,
            TextAlignmentOptions align = TextAlignmentOptions.Center, TMP_FontAsset font = null, Color? color = null)
        {
            var rt = Rect(parent, name, anchor, position, box);
            var label = rt.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font != null ? font : bodyFont;
            label.text = text;
            label.fontSize = size;
            label.alignment = align;
            label.color = color ?? Color.white;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.Normal;
            return label;
        }

        private static Image Img(Transform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 position, Vector2 size, bool raycast = false)
        {
            var rt = Rect(parent, name, anchor, position, size);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
            return image;
        }

        private static Image Panel(Transform parent, string name, Vector2 size, Color tint)
        {
            return Img(parent, name, UISprite("panel_glass_notches"), tint, new Vector2(0.5f, 0.5f), Vector2.zero, size, raycast: true);
        }

        private static Button MakeButton(Transform parent, string name, string text, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var image = Img(parent, name, UISprite("button_rectangle_depth"), new Color(0.75f, 0.92f, 1f), anchor, position, size, raycast: true);
            var button = image.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.85f, 0.45f);
            colors.pressedColor = new Color(0.8f, 0.6f, 0.3f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            var label = Label(image.transform, "Label", text, 30f, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), size, font: bodyFont,
                color: new Color(0.08f, 0.12f, 0.2f));
            label.fontStyle = FontStyles.Bold;
            return button;
        }

        private static Slider MakeSlider(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color fillColor,
            bool interactable, out Image fillImage)
        {
            var root = Rect(parent, name, anchor, position, size);
            var slider = root.gameObject.AddComponent<Slider>();

            var background = Img(root, "Background", UISprite("bar_square_large"), new Color(0.08f, 0.1f, 0.16f, 0.85f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            StretchRect((RectTransform)background.transform, Vector2.zero);

            var fillArea = Stretch(root, "Fill Area");
            fillArea.offsetMin = new Vector2(4f, 4f);
            fillArea.offsetMax = new Vector2(-4f, -4f);
            fillImage = Img(fillArea, "Fill", UISprite("bar_square_gloss_large"), fillColor, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            StretchRect((RectTransform)fillImage.transform, Vector2.zero);

            slider.fillRect = (RectTransform)fillImage.transform;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.transition = Selectable.Transition.None;

            if (interactable)
            {
                var handleArea = Stretch(root, "Handle Slide Area");
                handleArea.offsetMin = new Vector2(10f, 0f);
                handleArea.offsetMax = new Vector2(-10f, 0f);
                var handle = Img(handleArea, "Handle", UISprite("button_square_depth"), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(26f, 0f), raycast: true);
                var handleRect = (RectTransform)handle.transform;
                handleRect.anchorMin = new Vector2(0f, 0f);
                handleRect.anchorMax = new Vector2(0f, 1f);
                handleRect.sizeDelta = new Vector2(26f, 10f);
                slider.handleRect = handleRect;
                slider.targetGraphic = handle;
                slider.transition = Selectable.Transition.ColorTint;
                background.raycastTarget = true;
            }
            else
            {
                slider.interactable = false;
            }
            return slider;
        }

        private static void StretchRect(RectTransform rt, Vector2 padding)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = padding;
            rt.offsetMax = -padding;
        }

        private static Slider VolumeRow(Transform parent, string label, float y)
        {
            Label(parent, label + "Label", label, 26f, new Vector2(0.5f, 0.5f), new Vector2(-170f, y), new Vector2(260f, 40f),
                TextAlignmentOptions.Left);
            return MakeSlider(parent, label + "Slider", new Vector2(0.5f, 0.5f), new Vector2(110f, y), new Vector2(300f, 30f), UIAccent, true, out _);
        }

        private static void AddStarfield(Vector3 position)
        {
            var root = new GameObject("Starfield");
            root.transform.position = position;
            var stars = Fx(root.transform, "Stars", Vector3.zero, new FxSettings
            {
                material = matStar, colorA = new Color(0.8f, 0.9f, 1.4f), colorB = new Color(1.4f, 1.2f, 0.8f), burst = 0, rate = 40f,
                loop = true, playOnAwake = true, speed = new Vector2(30f, 60f), size = new Vector2(0.15f, 0.4f),
                lifetime = new Vector2(2f, 3f), shape = ParticleSystemShapeType.Box, shrink = false, stretch = true, maxParticles = 300
            });
            var shape = stars.shape;
            shape.scale = new Vector3(80f, 50f, 1f);
            var main = stars.main;
            main.prewarm = true;
            root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        }

        private static Camera MenuCamera(Color background)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.farClipPlane = 300f;
            go.AddComponent<AudioListener>();
            go.transform.position = new Vector3(0f, 0f, -10f);
            return camera;
        }
        #endregion

        #region UI de joc
        private static void BuildGameplayUI(GameObject player, Camera camera)
        {
            var canvas = CreateCanvas("GameplayCanvas");
            Transform root = canvas.transform;
            var topLeft = new Vector2(0f, 1f);
            var topRight = new Vector2(1f, 1f);

            // Escut
            Label(root, "ShieldLabel", "ESCUT", 26f, topLeft, new Vector2(150f, -50f), new Vector2(200f, 40f), TextAlignmentOptions.Left, titleFont, UIAccent);
            var shield = MakeSlider(root, "ShieldBar", topLeft, new Vector2(290f, -90f), new Vector2(460f, 34f), Color.green, false, out Image shieldFill);
            var shieldText = Label(root, "ShieldPercent", "100%", 28f, topLeft, new Vector2(580f, -90f), new Vector2(120f, 40f), TextAlignmentOptions.Left);

            // Vides, bombes i làser
            Label(root, "LivesLabel", "VIDES", 26f, topRight, new Vector2(-260f, -50f), new Vector2(160f, 40f), TextAlignmentOptions.Right, titleFont, UIAccent);
            var lives = Label(root, "LivesText", "x3", 34f, topRight, new Vector2(-110f, -50f), new Vector2(120f, 44f), TextAlignmentOptions.Left);
            Label(root, "BombsLabel", "BOMBES", 26f, topRight, new Vector2(-260f, -95f), new Vector2(160f, 40f), TextAlignmentOptions.Right, titleFont, UIAccent);
            var bombs = Label(root, "BombsText", "x3", 34f, topRight, new Vector2(-110f, -95f), new Vector2(120f, 44f), TextAlignmentOptions.Left);
            var laser = Label(root, "LaserText", "LASER: NIVELL 1", 24f, topRight, new Vector2(-190f, -140f), new Vector2(320f, 40f), TextAlignmentOptions.Right);

            // Barra del boss
            var bossContainer = Rect(root, "BossBar", new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(760f, 90f));
            var bossName = Label(bossContainer, "BossName", "BOSS", 28f, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(760f, 40f),
                TextAlignmentOptions.Center, titleFont, new Color(1f, 0.5f, 0.35f));
            var bossSlider = MakeSlider(bossContainer, "BossHealth", new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(720f, 26f),
                new Color(1f, 0.4f, 0.1f), false, out Image bossFill);

            // Flaix de dany i avís de checkpoint
            var flash = Img(root, "DamageFlash", null, new Color(1f, 0.1f, 0.05f, 0.45f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            StretchRect((RectTransform)flash.transform, Vector2.zero);
            var flashGroup = flash.gameObject.AddComponent<CanvasGroup>();
            flashGroup.blocksRaycasts = false;
            flashGroup.interactable = false;

            var banner = Rect(root, "CheckpointBanner", new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(900f, 90f));
            var bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.blocksRaycasts = false;
            var bannerText = Label(banner, "Text", "CHECKPOINT", 46f, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 90f),
                TextAlignmentOptions.Center, titleFont, new Color(0.5f, 1f, 1f));

            var hud = canvas.gameObject.AddComponent<GameplayHUD>();
            Set(hud, "shieldSlider", shield);
            Set(hud, "shieldFillImage", shieldFill);
            Set(hud, "shieldPercentText", shieldText);
            Set(hud, "livesText", lives);
            Set(hud, "bombsText", bombs);
            Set(hud, "laserLevelText", laser);
            Set(hud, "bossContainer", bossContainer.gameObject);
            Set(hud, "bossNameText", bossName);
            Set(hud, "bossHealthSlider", bossSlider);
            Set(hud, "bossFillImage", bossFill);
            Set(hud, "damageFlashGroup", flashGroup);
            Set(hud, "checkpointBannerGroup", bannerGroup);
            Set(hud, "checkpointBannerText", bannerText);

            // Doble retícula
            var crosshairRoot = Stretch(root, "Crosshair");
            var outer = Img(crosshairRoot, "OuterReticle", UISprite("Crosshairs/crosshair-008"), new Color(0.4f, 1f, 0.5f, 0.9f),
                new Vector2(0f, 0f), Vector2.zero, new Vector2(70f, 70f));
            var inner = Img(crosshairRoot, "InnerReticle", UISprite("Crosshairs/crosshair-001"), new Color(0.4f, 1f, 0.5f, 0.7f),
                new Vector2(0f, 0f), Vector2.zero, new Vector2(44f, 44f));
            var crosshair = crosshairRoot.gameObject.AddComponent<CrosshairController>();
            Set(crosshair, "innerReticle", inner.rectTransform);
            Set(crosshair, "outerReticle", outer.rectTransform);
            Set(crosshair, "shipTransform", player.transform);
            Set(crosshair, "shipController", player.GetComponent<PlayerShipController>());
            Set(crosshair, "mainCamera", camera);

            BuildPauseMenu(root);
            BuildEndGamePanels(root);
        }

        private static void BuildPauseMenu(Transform root)
        {
            var holder = Stretch(root, "PauseMenu");
            var dim = Img(holder, "Panel", null, new Color(0f, 0.02f, 0.06f, 0.7f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, raycast: true);
            StretchRect((RectTransform)dim.transform, Vector2.zero);
            var panel = Panel(dim.transform, "Window", new Vector2(720f, 720f), new Color(0.6f, 0.8f, 1f, 0.95f));

            Label(panel.transform, "Title", "PAUSA", 64f, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(600f, 90f),
                TextAlignmentOptions.Center, titleFont, UIAccent);
            var resume = MakeButton(panel.transform, "ResumeButton", "REPRENDRE", new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(420f, 70f));
            var restart = MakeButton(panel.transform, "RestartButton", "REINICIAR NIVELL", new Vector2(0.5f, 1f), new Vector2(0f, -275f), new Vector2(420f, 70f));
            var menu = MakeButton(panel.transform, "MainMenuButton", "MENÚ PRINCIPAL", new Vector2(0.5f, 1f), new Vector2(0f, -360f), new Vector2(420f, 70f));

            var master = VolumeRow(panel.transform, "General", -110f);
            var music = VolumeRow(panel.transform, "Música", -165f);
            var sfx = VolumeRow(panel.transform, "Efectes", -220f);

            var pause = holder.gameObject.AddComponent<PauseMenuUI>();
            Set(pause, "pausePanel", dim.gameObject);
            Set(pause, "resumeButton", resume);
            Set(pause, "restartButton", restart);
            Set(pause, "mainMenuButton", menu);
            Set(pause, "masterSlider", master);
            Set(pause, "musicSlider", music);
            Set(pause, "sfxSlider", sfx);
            dim.gameObject.SetActive(false);
        }

        private static void BuildEndGamePanels(Transform root)
        {
            var holder = Stretch(root, "EndGame");

            var victory = Img(holder, "VictoryPanel", null, new Color(0f, 0.05f, 0.1f, 0.75f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, raycast: true);
            StretchRect((RectTransform)victory.transform, Vector2.zero);
            var victoryTitle = Label(victory.transform, "Title", "MISSIÓ COMPLETADA!", 72f, new Vector2(0.5f, 0.5f), new Vector2(0f, 200f),
                new Vector2(1400f, 120f), TextAlignmentOptions.Center, titleFont, new Color(1f, 0.85f, 0.35f));
            var playAgain = MakeButton(victory.transform, "PlayAgainButton", "JUGAR DE NOU", new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(440f, 72f));
            var victoryCredits = MakeButton(victory.transform, "CreditsButton", "CRÈDITS", new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(440f, 72f));
            var victoryMenu = MakeButton(victory.transform, "MainMenuButton", "MENÚ PRINCIPAL", new Vector2(0.5f, 0.5f), new Vector2(0f, -160f), new Vector2(440f, 72f));

            var gameOver = Img(holder, "GameOverPanel", null, new Color(0.08f, 0f, 0f, 0.75f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, raycast: true);
            StretchRect((RectTransform)gameOver.transform, Vector2.zero);
            var gameOverTitle = Label(gameOver.transform, "Title", "MISSIÓ FALLIDA", 72f, new Vector2(0.5f, 0.5f), new Vector2(0f, 180f),
                new Vector2(1400f, 120f), TextAlignmentOptions.Center, titleFont, new Color(1f, 0.35f, 0.3f));
            var retry = MakeButton(gameOver.transform, "RetryButton", "TORNAR A COMENÇAR", new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(480f, 72f));
            var gameOverMenu = MakeButton(gameOver.transform, "MainMenuButton", "MENÚ PRINCIPAL", new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), new Vector2(480f, 72f));

            var endGame = holder.gameObject.AddComponent<EndGameUI>();
            Set(endGame, "victoryPanel", victory.gameObject);
            Set(endGame, "victoryTitleText", victoryTitle);
            Set(endGame, "playAgainButton", playAgain);
            Set(endGame, "victoryCreditsButton", victoryCredits);
            Set(endGame, "victoryMainMenuButton", victoryMenu);
            Set(endGame, "gameOverPanel", gameOver.gameObject);
            Set(endGame, "gameOverTitleText", gameOverTitle);
            Set(endGame, "retryButton", retry);
            Set(endGame, "gameOverMainMenuButton", gameOverMenu);
            victory.gameObject.SetActive(false);
            gameOver.gameObject.SetActive(false);
        }
        #endregion

        #region Menú principal i crèdits
        private static void BuildMainMenuScene(PrefabSet p)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(new Vector3(30f, -50f, 0f));
            RenderSettings.fog = false;
            PrefabUtility.InstantiatePrefab(p.managers);
            MenuCamera(new Color(0.03f, 0.05f, 0.11f));
            AddStarfield(new Vector3(0f, 0f, 90f));

            // Nau d'exhibició a la dreta de la pantalla
            var showcase = Model("Player/ArwingShip", null, "ShipShowcase", 3.4f);
            Fx(showcase.transform, "EngineTrail", new Vector3(0f, 0.05f, -1.75f), new FxSettings
            {
                material = matTrace, colorA = new Color(0.5f, 1.2f, 2.6f), burst = 0, rate = 40f, loop = true, playOnAwake = true,
                speed = new Vector2(-6f, -4f), size = new Vector2(0.5f, 0.8f), lifetime = new Vector2(0.15f, 0.25f), radius = 0.15f, worldSpace = false
            });
            showcase.transform.SetPositionAndRotation(new Vector3(4.6f, 0.9f, 3f), Quaternion.Euler(12f, -140f, -18f));
            showcase.transform.localScale = Vector3.one * 1.3f;

            var canvas = CreateCanvas("MenuCanvas");
            Transform root = canvas.transform;
            var title = Label(root, "Title", "NOVA SQUADRON", 120f, new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(1600f, 160f),
                TextAlignmentOptions.Center, titleFont, new Color(1f, 0.82f, 0.3f));
            Label(root, "Subtitle", "Exercici 3D · Videojocs (FIB-UPC) 2026/27", 30f, new Vector2(0.5f, 1f), new Vector2(0f, -270f),
                new Vector2(1400f, 50f), TextAlignmentOptions.Center, bodyFont, UIAccent);

            var left = new Vector2(0f, 0.5f);
            var play = MakeButton(root, "PlayButton", "JUGAR", left, new Vector2(360f, 60f), new Vector2(440f, 78f));
            var options = MakeButton(root, "OptionsButton", "OPCIONS", left, new Vector2(360f, -35f), new Vector2(440f, 78f));
            var credits = MakeButton(root, "CreditsButton", "CRÈDITS", left, new Vector2(360f, -130f), new Vector2(440f, 78f));
            var quit = MakeButton(root, "QuitButton", "SORTIR", left, new Vector2(360f, -225f), new Vector2(440f, 78f));

            Label(root, "Controls",
                "WASD  moure la nau\nRatolí  apuntar\nClic esquerre  làser\nClic dret  bomba\nEspai  barrel roll\nESC  pausa\n0-3  inici / checkpoints / boss",
                24f, new Vector2(1f, 0f), new Vector2(-300f, 190f), new Vector2(520f, 300f), TextAlignmentOptions.Left, bodyFont,
                new Color(0.85f, 0.92f, 1f, 0.9f));

            var optionsDim = Img(root, "OptionsPanel", null, new Color(0f, 0.02f, 0.06f, 0.75f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, raycast: true);
            StretchRect((RectTransform)optionsDim.transform, Vector2.zero);
            var window = Panel(optionsDim.transform, "Window", new Vector2(720f, 460f), new Color(0.6f, 0.8f, 1f, 0.95f));
            Label(window.transform, "Title", "OPCIONS", 56f, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(600f, 80f),
                TextAlignmentOptions.Center, titleFont, UIAccent);
            var master = VolumeRow(window.transform, "General", 40f);
            var music = VolumeRow(window.transform, "Música", -20f);
            var sfx = VolumeRow(window.transform, "Efectes", -80f);
            var close = MakeButton(window.transform, "CloseButton", "TANCAR", new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(320f, 66f));

            var menu = canvas.gameObject.AddComponent<MainMenuUI>();
            Set(menu, "playButton", play);
            Set(menu, "creditsButton", credits);
            Set(menu, "optionsButton", options);
            Set(menu, "quitButton", quit);
            Set(menu, "optionsPanel", optionsDim.gameObject);
            Set(menu, "masterVolumeSlider", master);
            Set(menu, "musicVolumeSlider", music);
            Set(menu, "sfxVolumeSlider", sfx);
            Set(menu, "closeOptionsButton", close);
            Set(menu, "titleTransform", title.rectTransform);

            CreateEventSystem();
            SaveScene(scene, "MainMenu");
        }

        private static void BuildCreditsScene(PrefabSet p)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(new Vector3(30f, -50f, 0f));
            RenderSettings.fog = false;
            PrefabUtility.InstantiatePrefab(p.managers);
            MenuCamera(new Color(0.02f, 0.03f, 0.08f));
            AddStarfield(new Vector3(0f, 0f, 90f));

            var canvas = CreateCanvas("CreditsCanvas");
            Transform root = canvas.transform;

            var viewport = Stretch(root, "Viewport");
            viewport.offsetMin = new Vector2(0f, 140f);
            viewport.offsetMax = new Vector2(0f, -40f);
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = Rect(viewport, "Content", new Vector2(0.5f, 0f), new Vector2(0f, -700f), new Vector2(1400f, 1300f));
            content.pivot = new Vector2(0.5f, 0.5f);
            var text = Label(content, "CreditsText", CreditsText(), 30f, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 1300f),
                TextAlignmentOptions.Top, bodyFont, new Color(0.9f, 0.95f, 1f));
            text.lineSpacing = 12f;

            var back = MakeButton(root, "BackButton", "TORNAR AL MENÚ", new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(460f, 72f));
            Label(root, "Hint", "Espai / clic: accelerar   ·   ESC: tornar", 22f, new Vector2(1f, 0f), new Vector2(-260f, 40f), new Vector2(480f, 40f),
                TextAlignmentOptions.Right, bodyFont, new Color(1f, 1f, 1f, 0.6f));

            var credits = canvas.gameObject.AddComponent<CreditsUI>();
            Set(credits, "scrollContent", content);
            Set(credits, "backToMenuButton", back);
            Set(credits, "scrollSpeed", 70f);
            Set(credits, "resetPositionThreshold", 1650f);

            CreateEventSystem();
            SaveScene(scene, "Credits");
        }

        private static string CreditsText()
        {
            return
                "<size=72><color=#FFD24D>NOVA SQUADRON</color></size>\n" +
                "Exercici 3D - Videojocs (VJ)\nFacultat d'Informàtica de Barcelona (UPC) · Curs 2026/27\n\n" +
                "<color=#73F2FF>DESENVOLUPAMENT</color>\nHector Gutierrez\nJan Diez de los Rios\n\n" +
                "<color=#73F2FF>INSPIRAT EN</color>\nEls rail shooters clàssics dels anys 90\n\n" +
                "<color=#73F2FF>MODELS 3D, PARTÍCULES, UI I EFECTES DE SO</color>\nKenney (kenney.nl) - llicència CC0\n\n" +
                "<color=#73F2FF>TEXTURES DE TERRENY I ROCA</color>\nambientCG (ambientcg.com) - llicència CC0\n\n" +
                "<color=#73F2FF>MÚSICA</color>\n\"Space Fighter Loop\", \"Retro Future Clean\", \"Volatile Reaction\"\n" +
                "Kevin MacLeod (incompetech.com) - llicència CC BY 4.0\n\n" +
                "<color=#73F2FF>TIPOGRAFIES</color>\nAudiowide i Orbitron - SIL Open Font License\n\n" +
                "<color=#73F2FF>MOTOR</color>\nUnity 6 · Universal Render Pipeline\n\n" +
                "Gràcies per jugar!";
        }
        #endregion
    }
}
