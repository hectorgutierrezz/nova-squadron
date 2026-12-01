using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Starfox.EditorTools
{
    public static partial class SceneBuilder
    {
        private const string ProjectRoot = "Assets/_Project";
        private const string ModelsDir = ProjectRoot + "/Prefabs/Models";
        private const string PrefabDir = ProjectRoot + "/Prefabs";
        private const string GeneratedDir = ProjectRoot + "/Materials/Generated";
        private const string AudioDir = ProjectRoot + "/Audio";

        private static readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();

        #region Camps serialitzats
        private static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[SceneBuilder] El camp '{field}' no existeix a {target.GetType().Name}.");
                return;
            }
            AssignProperty(prop, value);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignProperty(SerializedProperty prop, object value)
        {
            switch (value)
            {
                case null:
                    prop.objectReferenceValue = null;
                    break;
                case Object obj:
                    prop.objectReferenceValue = obj;
                    break;
                case float f:
                    prop.floatValue = f;
                    break;
                case int i:
                    prop.intValue = i;
                    break;
                case bool b:
                    prop.boolValue = b;
                    break;
                case string s:
                    prop.stringValue = s;
                    break;
                case Color c:
                    prop.colorValue = c;
                    break;
                case Vector3 v:
                    prop.vector3Value = v;
                    break;
                case System.Collections.IList list:
                    prop.arraySize = list.Count;
                    for (int i = 0; i < list.Count; i++)
                    {
                        AssignProperty(prop.GetArrayElementAtIndex(i), list[i]);
                    }
                    break;
                default:
                    Debug.LogError($"[SceneBuilder] Tipus no suportat per a '{prop.name}': {value.GetType().Name}");
                    break;
            }
        }
        #endregion

        #region Assets
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) Debug.LogError($"[SceneBuilder] No s'ha trobat l'asset: {path}");
            return asset;
        }

        private static AudioClip Sfx(string name) => Load<AudioClip>($"{AudioDir}/SFX/{name}.ogg");
        private static AudioClip Music(string name) => Load<AudioClip>($"{AudioDir}/Music/{name}.mp3");
        private static Sprite UISprite(string name) => Load<Sprite>($"{ProjectRoot}/UI/{name}.png");
        private static Texture2D ParticleTexture(string name) => Load<Texture2D>($"{ProjectRoot}/VFX/Particles/{name}.png");

        private static void ConfigureTextureImporters()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ProjectRoot + "/Materials/Textures" }))
            {
                var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                if (importer == null || !importer.assetPath.EndsWith("_Normal.jpg") || importer.textureType == TextureImporterType.NormalMap) continue;
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }

            // Els models són estàtics: sense Animator a cada instància
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { ModelsDir }))
            {
                var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as ModelImporter;
                if (importer == null || importer.animationType == ModelImporterAnimationType.None) continue;
                importer.animationType = ModelImporterAnimationType.None;
                importer.importAnimation = false;
                importer.SaveAndReimport();
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ProjectRoot + "/UI" }))
            {
                // La carpeta UI també conté fonts, que no tenen TextureImporter
                var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                if (importer == null || importer.textureType == TextureImporterType.Sprite) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                string file = Path.GetFileName(importer.assetPath);
                if (file.StartsWith("panel_") || file.StartsWith("button_")) importer.spriteBorder = new Vector4(14f, 14f, 14f, 14f);
                else if (file.StartsWith("bar_")) importer.spriteBorder = new Vector4(6f, 6f, 6f, 6f);
                importer.SaveAndReimport();
            }

            // Les textures de partícules són blanc sobre negre: l'alfa surt de la luminància
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ProjectRoot + "/VFX/Particles" }))
            {
                var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                if (importer == null || importer.alphaSource == TextureImporterAlphaSource.FromGrayScale) continue;
                importer.alphaSource = TextureImporterAlphaSource.FromGrayScale;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 256;
                importer.SaveAndReimport();
            }
        }
        #endregion

        #region Materials
        private static Material SaveMaterial(string name, Material mat)
        {
            string path = $"{GeneratedDir}/{name}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.shader = mat.shader;
                existing.CopyPropertiesFromMaterial(mat);
                existing.shaderKeywords = mat.shaderKeywords;
                existing.renderQueue = mat.renderQueue;
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mat);
                mat = existing;
            }
            else
            {
                AssetDatabase.CreateAsset(mat, path);
            }
            materialCache[name] = mat;
            return mat;
        }

        private static Material LitMaterial(string name, Color color, float smoothness = 0.3f, Texture2D texture = null, Vector2? tiling = null)
        {
            if (materialCache.TryGetValue(name, out var cached)) return cached;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            if (texture != null)
            {
                mat.SetTexture("_BaseMap", texture);
                if (tiling.HasValue) mat.SetTextureScale("_BaseMap", tiling.Value);
            }
            mat.enableInstancing = true;
            return SaveMaterial(name, mat);
        }

        private static Material GlowMaterial(string name, Color color, bool transparent = false)
        {
            if (materialCache.TryGetValue(name, out var cached)) return cached;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.SetColor("_BaseColor", color);
            if (transparent) MakeTransparent(mat, additive: false);
            return SaveMaterial(name, mat);
        }

        private static Material ParticleMaterial(string name, Texture2D texture, bool additive)
        {
            if (materialCache.TryGetValue(name, out var cached)) return cached;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            mat.SetTexture("_BaseMap", texture);
            mat.SetColor("_BaseColor", Color.white);
            MakeTransparent(mat, additive);
            return SaveMaterial(name, mat);
        }

        private static void MakeTransparent(Material mat, bool additive)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }

        private static Mesh CreateTorusMesh()
        {
            string path = $"{GeneratedDir}/Torus.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            const int ringSegments = 24;
            const int tubeSegments = 8;
            const float ringRadius = 1f;
            const float tubeRadius = 0.18f;

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();

            for (int i = 0; i <= ringSegments; i++)
            {
                float u = (float)i / ringSegments * Mathf.PI * 2f;
                Vector3 ringCenter = new Vector3(Mathf.Cos(u), Mathf.Sin(u), 0f) * ringRadius;
                for (int j = 0; j <= tubeSegments; j++)
                {
                    float v = (float)j / tubeSegments * Mathf.PI * 2f;
                    Vector3 normal = ringCenter.normalized * Mathf.Cos(v) + Vector3.forward * Mathf.Sin(v);
                    vertices.Add(ringCenter + normal * tubeRadius);
                    normals.Add(normal);
                }
            }

            int stride = tubeSegments + 1;
            for (int i = 0; i < ringSegments; i++)
            {
                for (int j = 0; j < tubeSegments; j++)
                {
                    int a = i * stride + j;
                    int b = a + stride;
                    triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
                    triangles.Add(a + 1); triangles.Add(b); triangles.Add(b + 1);
                }
            }

            var mesh = new Mesh { name = "Torus" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        #endregion

        #region Jerarquies i models
        private static GameObject Child(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        private static GameObject Primitive(PrimitiveType type, Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject Model(string modelPath, Transform parent, string name, float targetSize, bool groundAligned = false)
        {
            var source = Load<GameObject>($"{ModelsDir}/{modelPath}.fbx");
            var container = new GameObject(name);
            container.transform.SetParent(parent, false);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
            model.transform.SetParent(container.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            Bounds b = LocalBounds(model, container.transform);
            float maxSize = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            float scale = maxSize > 0.0001f ? targetSize / maxSize : 1f;
            model.transform.localScale = Vector3.one * scale;

            Vector3 offset = -b.center * scale;
            if (groundAligned) offset.y = -b.min.y * scale;
            model.transform.localPosition = offset;
            return container;
        }

        private static Bounds LocalBounds(GameObject root, Transform space)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            bool hasBounds = false;
            Bounds result = new Bounds();
            foreach (var r in renderers)
            {
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                Bounds wb = r.bounds;
                Vector3 min = wb.min, max = wb.max;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = new Vector3(i % 2 == 0 ? min.x : max.x, (i / 2) % 2 == 0 ? min.y : max.y, i < 4 ? min.z : max.z);
                    Vector3 local = space.InverseTransformPoint(corner);
                    if (!hasBounds) { result = new Bounds(local, Vector3.zero); hasBounds = true; }
                    else result.Encapsulate(local);
                }
            }
            return result;
        }

        private static BoxCollider FitBoxCollider(GameObject go, bool isTrigger, float shrink = 1f)
        {
            Bounds b = LocalBounds(go, go.transform);
            var box = go.AddComponent<BoxCollider>();
            box.center = b.center;
            box.size = b.size * shrink;
            box.isTrigger = isTrigger;
            return box;
        }

        private static void AddKinematicBody(GameObject go)
        {
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.None;
        }

        private static AudioSource AddAudio(GameObject go, float spatialBlend, float volume = 1f)
        {
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = spatialBlend;
            src.volume = volume;
            src.minDistance = 8f;
            src.maxDistance = 220f;
            src.rolloffMode = AudioRolloffMode.Linear;
            return src;
        }

        private static GameObject SavePrefab(GameObject go, string name)
        {
            string path = $"{PrefabDir}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }
        #endregion

        #region Partícules
        private class FxSettings
        {
            public Material material;
            public Color colorA = Color.white;
            public Color colorB = Color.white;
            public Vector2 lifetime = new Vector2(0.3f, 0.6f);
            public Vector2 speed = new Vector2(4f, 10f);
            public Vector2 size = new Vector2(0.3f, 0.8f);
            public int burst = 20;
            public float rate = 0f;
            public bool loop = false;
            public float duration = 0.5f;
            public float radius = 0.2f;
            public ParticleSystemShapeType shape = ParticleSystemShapeType.Sphere;
            public float coneAngle = 20f;
            public bool worldSpace = true;
            public bool shrink = true;
            public bool stretch = false;
            public float gravity = 0f;
            public bool playOnAwake = false;
            public int maxParticles = 200;
        }

        private static ParticleSystem Fx(Transform parent, string name, Vector3 localPos, FxSettings s)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = s.duration;
            main.loop = s.loop;
            main.playOnAwake = s.playOnAwake;
            main.startLifetime = new ParticleSystem.MinMaxCurve(s.lifetime.x, s.lifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(s.speed.x, s.speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(s.size.x, s.size.y);
            main.startColor = new ParticleSystem.MinMaxGradient(s.colorA, s.colorB);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = s.worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.gravityModifier = s.gravity;
            main.maxParticles = s.maxParticles;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            var emission = ps.emission;
            emission.rateOverTime = s.rate;
            emission.SetBursts(s.burst > 0
                ? new[] { new ParticleSystem.Burst(0f, (short)s.burst) }
                : new ParticleSystem.Burst[0]);

            var shape = ps.shape;
            shape.shapeType = s.shape;
            shape.radius = s.radius;
            shape.angle = s.coneAngle;

            if (s.shrink)
            {
                var sizeOverLifetime = ps.sizeOverLifetime;
                sizeOverLifetime.enabled = true;
                sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            }

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = gradient;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = s.material;
            renderer.renderMode = s.stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (s.stretch)
            {
                renderer.velocityScale = 0.08f;
                renderer.lengthScale = 1.5f;
            }
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }
        #endregion
    }
}
