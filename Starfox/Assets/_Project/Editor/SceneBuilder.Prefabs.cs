using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Starfox.Core;
using Starfox.Enemies;
using Starfox.Level;
using Starfox.Player;

namespace Starfox.EditorTools
{
    public static partial class SceneBuilder
    {
        private class PrefabSet
        {
            public GameObject managers;
            public GameObject player;
            public GameObject playerLaser, playerBomb, enemyLaser;
            public GameObject laserImpactVFX, explosionVFX, bigExplosionVFX;
            public GameObject supplyRing, laserUpgrade, bombPickup;
            public GameObject interceptor, groundVehicle, turret;
            public GameObject asteroid, laserGate;
            public GameObject tower, block, hangar, arch;
            public GameObject bossMissile, boss;
            public GameObject checkpointGate;
        }

        // Materials compartits
        private static Material matSpark, matFlame, matSmoke, matFlare, matCircle, matTrace, matStar;
        private static Material matPlayerLaser, matEnemyLaser, matBomb, matRing, matShield, matGateBeam, matFin, matMissile, matCheckpoint;

        private static void CreateMaterials()
        {
            matSpark = ParticleMaterial("FX_Spark", ParticleTexture("spark_01"), true);
            matFlame = ParticleMaterial("FX_Flame", ParticleTexture("flame_01"), true);
            matSmoke = ParticleMaterial("FX_Smoke", ParticleTexture("smoke_01"), false);
            matFlare = ParticleMaterial("FX_Flare", ParticleTexture("flare_01"), true);
            matCircle = ParticleMaterial("FX_Circle", ParticleTexture("circle_05"), true);
            matTrace = ParticleMaterial("FX_Trace", ParticleTexture("trace_01"), true);
            matStar = ParticleMaterial("FX_Star", ParticleTexture("star_06"), true);

            matPlayerLaser = GlowMaterial("M_LaserPlayer", new Color(0.4f, 2.6f, 0.7f));
            matEnemyLaser = GlowMaterial("M_LaserEnemy", new Color(2.8f, 0.35f, 0.2f));
            matBomb = GlowMaterial("M_Bomb", new Color(2.6f, 1.3f, 0.25f));
            matRing = GlowMaterial("M_SupplyRing", new Color(2.2f, 1.7f, 0.4f));
            matShield = GlowMaterial("M_BossShield", new Color(0.3f, 0.8f, 1.6f, 0.28f), transparent: true);
            matGateBeam = GlowMaterial("M_LaserGateBeam", new Color(3f, 0.25f, 0.35f, 0.75f), transparent: true);
            matCheckpoint = GlowMaterial("M_CheckpointGate", new Color(0.4f, 1.5f, 2.4f));
            matFin = LitMaterial("M_WingFin", new Color(0.15f, 0.35f, 0.9f), 0.6f);
            matMissile = LitMaterial("M_Missile", new Color(0.55f, 0.12f, 0.1f), 0.5f);
        }

        private static PrefabSet BuildPrefabs()
        {
            CreateMaterials();
            var set = new PrefabSet();

            set.laserImpactVFX = BuildLaserImpactVFX();
            set.explosionVFX = BuildExplosionVFX("VFX_Explosion", "BombExplosionVFX", 1f);
            set.bigExplosionVFX = BuildExplosionVFX("VFX_BossExplosion", null, 3f);

            set.playerLaser = BuildProjectile<PlayerLaserProjectile>("PlayerLaser", matPlayerLaser);
            set.enemyLaser = BuildProjectile<EnemyLaserProjectile>("EnemyLaser", matEnemyLaser);
            set.playerBomb = BuildBomb();

            set.supplyRing = BuildSupplyRing();
            set.laserUpgrade = BuildPickup<LaserUpgrade>("Pickup_LaserUpgrade", "Pickup_LaserUpgrade", 2.2f, new Color(0.3f, 1.8f, 1.6f));
            set.bombPickup = BuildPickup<BombPickup>("Pickup_Bomb", "Pickup_Bomb", 2.2f, new Color(2.2f, 1.1f, 0.2f));

            var drops = new Object[] { set.supplyRing, set.supplyRing, set.bombPickup, set.laserUpgrade };
            set.interceptor = BuildInterceptor(drops);
            set.groundVehicle = BuildGroundVehicle(drops);
            set.turret = BuildTurret(drops);

            set.asteroid = BuildAsteroid();
            set.laserGate = BuildLaserGate();

            set.tower = BuildBuilding("Building_Tower", "Environment/Prop_BuildingTower", 2f);
            set.block = BuildBuilding("Building_Block", "Environment/Prop_Corridor", 1f);
            set.hangar = BuildBuilding("Building_Hangar", "Environment/Prop_HangarLarge", 3f);
            set.arch = BuildBuilding("Building_Arch", "Environment/Prop_ArchPillars", 1f);
            set.checkpointGate = BuildCheckpointGate();

            set.bossMissile = BuildBossMissile();
            set.boss = BuildBoss(set.bossMissile, set.bigExplosionVFX);
            set.player = BuildPlayer();
            set.managers = BuildManagers();

            AssetDatabase.SaveAssets();
            return set;
        }

        #region Efectes visuals
        private static GameObject BuildLaserImpactVFX()
        {
            var root = new GameObject("VFX_LaserImpact");
            var sparks = Fx(root.transform, "Sparks", Vector3.zero, new FxSettings
            {
                material = matSpark, colorA = new Color(1.6f, 1.6f, 0.8f), colorB = new Color(1.2f, 2f, 1f),
                burst = 12, speed = new Vector2(6f, 14f), size = new Vector2(0.2f, 0.45f), lifetime = new Vector2(0.15f, 0.35f),
                shape = ParticleSystemShapeType.Cone, coneAngle = 45f, stretch = true
            });
            Fx(sparks.transform, "Flash", Vector3.zero, new FxSettings
            {
                material = matFlare, colorA = new Color(1.5f, 1.5f, 1.2f), burst = 1, speed = Vector2.zero,
                size = new Vector2(1.6f, 2f), lifetime = new Vector2(0.08f, 0.1f)
            });
            CopyParticleSystem(sparks, root);
            Set(root.AddComponent<PooledAutoReturn>(), "poolKey", "LaserImpactVFX");
            return SavePrefab(root, "VFX_LaserImpact");
        }

        private static GameObject BuildExplosionVFX(string name, string poolKey, float scale)
        {
            var root = new GameObject(name);
            var fire = Fx(root.transform, "Fire", Vector3.zero, new FxSettings
            {
                material = matFlame, colorA = new Color(2.4f, 1.2f, 0.3f), colorB = new Color(2f, 0.6f, 0.15f),
                burst = 18, speed = new Vector2(2f, 8f) * scale, size = new Vector2(1.5f, 3.5f) * scale,
                lifetime = new Vector2(0.4f, 0.8f), radius = 0.6f * scale, maxParticles = 60
            });
            Fx(fire.transform, "Smoke", Vector3.zero, new FxSettings
            {
                material = matSmoke, colorA = new Color(0.25f, 0.22f, 0.2f, 0.7f), colorB = new Color(0.4f, 0.38f, 0.35f, 0.5f),
                burst = 10, speed = new Vector2(1f, 4f) * scale, size = new Vector2(2.5f, 4.5f) * scale,
                lifetime = new Vector2(0.9f, 1.4f), radius = 0.8f * scale, shrink = false, maxParticles = 30
            });
            Fx(fire.transform, "Debris", Vector3.zero, new FxSettings
            {
                material = matSpark, colorA = new Color(2.5f, 1.6f, 0.6f), burst = 24, speed = new Vector2(10f, 22f) * scale,
                size = new Vector2(0.3f, 0.6f) * scale, lifetime = new Vector2(0.4f, 0.9f), gravity = 1.2f, stretch = true, maxParticles = 40
            });
            Fx(fire.transform, "Shockwave", Vector3.zero, new FxSettings
            {
                material = matCircle, colorA = new Color(2f, 1.4f, 0.8f, 0.8f), burst = 1, speed = Vector2.zero,
                size = new Vector2(7f, 8f) * scale, lifetime = new Vector2(0.25f, 0.3f), shrink = false
            });
            var shockwave = fire.transform.Find("Shockwave").GetComponent<ParticleSystem>();
            var sol = shockwave.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.2f, 1f, 1f));

            CopyParticleSystem(fire, root);
            if (!string.IsNullOrEmpty(poolKey))
            {
                Set(root.AddComponent<PooledAutoReturn>(), "poolKey", poolKey);
            }
            return SavePrefab(root, name);
        }

        private static void CopyParticleSystem(ParticleSystem source, GameObject root)
        {
            var target = root.AddComponent<ParticleSystem>();
            target.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            EditorUtility.CopySerialized(source, target);
            EditorUtility.CopySerialized(source.GetComponent<ParticleSystemRenderer>(), root.GetComponent<ParticleSystemRenderer>());
            var children = new List<Transform>();
            foreach (Transform c in source.transform) children.Add(c);
            foreach (var c in children) c.SetParent(root.transform, false);
            Object.DestroyImmediate(source.gameObject);
        }
        #endregion

        #region Projectils
        private static GameObject BuildProjectile<T>(string name, Material mat) where T : Component
        {
            var root = new GameObject(name);
            Primitive(PrimitiveType.Cube, root.transform, "Bolt", Vector3.zero, new Vector3(0.18f, 0.18f, 2.6f), mat);
            Primitive(PrimitiveType.Cube, root.transform, "Core", Vector3.zero, new Vector3(0.32f, 0.32f, 1.2f), mat);
            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(0.6f, 0.6f, 2.6f);
            box.isTrigger = true;
            AddKinematicBody(root);
            root.AddComponent<T>();
            return SavePrefab(root, name);
        }

        private static GameObject BuildBomb()
        {
            var root = new GameObject("PlayerBomb");
            Primitive(PrimitiveType.Sphere, root.transform, "Core", Vector3.zero, Vector3.one * 0.8f, matBomb);
            Fx(root.transform, "Trail", Vector3.zero, new FxSettings
            {
                material = matFlame, colorA = new Color(2.2f, 1f, 0.2f), burst = 0, rate = 60f, loop = true, playOnAwake = true,
                speed = new Vector2(0f, 0.5f), size = new Vector2(0.6f, 1.1f), lifetime = new Vector2(0.2f, 0.35f), radius = 0.2f
            });
            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.6f;
            col.isTrigger = true;
            AddKinematicBody(root);
            var bomb = root.AddComponent<PlayerBombProjectile>();
            Set(bomb, "explosionSFX", Sfx("lowFrequency_explosion_000"));
            return SavePrefab(root, "PlayerBomb");
        }
        #endregion

        #region Ítems
        private static ParticleSystem AddCollectVFX(Transform parent, Color color)
        {
            return Fx(parent, "CollectVFX", Vector3.zero, new FxSettings
            {
                material = matStar, colorA = color, colorB = Color.white, burst = 26, speed = new Vector2(5f, 12f),
                size = new Vector2(0.5f, 1.1f), lifetime = new Vector2(0.35f, 0.7f), radius = 0.8f
            });
        }

        private static void AddIdleGlow(Transform parent, Color color, float radius)
        {
            Fx(parent, "Glow", Vector3.zero, new FxSettings
            {
                material = matCircle, colorA = color * 0.6f, burst = 0, rate = 6f, loop = true, playOnAwake = true,
                speed = Vector2.zero, size = new Vector2(radius * 2.2f, radius * 2.6f), lifetime = new Vector2(0.6f, 0.8f),
                radius = 0.1f, worldSpace = false
            });
        }

        private static GameObject BuildSupplyRing()
        {
            var root = new GameObject("Pickup_SupplyRing");
            var ring = new GameObject("Ring");
            ring.transform.SetParent(root.transform, false);
            ring.transform.localScale = Vector3.one * 2.6f;
            ring.AddComponent<MeshFilter>().sharedMesh = CreateTorusMesh();
            ring.AddComponent<MeshRenderer>().sharedMaterial = matRing;
            AddIdleGlow(root.transform, new Color(1.5f, 1.2f, 0.3f), 1.2f);

            var col = root.AddComponent<SphereCollider>();
            col.radius = 3f;
            col.isTrigger = true;
            var pickup = root.AddComponent<SupplyRing>();
            Set(pickup, "collectVFX", AddCollectVFX(root.transform, new Color(2f, 1.6f, 0.4f)));
            Set(pickup, "collectSFX", Sfx("forceField_000"));
            Set(pickup, "bobAmplitude", 0.5f);
            Set(pickup, "rotationSpeed", 70f);
            return SavePrefab(root, "Pickup_SupplyRing");
        }

        private static GameObject BuildPickup<T>(string prefabName, string modelName, float size, Color glow) where T : PickupBase
        {
            var root = new GameObject(prefabName);
            Model($"Pickups/{modelName}", root.transform, "Model", size);
            AddIdleGlow(root.transform, glow, size * 0.5f);
            var col = root.AddComponent<SphereCollider>();
            col.radius = size;
            col.isTrigger = true;
            var pickup = root.AddComponent<T>();
            Set(pickup, "collectVFX", AddCollectVFX(root.transform, glow));
            Set(pickup, "collectSFX", Sfx("computerNoise_001"));
            return SavePrefab(root, prefabName);
        }
        #endregion

        #region Enemics
        private static void ConfigureEnemyBase(EnemyBase enemy, float health, Object[] drops, float dropChance)
        {
            var audio = AddAudio(enemy.gameObject, 0.7f, 0.8f);
            Set(enemy, "maxHealth", health);
            Set(enemy, "dropPrefabs", drops);
            Set(enemy, "dropChance", dropChance);
            Set(enemy, "audioSource", audio);
            Set(enemy, "hitSFX", Sfx("impactMetal_003"));
            Set(enemy, "deathSFX", Sfx("explosionCrunch_000"));
            Set(enemy, "hitVFX", Fx(enemy.transform, "HitSparks", Vector3.zero, new FxSettings
            {
                material = matSpark, colorA = new Color(2f, 1.6f, 0.8f), burst = 10, speed = new Vector2(5f, 12f),
                size = new Vector2(0.25f, 0.5f), lifetime = new Vector2(0.15f, 0.3f), radius = 1f, stretch = true
            }));
        }

        private static GameObject BuildInterceptor(Object[] drops)
        {
            var root = new GameObject("Enemy_Interceptor");
            root.tag = "Enemy";
            Model("Enemies/Enemy_Interceptor", root.transform, "Model", 4.2f);
            FitBoxCollider(root, false, 0.9f);
            AddKinematicBody(root);
            var muzzles = new[]
            {
                Child(root.transform, "MuzzleL", new Vector3(-1.2f, 0f, 1.8f)).transform,
                Child(root.transform, "MuzzleR", new Vector3(1.2f, 0f, 1.8f)).transform
            };
            Fx(root.transform, "Engine", new Vector3(0f, 0f, -1.9f), new FxSettings
            {
                material = matTrace, colorA = new Color(2.2f, 0.6f, 0.3f), burst = 0, rate = 25f, loop = true, playOnAwake = true,
                speed = new Vector2(0f, 0.2f), size = new Vector2(0.6f, 0.9f), lifetime = new Vector2(0.15f, 0.25f), radius = 0.15f
            });
            var enemy = root.AddComponent<InterceptorEnemy>();
            ConfigureEnemyBase(enemy, 50f, drops, 0.3f);
            Set(enemy, "muzzles", muzzles);
            Set(enemy, "laserSFX", Sfx("laserRetro_004"));
            Set(enemy, "forwardSpeed", 6f);
            Set(enemy, "weaveAmplitudeX", 5f);
            Set(enemy, "weaveAmplitudeY", 2.5f);
            return SavePrefab(root, "Enemy_Interceptor");
        }

        private static GameObject BuildGroundVehicle(Object[] drops)
        {
            var root = new GameObject("Enemy_GroundVehicle");
            root.tag = "Enemy";
            Model("Enemies/Enemy_GroundVehicle", root.transform, "Model", 5f, groundAligned: true);
            FitBoxCollider(root, false);
            AddKinematicBody(root);
            var pivot = Child(root.transform, "TurretPivot", new Vector3(0f, 4.2f, 0f));
            var muzzle = Child(pivot.transform, "Muzzle", new Vector3(0f, 0f, 1.6f));
            var flash = Fx(muzzle.transform, "MuzzleFlash", Vector3.zero, new FxSettings
            {
                material = matFlare, colorA = new Color(2.6f, 0.8f, 0.4f), burst = 1, speed = Vector2.zero,
                size = new Vector2(2.2f, 2.6f), lifetime = new Vector2(0.08f, 0.12f), worldSpace = false
            });
            var enemy = root.AddComponent<GroundVehicleEnemy>();
            ConfigureEnemyBase(enemy, 80f, drops, 0.4f);
            Set(enemy, "turretPivot", pivot.transform);
            Set(enemy, "muzzlePoint", muzzle.transform);
            Set(enemy, "muzzleVFX", flash);
            Set(enemy, "fireSFX", Sfx("laserRetro_004"));
            Set(enemy, "patrolWidth", 8f);
            Set(enemy, "fireRange", 95f);
            return SavePrefab(root, "Enemy_GroundVehicle");
        }

        private static GameObject BuildTurret(Object[] drops)
        {
            var root = new GameObject("Enemy_Turret");
            root.tag = "Enemy";
            var model = Model("Enemies/Enemy_Turret", root.transform, "Head", 5.5f, groundAligned: true);
            FitBoxCollider(root, false);
            var left = Child(model.transform, "MuzzleL", new Vector3(-0.9f, 2.4f, 2.4f));
            var right = Child(model.transform, "MuzzleR", new Vector3(0.9f, 2.4f, 2.4f));
            var charge = Fx(model.transform, "ChargeGlow", new Vector3(0f, 2.4f, 2.4f), new FxSettings
            {
                material = matFlare, colorA = new Color(2.8f, 0.4f, 0.3f), burst = 0, rate = 30f, loop = true,
                duration = 0.6f, speed = new Vector2(-2f, -1f), size = new Vector2(0.8f, 1.6f), lifetime = new Vector2(0.2f, 0.4f),
                radius = 1.4f, worldSpace = false
            });
            var turretMain = charge.main;
            turretMain.loop = false;
            var enemy = root.AddComponent<TurretEnemy>();
            ConfigureEnemyBase(enemy, 100f, drops, 0.45f);
            Set(enemy, "yawPivot", model.transform);
            Set(enemy, "leftMuzzle", left.transform);
            Set(enemy, "rightMuzzle", right.transform);
            Set(enemy, "chargeVFX", charge);
            Set(enemy, "chargeSFX", Sfx("thrusterFire_004"));
            Set(enemy, "laserSFX", Sfx("laserLarge_000"));
            Set(enemy, "fireRange", 110f);
            return SavePrefab(root, "Enemy_Turret");
        }
        #endregion

        #region Obstacles i edificis
        private static GameObject BuildAsteroid()
        {
            var root = new GameObject("Obstacle_Asteroid");
            root.tag = "Obstacle";
            Model("Environment/Obstacle_MeteorDetailed", root.transform, "Model", 1f);
            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.42f;
            AddKinematicBody(root);
            var asteroid = root.AddComponent<AsteroidObstacle>();
            Set(asteroid, "collisionSFX", Sfx("impactMetal_001"));
            Set(asteroid, "destructionSFX", Sfx("explosionCrunch_000"));
            Set(asteroid, "collisionDamage", 30f);
            return SavePrefab(root, "Obstacle_Asteroid");
        }

        private static GameObject BuildLaserGate()
        {
            const float width = 34f;
            const float height = 9f;
            var root = new GameObject("Obstacle_LaserGate");
            root.tag = "Obstacle";

            var frame = Model("Environment/Obstacle_LaserGate", root.transform, "Frame", 1f);
            frame.transform.localScale = new Vector3(width / 4.2f * 4.62f, height + 2f, 4.62f);
            frame.transform.localPosition = Vector3.zero;
            Transform modelLasers = frame.GetComponentInChildren<Transform>().Find("lasers");
            if (modelLasers == null)
            {
                foreach (var t in frame.GetComponentsInChildren<Transform>())
                {
                    if (t.name == "lasers") modelLasers = t;
                }
            }
            if (modelLasers != null) modelLasers.gameObject.SetActive(false);

            var beam = Primitive(PrimitiveType.Cube, root.transform, "Beam", Vector3.zero, new Vector3(width - 2f, height, 0.3f), matGateBeam);
            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(width - 2f, height, 1.5f);
            box.isTrigger = true;

            var warning = Fx(root.transform, "Warning", Vector3.zero, new FxSettings
            {
                material = matSpark, colorA = new Color(2.6f, 0.4f, 0.3f), burst = 30, speed = new Vector2(1f, 4f),
                size = new Vector2(0.4f, 0.9f), lifetime = new Vector2(0.3f, 0.5f), shape = ParticleSystemShapeType.Box, worldSpace = false
            });
            var warningShape = warning.shape;
            warningShape.scale = new Vector3(width - 2f, height, 0.5f);

            var audio = AddAudio(root, 0.8f, 0.35f);
            audio.clip = Sfx("spaceEngineSmall_001");
            audio.loop = true;

            var gate = root.AddComponent<LaserGateObstacle>();
            Set(gate, "laserBeamVisual", beam);
            Set(gate, "laserBeamCollider", box);
            Set(gate, "beamAudioSource", audio);
            Set(gate, "beamActiveLoopSFX", audio.clip);
            Set(gate, "warningSFX", Sfx("computerNoise_001"));
            Set(gate, "warningParticles", warning);
            Set(gate, "collisionSFX", Sfx("impactMetal_001"));
            Set(gate, "collisionDamage", 30f);
            Set(gate, "activeDuration", 2.2f);
            Set(gate, "inactiveDuration", 1.8f);
            return SavePrefab(root, "Obstacle_LaserGate");
        }

        private static GameObject BuildBuilding(string name, string modelPath, float size)
        {
            var root = new GameObject(name);
            root.tag = "Building";
            Model(modelPath, root.transform, "Model", size, groundAligned: true);
            if (name == "Building_Arch")
            {
                // L'arc té quatre pilars amb travessers: dues caixes laterals en lloc d'una de sola
                Bounds b = LocalBounds(root, root.transform);
                AddBox(root, new Vector3(b.min.x + b.size.x * 0.1f, b.center.y, b.center.z), new Vector3(b.size.x * 0.2f, b.size.y, b.size.z));
                AddBox(root, new Vector3(b.max.x - b.size.x * 0.1f, b.center.y, b.center.z), new Vector3(b.size.x * 0.2f, b.size.y, b.size.z));
                AddBox(root, new Vector3(b.center.x, b.max.y - b.size.y * 0.1f, b.center.z), new Vector3(b.size.x, b.size.y * 0.2f, b.size.z));
            }
            else
            {
                FitBoxCollider(root, false);
            }
            var building = root.AddComponent<BuildingObstacle>();
            Set(building, "collisionSFX", Sfx("impactMetal_003"));
            Set(building, "collisionSparksVFX", Fx(root.transform, "ImpactSparks", Vector3.zero, new FxSettings
            {
                material = matSpark, colorA = new Color(2.4f, 1.8f, 0.9f), burst = 30, speed = new Vector2(6f, 16f),
                size = new Vector2(0.3f, 0.6f), lifetime = new Vector2(0.2f, 0.5f), gravity = 1f, stretch = true
            }));
            return SavePrefab(root, name);
        }

        private static void AddBox(GameObject go, Vector3 center, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        private static GameObject BuildCheckpointGate()
        {
            var root = new GameObject("CheckpointGate");
            var ring = new GameObject("Ring");
            ring.transform.SetParent(root.transform, false);
            ring.transform.localScale = new Vector3(19f, 12f, 19f);
            ring.AddComponent<MeshFilter>().sharedMesh = CreateTorusMesh();
            ring.AddComponent<MeshRenderer>().sharedMaterial = matCheckpoint;

            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(40f, 30f, 4f);
            box.isTrigger = true;
            var audio = AddAudio(root, 0f, 0.8f);
            var trigger = root.AddComponent<CheckpointTrigger>();
            Set(trigger, "audioSource", audio);
            Set(trigger, "reachSFX", Sfx("forceField_000"));
            Set(trigger, "activationVFX", Fx(root.transform, "ActivationVFX", Vector3.zero, new FxSettings
            {
                material = matStar, colorA = new Color(0.5f, 1.6f, 2.4f), burst = 60, speed = new Vector2(8f, 18f),
                size = new Vector2(0.8f, 1.6f), lifetime = new Vector2(0.5f, 1f), shape = ParticleSystemShapeType.Circle, radius = 15f
            }));
            return SavePrefab(root, "CheckpointGate");
        }
        #endregion

        #region Boss
        private static GameObject BuildBossMissile()
        {
            var root = new GameObject("BossMissile");
            root.tag = "EnemyProjectile";
            var body = Primitive(PrimitiveType.Capsule, root.transform, "Body", Vector3.zero, new Vector3(0.6f, 1f, 0.6f), matMissile);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Primitive(PrimitiveType.Sphere, root.transform, "Tip", new Vector3(0f, 0f, 0.9f), Vector3.one * 0.45f, matEnemyLaser);
            Fx(root.transform, "Exhaust", new Vector3(0f, 0f, -1f), new FxSettings
            {
                material = matFlame, colorA = new Color(2.4f, 1f, 0.3f), burst = 0, rate = 50f, loop = true, playOnAwake = true,
                speed = new Vector2(0f, 0.5f), size = new Vector2(0.6f, 1.2f), lifetime = new Vector2(0.2f, 0.4f), radius = 0.15f
            });
            var explosion = Fx(root.transform, "Explosion", Vector3.zero, new FxSettings
            {
                material = matFlame, colorA = new Color(2.4f, 1.2f, 0.3f), burst = 16, speed = new Vector2(3f, 9f),
                size = new Vector2(1.2f, 2.4f), lifetime = new Vector2(0.3f, 0.6f), radius = 0.5f
            });
            var col = root.AddComponent<CapsuleCollider>();
            col.direction = 2;
            col.radius = 0.5f;
            col.height = 2.2f;
            col.isTrigger = true;
            AddKinematicBody(root);
            var missile = root.AddComponent<BossMissile>();
            Set(missile, "explosionVFX", explosion);
            Set(missile, "launchSFX", Sfx("thrusterFire_000"));
            Set(missile, "explosionSFX", Sfx("explosionCrunch_000"));
            return SavePrefab(root, "BossMissile");
        }

        private static BossWeakpoint BuildWeakpoint(Transform parent, string name, string model, float size, Vector3 pos, float health)
        {
            var part = Model(model, parent, name, size);
            part.transform.localPosition = pos;
            part.tag = "Boss";
            var col = part.AddComponent<SphereCollider>();
            col.radius = size * 0.55f;
            var wp = part.AddComponent<BossWeakpoint>();
            Set(wp, "weakpointName", name);
            Set(wp, "maxHealth", health);
            Set(wp, "targetRenderer", part.GetComponentInChildren<MeshRenderer>());
            Set(wp, "hitSFX", Sfx("impactMetal_003"));
            Set(wp, "destructionSFX", Sfx("lowFrequency_explosion_000"));
            Set(wp, "hitSparksVFX", Fx(part.transform, "HitSparks", Vector3.zero, new FxSettings
            {
                material = matSpark, colorA = new Color(2.4f, 1.8f, 0.9f), burst = 14, speed = new Vector2(6f, 14f),
                size = new Vector2(0.4f, 0.8f), lifetime = new Vector2(0.15f, 0.35f), radius = size * 0.4f, stretch = true
            }));
            Set(wp, "destructionExplosionVFX", Fx(part.transform, "Destruction", Vector3.zero, new FxSettings
            {
                material = matFlame, colorA = new Color(2.6f, 1.2f, 0.3f), burst = 30, speed = new Vector2(4f, 12f),
                size = new Vector2(2f, 4.5f), lifetime = new Vector2(0.5f, 1f), radius = size * 0.4f
            }));
            Set(wp, "persistentDamageFireVFX", Fx(part.transform, "DamageFire", Vector3.zero, new FxSettings
            {
                material = matSmoke, colorA = new Color(0.2f, 0.18f, 0.16f, 0.7f), burst = 0, rate = 14f, loop = true,
                speed = new Vector2(2f, 5f), size = new Vector2(2f, 4f), lifetime = new Vector2(1f, 1.6f), radius = size * 0.3f,
                shape = ParticleSystemShapeType.Cone, coneAngle = 15f, shrink = false
            }));
            return wp;
        }

        private static GameObject BuildBoss(GameObject missilePrefab, GameObject explosionPrefab)
        {
            var root = new GameObject("Boss_Gorgon");
            root.tag = "Boss";
            Model("Boss/Boss_MothershipHull", root.transform, "Hull", 30f);

            var leftWing = BuildWeakpoint(root.transform, "LeftWingCannon", "Boss/Boss_DishCore", 9f, new Vector3(-19f, 1f, 2f), 400f);
            var rightWing = BuildWeakpoint(root.transform, "RightWingCannon", "Boss/Boss_DishCore", 9f, new Vector3(19f, 1f, 2f), 400f);
            var core = BuildWeakpoint(root.transform, "ReactorCore", "Boss/Boss_ReactorCore", 8f, new Vector3(0f, -1f, 13f), 700f);

            var shield = Primitive(PrimitiveType.Sphere, root.transform, "CoreShield", core.transform.localPosition, Vector3.one * 11f, matShield);
            shield.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var firePoints = new[]
            {
                Child(root.transform, "LaserPointL", new Vector3(-8f, -3f, 13f)).transform,
                Child(root.transform, "LaserPointR", new Vector3(8f, -3f, 13f)).transform,
                Child(root.transform, "LaserPointC", new Vector3(0f, 5f, 12f)).transform
            };
            var missilePoints = new[]
            {
                Child(root.transform, "MissilePodL", new Vector3(-19f, 5f, 4f)).transform,
                Child(root.transform, "MissilePodR", new Vector3(19f, 5f, 4f)).transform
            };
            foreach (var mp in missilePoints) mp.localRotation = Quaternion.Euler(-25f, 0f, 0f);

            var beamGo = Child(root.transform, "SweepBeam", new Vector3(0f, 2f, 15f));
            var chargeLine = Child(beamGo.transform, "ChargeLine", Vector3.zero).AddComponent<LineRenderer>();
            ConfigureLine(chargeLine, matEnemyLaser, 0.25f);
            var beamLine = Child(beamGo.transform, "BeamLine", Vector3.zero).AddComponent<LineRenderer>();
            ConfigureLine(beamLine, matEnemyLaser, 2.2f);
            var beam = beamGo.AddComponent<BossLaserBeam>();
            Set(beam, "chargeLineRenderer", chargeLine);
            Set(beam, "beamLineRenderer", beamLine);
            Set(beam, "beamLength", 110f);
            Set(beam, "chargeSFX", Sfx("thrusterFire_004"));
            Set(beam, "fireSFX", Sfx("laserLarge_000"));
            Set(beam, "chargeParticles", Fx(beamGo.transform, "ChargeParticles", Vector3.zero, new FxSettings
            {
                material = matFlare, colorA = new Color(2.8f, 0.4f, 0.3f), burst = 0, rate = 40f, loop = true,
                speed = new Vector2(-6f, -3f), size = new Vector2(1f, 2f), lifetime = new Vector2(0.3f, 0.5f), radius = 4f, worldSpace = false
            }));
            Set(beam, "firingMuzzleParticles", Fx(beamGo.transform, "MuzzleParticles", Vector3.zero, new FxSettings
            {
                material = matFlare, colorA = new Color(3f, 0.6f, 0.4f), burst = 0, rate = 30f, loop = true,
                speed = Vector2.zero, size = new Vector2(4f, 5.5f), lifetime = new Vector2(0.1f, 0.2f), worldSpace = false
            }));

            var alarmLights = new List<Light>();
            foreach (float x in new[] { -10f, 10f })
            {
                var lightGo = Child(root.transform, "AlarmLight", new Vector3(x, 8f, 6f));
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.15f, 0.1f);
                light.intensity = 40f;
                light.range = 40f;
                light.enabled = false;
                alarmLights.Add(light);
            }

            var burstPoints = new List<Transform>();
            Vector3[] burstOffsets =
            {
                new Vector3(-12f, 4f, 6f), new Vector3(10f, 6f, 2f), new Vector3(-4f, 9f, -4f),
                new Vector3(14f, -1f, 8f), new Vector3(-16f, 0f, -2f), new Vector3(3f, 3f, 10f), new Vector3(0f, 7f, 0f)
            };
            for (int i = 0; i < burstOffsets.Length; i++)
            {
                burstPoints.Add(Child(root.transform, $"BurstPoint{i}", burstOffsets[i]).transform);
            }

            var smoke = Fx(root.transform, "CriticalSmoke", new Vector3(0f, 8f, 0f), new FxSettings
            {
                material = matSmoke, colorA = new Color(0.15f, 0.13f, 0.12f, 0.8f), burst = 0, rate = 18f, loop = true,
                speed = new Vector2(4f, 8f), size = new Vector2(5f, 9f), lifetime = new Vector2(1.5f, 2.5f), radius = 8f,
                shape = ParticleSystemShapeType.Cone, coneAngle = 20f, shrink = false
            });
            var finalExplosion = Fx(root.transform, "FinalExplosion", Vector3.zero, new FxSettings
            {
                material = matFlame, colorA = new Color(3f, 1.6f, 0.5f), colorB = new Color(2.4f, 0.8f, 0.2f), burst = 80,
                speed = new Vector2(10f, 35f), size = new Vector2(6f, 14f), lifetime = new Vector2(0.8f, 1.6f), radius = 8f, maxParticles = 120
            });

            var audio = AddAudio(root, 0.4f, 1f);
            audio.maxDistance = 400f;

            var boss = root.AddComponent<BossController>();
            Set(boss, "leftWingWeakpoint", leftWing);
            Set(boss, "rightWingWeakpoint", rightWing);
            Set(boss, "coreWeakpoint", core);
            Set(boss, "coreShieldVisual", shield);
            Set(boss, "laserFirePoints", firePoints);
            Set(boss, "sweepLaserBeam", beam);
            Set(boss, "bossMissilePrefab", missilePrefab);
            Set(boss, "missileLaunchPoints", missilePoints);
            Set(boss, "emergencyAlarmLights", alarmLights.ToArray());
            Set(boss, "alarmKlaxonSFX", Sfx("computerNoise_001"));
            Set(boss, "criticalSmokeVFX", smoke);
            Set(boss, "explosionBurstPoints", burstPoints.ToArray());
            Set(boss, "explosionVFXPrefab", explosionPrefab.GetComponent<ParticleSystem>());
            Set(boss, "finalMassiveExplosionVFX", finalExplosion);
            Set(boss, "burstExplosionSFX", Sfx("explosionCrunch_000"));
            Set(boss, "finalDetonationSFX", Sfx("lowFrequency_explosion_000"));
            Set(boss, "hoverWidth", 12f);
            Set(boss, "hoverHeight", 4f);
            return SavePrefab(root, "Boss_Gorgon");
        }

        private static void ConfigureLine(LineRenderer line, Material mat, float width)
        {
            line.sharedMaterial = mat;
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.startWidth = width;
            line.endWidth = width * 0.6f;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.enabled = false;
        }
        #endregion

        #region Jugador i gestors
        private static GameObject BuildPlayer()
        {
            var root = new GameObject("PlayerShip");
            root.tag = "Player";

            var visuals = Child(root.transform, "Visuals", Vector3.zero);
            Model("Player/ArwingShip", visuals.transform, "Hull", 3.4f);
            var leftWing = Child(visuals.transform, "LeftWing", new Vector3(-0.9f, 0f, -0.2f));
            var rightWing = Child(visuals.transform, "RightWing", new Vector3(0.9f, 0f, -0.2f));
            Primitive(PrimitiveType.Cube, leftWing.transform, "Flap", new Vector3(-0.75f, 0.05f, -0.4f), new Vector3(0.9f, 0.08f, 0.5f), matFin);
            Primitive(PrimitiveType.Cube, rightWing.transform, "Flap", new Vector3(0.75f, 0.05f, -0.4f), new Vector3(0.9f, 0.08f, 0.5f), matFin);

            var engineSettings = new FxSettings
            {
                material = matTrace, colorA = new Color(0.5f, 1.2f, 2.6f), burst = 0, rate = 70f, loop = true, playOnAwake = true,
                speed = new Vector2(0f, 0.3f), size = new Vector2(0.45f, 0.7f), lifetime = new Vector2(0.12f, 0.2f), radius = 0.1f
            };
            var leftEngine = Fx(visuals.transform, "LeftEngineTrail", new Vector3(-0.35f, 0.05f, -1.75f), engineSettings);
            var rightEngine = Fx(visuals.transform, "RightEngineTrail", new Vector3(0.35f, 0.05f, -1.75f), engineSettings);

            var muzzles = Child(root.transform, "Muzzles", Vector3.zero);
            var leftMuzzle = Child(muzzles.transform, "LeftMuzzle", new Vector3(-1.1f, 0f, 1.6f));
            var rightMuzzle = Child(muzzles.transform, "RightMuzzle", new Vector3(1.1f, 0f, 1.6f));
            var centerMuzzle = Child(muzzles.transform, "CenterMuzzle", new Vector3(0f, -0.2f, 1.9f));

            var muzzleFlash = Fx(centerMuzzle.transform, "MuzzleFlash", Vector3.zero, new FxSettings
            {
                material = matFlare, colorA = new Color(0.6f, 2.4f, 0.8f), burst = 1, speed = Vector2.zero,
                size = new Vector2(1.3f, 1.6f), lifetime = new Vector2(0.05f, 0.07f), worldSpace = false
            });
            var rollVFX = Fx(root.transform, "BarrelRollSpiral", Vector3.zero, new FxSettings
            {
                material = matCircle, colorA = new Color(0.4f, 1.4f, 2.4f, 0.6f), burst = 0, rate = 45f, loop = true,
                speed = new Vector2(0f, 0f), size = new Vector2(3.6f, 4.2f), lifetime = new Vector2(0.12f, 0.18f), radius = 0.2f, worldSpace = false
            });
            var hitSparks = Fx(root.transform, "HitSparks", Vector3.zero, new FxSettings
            {
                material = matSpark, colorA = new Color(2.6f, 1.6f, 0.6f), burst = 18, speed = new Vector2(6f, 14f),
                size = new Vector2(0.3f, 0.6f), lifetime = new Vector2(0.2f, 0.4f), radius = 0.8f, stretch = true
            });

            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(3f, 1f, 3f);
            box.isTrigger = true;
            AddKinematicBody(root);
            var audio = AddAudio(root, 0f, 0.7f);

            var hierarchy = root.AddComponent<ArwingShipHierarchy>();
            Set(hierarchy, "visualsContainer", visuals.transform);
            Set(hierarchy, "hull", visuals.transform.Find("Hull"));
            Set(hierarchy, "leftWing", leftWing.transform);
            Set(hierarchy, "rightWing", rightWing.transform);
            Set(hierarchy, "leftMuzzle", leftMuzzle.transform);
            Set(hierarchy, "rightMuzzle", rightMuzzle.transform);
            Set(hierarchy, "centerMuzzle", centerMuzzle.transform);
            Set(hierarchy, "leftEngineVFX", leftEngine);
            Set(hierarchy, "rightEngineVFX", rightEngine);

            root.AddComponent<PlayerShipController>();

            var roll = root.AddComponent<BarrelRoll>();
            Set(roll, "shieldSpiralVFX", rollVFX);
            Set(roll, "audioSource", audio);
            Set(roll, "rollSound", Sfx("forceField_000"));

            var laser = root.AddComponent<LaserWeapon>();
            Set(laser, "audioSource", audio);
            Set(laser, "laserSFX", Sfx("laserSmall_000"));
            Set(laser, "muzzleFlashVFX", muzzleFlash);

            var bombs = root.AddComponent<BombWeapon>();
            Set(bombs, "audioSource", audio);
            Set(bombs, "launchSFX", Sfx("thrusterFire_000"));

            var health = root.AddComponent<PlayerHealthShield>();
            Set(health, "audioSource", audio);
            Set(health, "hitSparksVFX", hitSparks);
            Set(health, "hitSFX", Sfx("impactMetal_001"));
            Set(health, "deflectionSFX", Sfx("forceField_000"));
            Set(health, "deathExplosionSFX", Sfx("lowFrequency_explosion_000"));
            return SavePrefab(root, "PlayerShip");
        }

        private static GameObject BuildManagers()
        {
            var root = new GameObject("Managers");
            root.AddComponent<GameManager>();
            var audio = root.AddComponent<AudioManager>();
            root.AddComponent<GameFeelHelper>();

            Set(audio, "menuMusic", Music("BGM_Menu_RetroFutureClean"));
            Set(audio, "levelMusic", Music("BGM_Level_SpaceFighterLoop"));
            Set(audio, "bossMusic", Music("BGM_Boss_VolatileReaction"));
            Set(audio, "victoryMusic", Music("BGM_Menu_RetroFutureClean"));
            Set(audio, "buttonClickSFX", Sfx("computerNoise_001"));
            Set(audio, "lowShieldAlarmSFX", Sfx("computerNoise_001"));
            Set(audio, "checkpointSFX", Sfx("forceField_000"));
            Set(audio, "upgradePickupSFX", Sfx("laserLarge_000"));
            Set(audio, "bombPickupSFX", Sfx("thrusterFire_000"));
            Set(audio, "shieldRestoreSFX", Sfx("forceField_000"));
            Set(audio, "bossDefeatedSFX", Sfx("lowFrequency_explosion_000"));
            return SavePrefab(root, "Managers");
        }
        #endregion
    }
}
