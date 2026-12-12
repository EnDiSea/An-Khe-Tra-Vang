using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.EventSystems;

namespace AnKhe.Editor
{
    public static partial class SetupAnKheGameScene
    {
        private const string ScenePath = "Assets/Scenes/MainGame.unity";
        private const string SpriteFolder = "Assets/Art/Sprites/";
        private const string Prefabs = "Assets/Prefabs/";
        private const string Materials = "Assets/Art/Materials/";
        private static Material unlit;
        private static Material featherMaterial;
        private static Material sparkleMaterial;

        [MenuItem("Ăn Khế/Build Game Scene")]
        public static void Setup()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory(Prefabs);
            Directory.CreateDirectory(Materials);
            AssetDatabase.Refresh();
            ImportSprites();

            var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/UniversalRP.asset");
            GraphicsSettings.defaultRenderPipeline = pipeline;
            unlit = MakeMaterial("StorybookSprite", "Universal Render Pipeline/2D/Sprite-Unlit-Default");
            featherMaterial = ParticleMaterial("FlapFeathers", "feather_fx.png");
            sparkleMaterial = ParticleMaterial("CollectibleSparkles", "sparkle_fx.png");

            var game = new GameObject("Game").AddComponent<GameManager>();
            game.score = game.gameObject.AddComponent<ScoreManager>();
            game.view = MakeCamera();
            ConfigureAudio(game);
            game.landscape = MakeLandscape(game.view);
            game.bird = ((GameObject)PrefabUtility.InstantiatePrefab(BuildBird().gameObject)).GetComponent<BirdController>();
            game.bird.gameObject.SetActive(false);
            game.obstacles = new GameObject("Obstacle Pool").AddComponent<ObstacleSpawner>();
            game.obstacles.prefab = BuildObstacles();
            game.sparkles = MakeParticles("Collectible Sparkles", null, false);
            BuildUI(game);
            AttachHandTracking(game);
            var events = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
            events.AddComponent<StandaloneInputModule>();
#endif

            PlayerSettings.companyName = "AnKheStudio";
            PlayerSettings.productName = "Ăn Khế Trả Vàng";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorBuildSettings.RemoveConfigObject("com.unity.input.settings.actions");
            AssetDatabase.SaveAssets();
            Debug.Log("Ăn Khế Trả Vàng scene and prefabs are ready.");
        }

        private static void AttachHandTracking(GameManager game)
        {
            var hand = new GameObject("Webcam Marionette");
            game.hand = hand.AddComponent<UdpHandReceiver>();
            var rig = hand.AddComponent<MarionetteRigVisualizer>();
            rig.game = game;
            rig.material = unlit;
            rig.dotSprite = Art("hand_joint.png");
        }

        [MenuItem("Ăn Khế/Build Windows Player")]
        public static void BuildWindows()
        {
            if (!File.Exists(ScenePath)) Setup();
            string target = Path.GetFullPath("../Build/AnKheTraVang.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, target, BuildTarget.StandaloneWindows64,
                BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Windows build ended with {report.summary.result}.");
            Debug.Log($"Windows build saved to {target}");
        }

        private static void ImportSprites()
        {
            foreach (string file in Directory.GetFiles(SpriteFolder))
            {
                if (Path.GetExtension(file) is not (".png" or ".jpg")) continue;
                string path = file.Replace('\\', '/');
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.alphaIsTransparency = true;
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                importer.mipmapEnabled = Mathf.Max(width, height) >= 512;
                importer.filterMode = importer.mipmapEnabled ? FilterMode.Trilinear : FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                if (path.EndsWith("bird_wing.png", StringComparison.Ordinal))
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = new Vector2(0.88f, 0.79f);
                }
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        private static Sprite Art(string file) => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + file);

        private static Material MakeMaterial(string name, string shaderName)
        {
            string path = Materials + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException($"Missing shader {shaderName}.");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material ParticleMaterial(string name, string image)
        {
            var material = MakeMaterial(name, "Universal Render Pipeline/2D/Sprite-Unlit-Default");
            material.SetTexture("_MainTex", Art(image).texture);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Camera MakeCamera()
        {
            var camera = new GameObject("Main Camera", typeof(AudioListener)).AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(157, 214, 199, 255);
            camera.transform.position = new Vector3(0, 0, -10f);
            return camera;
        }

        private static SpriteRenderer WorldArt(string name, string file, Transform parent, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.sprite = Art(file);
            renderer.sharedMaterial = unlit;
            renderer.sortingOrder = order;
            return renderer;
        }

        private static ParallaxBackground MakeLandscape(Camera view)
        {
            var scene = new GameObject("Watercolor Village").AddComponent<ParallaxBackground>();
            scene.view = view;
            scene.first = WorldArt("Village", "background_village.jpg", scene.transform, -50);
            scene.second = WorldArt("Village Mirror", "background_village.jpg", scene.transform, -50);
            scene.Move(0f);
            return scene;
        }

        private static Transform Anchor(string name, Transform parent, float x, float y)
        {
            var anchor = new GameObject(name).transform;
            anchor.SetParent(parent, false);
            anchor.localPosition = new Vector3(x, y);
            return anchor;
        }

        private static BirdController BuildBird()
        {
            var bird = new GameObject("Player").AddComponent<BirdController>();
            var body = bird.GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var hitbox = bird.gameObject.AddComponent<CircleCollider2D>();
            hitbox.offset = new Vector2(0.14f, -0.16f);
            hitbox.radius = 0.7f * 0.82f;

            var puppet = bird.GetComponent<BirdPuppetAnimator>();
            var wingBack = WorldArt("WingBack", "bird_wing.png", bird.transform, 6);
            wingBack.transform.localPosition = new Vector3(0.38f, -0.15f);
            wingBack.transform.localScale = Vector3.one * 0.26f;
            wingBack.color = new Color32(184, 199, 196, 255);
            puppet.wingBack = wingBack.transform;

            var torso = WorldArt("BodyVisual", "bird_rider_body.png", bird.transform, 8);
            torso.transform.localScale = Vector3.one * 0.243f;
            puppet.bodyVisual = torso.transform;
            puppet.anchorHead = Anchor("AnchorHead", torso.transform, 3.42f, 1.75f);
            puppet.anchorBag = Anchor("AnchorBag", torso.transform, -0.95f, 0.12f);
            var wingFront = WorldArt("WingFront", "bird_wing.png", bird.transform, 10);
            wingFront.transform.localPosition = new Vector3(0.20f, -0.21f);
            wingFront.transform.localScale = Vector3.one * 0.255f;
            puppet.wingFront = wingFront.transform;
            puppet.anchorWingTip = Anchor("AnchorWingTip", wingFront.transform, -4.55f, -2.67f);
            puppet.feathers = MakeParticles("Flap Feathers", bird.transform, true);

            return SavePrefab(bird, "Player");
        }

        private static ObstaclePair BuildObstacles()
        {
            var star = BuildItem(false, "starfruit_item.png", "CollectibleStarfruit");
            var gold = BuildItem(true, "gold_item.png", "CollectibleGold");
            var pair = new GameObject("ObstaclePair").AddComponent<ObstaclePair>();
            var body = pair.GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            pair.canopy = WorldArt("Starfruit Canopy", "obstacle_top_starfruit.png", pair.transform, 0).transform;
            pair.cliff = WorldArt("Limestone Cliff", "obstacle_bottom_cliff.png", pair.transform, 0).transform;
            var cap = new[] { new Vector2(-0.44f, 0.5f), new Vector2(-0.44f, -0.32f), new Vector2(-0.24f, -0.44f),
                new Vector2(0.2f, -0.46f), new Vector2(0.44f, -0.33f), new Vector2(0.44f, 0.5f) };
            var peak = new[] { new Vector2(-0.45f, -0.5f), new Vector2(-0.43f, 0.23f), new Vector2(-0.23f, 0.35f),
                new Vector2(-0.10f, 0.45f), new Vector2(0.08f, 0.47f), new Vector2(0.23f, 0.37f),
                new Vector2(0.42f, 0.26f), new Vector2(0.44f, -0.5f) };
            pair.canopyHalfHeight = SizeObstacle(pair.canopy, cap);
            pair.cliffHalfHeight = SizeObstacle(pair.cliff, peak);
            pair.starfruit = ((GameObject)PrefabUtility.InstantiatePrefab(star.gameObject, pair.transform)).GetComponent<CollectibleItem>();
            pair.gold = ((GameObject)PrefabUtility.InstantiatePrefab(gold.gameObject, pair.transform)).GetComponent<CollectibleItem>();
            pair.starfruit.gameObject.SetActive(false);
            pair.gold.gameObject.SetActive(false);
            return SavePrefab(pair, "ObstaclePair");
        }

        private static float SizeObstacle(Transform node, Vector2[] outline)
        {
            Vector2 size = node.GetComponent<SpriteRenderer>().sprite.bounds.size;
            node.localScale = new Vector3(2.65f / size.x, 6.8f / size.y, 1f);
            for (int i = 0; i < outline.Length; i++) outline[i] = Vector2.Scale(outline[i], size);
            node.gameObject.AddComponent<PolygonCollider2D>().SetPath(0, outline);
            return 3.4f;
        }

        private static CollectibleItem BuildItem(bool gold, string file, string name)
        {
            var item = new GameObject(name).AddComponent<CollectibleItem>();
            item.gold = gold;
            var renderer = WorldArt("Fruit Artwork", file, item.transform, 3);
            renderer.transform.localScale = Vector3.one * 0.62f;
            var trigger = item.gameObject.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.28f;
            return SavePrefab(item, name);
        }

        private static T SavePrefab<T>(T component, string name) where T : Component
        {
            var asset = PrefabUtility.SaveAsPrefabAsset(component.gameObject, Prefabs + name + ".prefab");
            UnityEngine.Object.DestroyImmediate(component.gameObject);
            return asset.GetComponent<T>();
        }

        private static ParticleSystem MakeParticles(string name, Transform parent, bool feather)
        {
            var effect = new GameObject(name).AddComponent<ParticleSystem>();
            effect.transform.SetParent(parent, false);
            if (feather) effect.transform.localPosition = new Vector3(-0.52f, -0.3f, 0);
            var main = effect.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.51f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.8f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-1.8f, 1.8f);
            main.startColor = new ParticleSystem.MinMaxGradient(feather ? Sage : Cream, Gold);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;
            main.gravityModifierMultiplier = 0.15f;
            var emission = effect.emission;
            emission.enabled = false;
            var shape = effect.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.2f;
            var renderer = effect.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = feather ? featherMaterial : sparkleMaterial;
            renderer.sortingOrder = 12;
            return effect;
        }
    }
}
