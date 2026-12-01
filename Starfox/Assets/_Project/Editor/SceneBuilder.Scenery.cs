using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Starfox.Level;

namespace Starfox.EditorTools
{
    public static partial class SceneBuilder
    {
        private const string SceneryPrefabDir = PrefabDir + "/Scenery";
        private const string TexturesDir = ProjectRoot + "/Materials/Textures";

        private class SceneryKit
        {
            public GameObject[] skyscrapers, midBuildings, farBuildings, trees, pines, rocks, tallRocks;
            public GameObject skyscraperObstacle;
            public Material grass, road, canyonFloor, baseFloor, cliff;
        }

        #region Materials amb textura
        private static Material TexturedMaterial(string name, string texture, Color tint, Vector2 tiling, float smoothness = 0.1f)
        {
            if (materialCache.TryGetValue(name, out var cached)) return cached;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetTexture("_BaseMap", Load<Texture2D>($"{TexturesDir}/{texture}_Color.jpg"));
            mat.SetColor("_BaseColor", tint);
            mat.SetTextureScale("_BaseMap", tiling);
            mat.SetTexture("_BumpMap", Load<Texture2D>($"{TexturesDir}/{texture}_Normal.jpg"));
            mat.SetFloat("_BumpScale", 1f);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Smoothness", smoothness);
            return SaveMaterial(name, mat);
        }

        private static Material CreateSkyMaterial()
        {
            if (materialCache.TryGetValue("M_Sky", out var cached)) return cached;
            var mat = new Material(Shader.Find("Skybox/Procedural"));
            mat.SetFloat("_SunSize", 0.035f);
            mat.SetFloat("_AtmosphereThickness", 0.75f);
            mat.SetColor("_SkyTint", new Color(0.42f, 0.58f, 0.9f));
            mat.SetColor("_GroundColor", new Color(0.5f, 0.55f, 0.45f));
            mat.SetFloat("_Exposure", 1.25f);
            return SaveMaterial("M_Sky", mat);
        }
        #endregion

        #region Prefabs de decorat
        private static Dictionary<string, Material> NatureMaterials()
        {
            return new Dictionary<string, Material>
            {
                { "leafsGreen", LitMaterial("M_Nature_Leaves", new Color(0.3f, 0.58f, 0.22f), 0.15f) },
                { "leafsDark", LitMaterial("M_Nature_LeavesDark", new Color(0.17f, 0.42f, 0.2f), 0.15f) },
                { "woodBark", LitMaterial("M_Nature_Bark", new Color(0.42f, 0.29f, 0.17f), 0.1f) },
                { "woodBarkDark", LitMaterial("M_Nature_BarkDark", new Color(0.32f, 0.22f, 0.14f), 0.1f) },
                { "dirt", LitMaterial("M_Nature_Rock", new Color(0.56f, 0.5f, 0.44f), 0.1f) },
                { "_defaultMat", LitMaterial("M_Nature_RockDark", new Color(0.42f, 0.39f, 0.36f), 0.1f) },
                { "grass", LitMaterial("M_Nature_GrassTop", new Color(0.36f, 0.58f, 0.24f), 0.1f) },
            };
        }

        private static GameObject BuildDecoration(string modelPath, Dictionary<string, Material> remap = null)
        {
            string name = "Deco_" + System.IO.Path.GetFileName(modelPath);
            var root = new GameObject(name);
            // Mida normalitzada a 1: l'escala de cada instància és directament la mida en metres
            Model(modelPath, root.transform, "Model", 1f, groundAligned: true);

            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                if (remap == null) continue;
                var mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && remap.TryGetValue(mats[i].name, out var replacement)) mats[i] = replacement;
                }
                renderer.sharedMaterials = mats;
            }
            foreach (var t in root.GetComponentsInChildren<Transform>())
            {
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            }

            string path = $"{SceneryPrefabDir}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject[] Decorations(string folder, Dictionary<string, Material> remap, params string[] models)
        {
            var result = new GameObject[models.Length];
            for (int i = 0; i < models.Length; i++) result[i] = BuildDecoration($"{folder}/{models[i]}", remap);
            return result;
        }

        private static SceneryKit BuildSceneryKit()
        {
            EnsureFolder(SceneryPrefabDir);
            var nature = NatureMaterials();
            var kit = new SceneryKit
            {
                skyscrapers = Decorations("City", null, "building-skyscraper-a", "building-skyscraper-b", "building-skyscraper-c",
                    "building-skyscraper-d", "building-skyscraper-e", "building-m"),
                midBuildings = Decorations("City", null, "building-a", "building-c", "building-e", "building-g", "building-i", "building-k"),
                farBuildings = Decorations("City", null, "low-detail-building-a", "low-detail-building-c", "low-detail-building-e",
                    "low-detail-building-g", "low-detail-building-wide-a", "low-detail-building-wide-b"),
                trees = Decorations("Nature", nature, "tree_default", "tree_oak", "tree_fat", "tree_tall", "tree_cone", "plant_bushLarge"),
                pines = Decorations("Nature", nature, "tree_pineDefaultA", "tree_pineRoundA", "tree_pineTallA"),
                rocks = Decorations("Nature", nature, "rock_largeA", "rock_largeB", "rock_largeC", "cliff_block_rock"),
                tallRocks = Decorations("Nature", nature, "rock_tallA", "rock_tallB", "rock_tallC", "rock_tallD", "cliff_large_rock"),

                grass = TexturedMaterial("M_Ground_Grass", "Grass004", new Color(0.85f, 0.95f, 0.8f), new Vector2(50f, 330f)),
                road = TexturedMaterial("M_Ground_Road", "Asphalt026B", new Color(0.8f, 0.8f, 0.82f), new Vector2(4f, 330f), 0.2f),
                canyonFloor = TexturedMaterial("M_Ground_Canyon", "Ground037", new Color(0.95f, 0.8f, 0.62f), new Vector2(50f, 300f)),
                baseFloor = TexturedMaterial("M_Ground_Base", "Asphalt026B", new Color(1.1f, 1.08f, 1.02f), new Vector2(50f, 270f), 0.15f),
                cliff = TexturedMaterial("M_Cliff", "Rock030", new Color(1f, 0.86f, 0.72f), new Vector2(3f, 3f)),
            };

            // Gratacel dins del corredor: és un obstacle i necessita collider i BuildingObstacle
            var root = new GameObject("Building_Skyscraper");
            root.tag = "Building";
            Model("City/building-skyscraper-b", root.transform, "Model", 34f, groundAligned: true);
            FitBoxCollider(root, false);
            var building = root.AddComponent<BuildingObstacle>();
            Set(building, "collisionSFX", Sfx("impactMetal_003"));
            Set(building, "collisionSparksVFX", Fx(root.transform, "ImpactSparks", Vector3.zero, new FxSettings
            {
                material = matSpark, colorA = new Color(2.4f, 1.8f, 0.9f), burst = 30, speed = new Vector2(6f, 16f),
                size = new Vector2(0.3f, 0.6f), lifetime = new Vector2(0.2f, 0.5f), gravity = 1f, stretch = true
            }));
            kit.skyscraperObstacle = SavePrefab(root, "Building_Skyscraper");

            AssetDatabase.SaveAssets();
            return kit;
        }
        #endregion

        #region Col·locació
        private static T Pick<T>(T[] items) => items[rng.Next(items.Length)];

        private static void Deco(GameObject prefab, Transform parent, float x, float z, float size)
        {
            Place(prefab, parent, new Vector3(x, 0f, z), rng.Next(4) * 90f + Range(-6f, 6f), Vector3.one * size);
        }

        private static void GroundStrip(Transform parent, string name, Material mat, float x, float width, float zStart, float zEnd, float y = 0f)
        {
            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = name;
            plane.tag = "Environment";
            plane.transform.SetParent(parent, false);
            plane.transform.position = new Vector3(x, y, (zStart + zEnd) * 0.5f);
            plane.transform.localScale = new Vector3(width / 10f, 1f, (zEnd - zStart) / 10f);
            plane.GetComponent<Renderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(plane, StaticEditorFlags.BatchingStatic);
        }

        private static void BuildGround(SceneryKit kit, Transform level)
        {
            var ground = new GameObject("Ground").transform;
            ground.SetParent(level, false);
            GroundStrip(ground, "Ground_City", kit.grass, 0f, 700f, -150f, 2420f);
            GroundStrip(ground, "Road_City", kit.road, 0f, 34f, -150f, 2420f, 0.03f);
            GroundStrip(ground, "Ground_Canyon", kit.canyonFloor, 0f, 700f, 2420f, 4780f);
            GroundStrip(ground, "Ground_Base", kit.baseFloor, 0f, 700f, 4780f, 7000f);
        }

        private static void BuildScenery(PrefabSet p, SceneryKit kit, Transform level)
        {
            BuildGround(kit, level);
            var scenery = new GameObject("Scenery").transform;
            scenery.SetParent(level, false);

            // Tram 1: avinguda amb arbres i tres files d'edificis a cada costat
            var city = new GameObject("City").transform;
            city.SetParent(scenery, false);
            for (float z = -120f; z < 2420f; z += 24f)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    Deco(Pick(kit.trees), city, side * Range(19f, 21f), z + 12f, Range(7f, 10f));
                    if (rng.NextDouble() < 0.45) Deco(Pick(kit.skyscrapers), city, side * Range(30f, 36f), z, Range(40f, 70f));
                    else Deco(Pick(kit.midBuildings), city, side * Range(28f, 33f), z, Range(16f, 28f));
                    Deco(Pick(kit.skyscrapers), city, side * Range(52f, 75f), z + Range(-6f, 6f), Range(55f, 95f));
                    Deco(Pick(kit.farBuildings), city, side * Range(95f, 150f), z + Range(-8f, 8f), Range(45f, 110f));
                }
            }

            // Transició ciutat-canó: bosquet
            for (float z = 2280f; z < 2560f; z += 14f)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    Deco(Pick(kit.pines), scenery, side * Range(20f, 60f), z, Range(10f, 16f));
                }
            }

            // Tram 2: parets de roca texturitzades amb roques a peu de paret
            var canyon = new GameObject("Canyon").transform;
            canyon.SetParent(scenery, false);
            for (float z = 2440f; z < 4800f; z += 28f)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    float height = Range(32f, 58f);
                    var wall = Primitive(PrimitiveType.Cube, canyon, "CliffWall",
                        new Vector3(side * Range(40f, 46f), height * 0.5f - 2f, z), new Vector3(26f, height, 34f), kit.cliff);
                    wall.transform.rotation = Quaternion.Euler(0f, Range(-12f, 12f), side * Range(2f, 8f));
                    GameObjectUtility.SetStaticEditorFlags(wall, StaticEditorFlags.BatchingStatic);

                    Deco(Pick(kit.rocks), canyon, side * Range(23f, 30f), z + Range(-8f, 8f), Range(8f, 14f));
                    Deco(Pick(kit.tallRocks), canyon, side * Range(60f, 90f), z + Range(-10f, 10f), Range(45f, 75f));
                }
            }

            // Tram 3: base militar amb hangars, búnquers i pins al perímetre
            var militaryBase = new GameObject("Base").transform;
            militaryBase.SetParent(scenery, false);
            for (float z = 4760f; z < BossArenaZ + 400f; z += 36f)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    var hangar = rng.NextDouble() < 0.65
                        ? Place(p.hangar, militaryBase, new Vector3(side * Range(30f, 48f), 0f, z), side > 0 ? -90f : 90f, Vector3.one * Range(7f, 10f))
                        : Place(p.block, militaryBase, new Vector3(side * Range(28f, 40f), 0f, z), 0f, new Vector3(Range(10f, 16f), Range(6f, 12f), Range(10f, 18f)));
                    GameObjectUtility.SetStaticEditorFlags(hangar, StaticEditorFlags.BatchingStatic);
                    Deco(Pick(kit.pines), militaryBase, side * Range(62f, 75f), z, Range(12f, 18f));
                    Deco(Pick(kit.pines), militaryBase, side * Range(80f, 110f), z + 18f, Range(12f, 20f));
                }
            }

            // Muntanyes a l'horitzó durant tot el recorregut (la boira les deixa en silueta)
            var mountains = new GameObject("Mountains").transform;
            mountains.SetParent(scenery, false);
            for (float z = -100f; z < BossArenaZ + 500f; z += 55f)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    Deco(Pick(kit.tallRocks), mountains, side * Range(170f, 260f), z + Range(-20f, 20f), Range(90f, 170f));
                }
            }
            Deco(Pick(kit.tallRocks), mountains, -60f, BossArenaZ + 330f, 160f);
            Deco(Pick(kit.tallRocks), mountains, 80f, BossArenaZ + 360f, 190f);
        }
        #endregion
    }
}
