using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Duskblade.EditorTools
{
    /// <summary>Scene assembly: main menu, the two levels and the end screens.</summary>
    public static partial class DuskbladeBuilder
    {
        // ---------------------------------------------------------------- level data
        class Block
        {
            public float x, y, w, h;
            public string tile;
            public bool collider = true;
            public bool climbable = false;

            public Block(float x, float y, float w, float h, string tile, bool collider, bool climbable)
            {
                this.x = x; this.y = y; this.w = w; this.h = h;
                this.tile = tile; this.collider = collider; this.climbable = climbable;
            }
        }

        class Placement
        {
            public float x, y;
            public Placement(float x, float y) { this.x = x; this.y = y; }
        }

        class GuardPlacement
        {
            public float x, y, patrol, view;
            public int facing;
            public GuardPlacement(float x, float y, float patrol, int facing, float view)
            {
                this.x = x; this.y = y; this.patrol = patrol; this.facing = facing; this.view = view;
            }
        }

        class LevelData
        {
            public string sceneName;
            public int index;
            public float width;
            public Vector2 playerStart;
            public Vector2 boundsMin, boundsMax;
            public Color cameraColor;
            public Color globalLightColor;
            public float globalLightIntensity;
            public string bgFar, bgMid;
            public bool requiresKey;
            public Block[] blocks;
            public Placement[] torches;
            public Placement[] sigils;
            public Placement[] decor;
            public GuardPlacement[] guards;
            public Placement key;
            public Placement gate;
            public string musicPath;
            public string objective;
        }

        // ---------------------------------------------------------------- helpers
        static Camera MakeCamera(Vector3 position, float orthographicSize, Color background)
        {
            GameObject go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            Camera camera = go.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = orthographicSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            go.transform.position = position;
            return camera;
        }

        static GameObject MakeBlock(Transform parent, Sprite sprite, Block block, int order)
        {
            GameObject go = new GameObject("Block_" + block.tile);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(block.x + block.w * 0.5f, block.y + block.h * 0.5f, 0f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = new Vector2(block.w, block.h);
            ApplySorting(renderer, block.climbable ? GameConfig.Sorting.Props : GameConfig.Sorting.Ground, order);

            if (block.collider)
            {
                BoxCollider2D box = go.AddComponent<BoxCollider2D>();
                box.size = new Vector2(block.w, block.h);
                // A ladder or vine column is climbable, never a wall: a trigger keeps it out of the way
                // of walking while the climb probe (which sees triggers) still finds it.
                if (block.climbable) box.isTrigger = true;
            }

            if (block.climbable) go.AddComponent<ClimbableWall>();
            return go;
        }

        static GameObject MakeDecor(Transform parent, Sprite sprite, Placement placement, int order)
        {
            GameObject go = new GameObject("Decor");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(placement.x, placement.y, 0f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            ApplySorting(renderer, GameConfig.Sorting.Props, order);
            return go;
        }

        static void MakeBackgroundLayer(string name, Sprite sprite, float levelWidth, float centerY, float factor, int order, Transform cameraTransform)
        {
            GameObject root = new GameObject(name);
            Parallax parallax = root.AddComponent<Parallax>();
            parallax.cameraTransform = cameraTransform;
            parallax.factor = factor;
            parallax.verticalFactor = 0.08f;

            float spriteWidth = sprite != null ? sprite.bounds.size.x : 30f;
            int copies = Mathf.CeilToInt((levelWidth + 50f) / spriteWidth);
            float first = levelWidth * 0.5f - (copies - 1) * spriteWidth * 0.5f;

            for (int i = 0; i < copies; i++)
            {
                GameObject copy = new GameObject(name + "_" + i);
                copy.transform.SetParent(root.transform, false);
                copy.transform.position = new Vector3(first + i * spriteWidth, centerY, 5f);

                SpriteRenderer renderer = copy.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                ApplySorting(renderer, GameConfig.Sorting.Background, order);
            }
        }

        static GameObject InstantiatePrefab(string name, Vector3 position, Transform parent = null)
        {
            GameObject prefab = LoadPrefab(name);
            if (prefab == null) return null;
            GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null) return null;

            instance.transform.position = position;
            if (parent != null) instance.transform.SetParent(parent, true);
            return instance;
        }

        static GameObject SpawnNamed(string prefab, Vector3 position, Transform parent, int index)
        {
            GameObject instance = InstantiatePrefab(prefab, position, parent);
            if (instance != null) instance.name = prefab + " " + index;
            return instance;
        }

        static GameObject MakeFadeCanvas(Transform parent)
        {
            GameObject root = new GameObject("ScreenFader", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            if (parent != null) root.transform.SetParent(parent, false);
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasGroup group = root.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            Image black = NewImage("Black", root.transform, null, new Color(0f, 0f, 0f, 1f));
            Stretch(black.rectTransform);

            root.AddComponent<ScreenFader>();
            return root;
        }

        static void MakeManagers(Transform parent, bool gameplay, int levelIndex)
        {
            GameObject gmObject = NewChild("GameManager", parent);
            GameManager manager = gmObject.AddComponent<GameManager>();
            manager.gameplayScene = gameplay;
            manager.pauseMenu = Object.FindObjectOfType<PauseMenuUI>();
            manager.screenFader = Object.FindObjectOfType<ScreenFader>();

            GameObject uiObject = NewChild("UIManager", parent);
            UIManager ui = uiObject.AddComponent<UIManager>();
            ui.hud = Object.FindObjectOfType<HUD>();
            ui.pauseMenu = Object.FindObjectOfType<PauseMenuUI>();
            ui.endScreen = Object.FindObjectOfType<EndScreenUI>();
            ui.fader = Object.FindObjectOfType<ScreenFader>();

            if (!gameplay) return;

            GameObject levelObject = NewChild("LevelManager", parent);
            LevelManager level = levelObject.AddComponent<LevelManager>();
            level.levelIndex = levelIndex;
        }

        // ---------------------------------------------------------------- all scenes
        static void BuildAllScenes()
        {
            EnsureFolder(SceneDir);

            BuildLevelScene(BuildLevel1());
            BuildLevelScene(BuildLevel2());
            BuildLevelScene(BuildLevel3());
            BuildMainMenuScene();
            BuildEndScene(true);
            BuildEndScene(false);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static LevelData BuildLevel1()
        {
            LevelData data = new LevelData();
            data.sceneName = "Level1_Court";
            data.index = 0;
            data.width = 62f;
            data.playerStart = new Vector2(2f, 1.2f);
            data.boundsMin = new Vector2(-6f, -4f);
            data.boundsMax = new Vector2(66f, 12f);
            data.cameraColor = new Color(0.03f, 0.03f, 0.06f, 1f);
            data.globalLightColor = new Color(0.42f, 0.5f, 0.78f, 1f);
            data.globalLightIntensity = 1.25f;
            data.bgFar = "bg_court_far";
            data.bgMid = "bg_court_mid";
            data.requiresKey = false;
            data.musicPath = GameConfig.Res.MusicCourt;
            data.objective = "Reach the temple gate without raising the alarm";

            // Every ledge is reachable by jumping; the vine columns are climbable
            // walls whose tops are walkable, and they sit flush with a ledge.
            data.blocks = new Block[]
            {
                new Block(0f, -1f, 62f, 1f, "floor_top", true, false),
                new Block(0f, -3f, 62f, 2f, "floor_mid", false, false),
                new Block(-1f, 0f, 1f, 9f, "wall", true, false),
                new Block(62f, 0f, 1f, 9f, "wall", true, false),

                new Block(8f, 1.4f, 5f, 0.6f, "ledge", true, false),
                new Block(13f, 0f, 0.8f, 1.9f, "vines", true, true),
                new Block(15f, 2.8f, 4f, 0.6f, "ledge", true, false),

                new Block(27f, 1.4f, 6f, 0.6f, "ledge", true, false),
                new Block(33f, 0f, 0.8f, 1.9f, "vines", true, true),
                new Block(35f, 2.8f, 5f, 0.6f, "ledge", true, false),

                new Block(50f, 1.4f, 5f, 0.6f, "ledge", true, false),

                new Block(0f, 0f, 0.8f, 4.6f, "vines", true, true),
                new Block(0.8f, 4.6f, 4f, 0.6f, "ledge", true, false)
            };

            data.torches = new Placement[]
            {
                new Placement(3f, 1.75f),
                new Placement(11f, 1.75f),
                new Placement(21f, 1.75f),
                new Placement(30f, 1.75f),
                new Placement(42f, 1.75f),
                new Placement(47f, 1.75f),
                new Placement(57f, 1.75f)
            };

            data.sigils = new Placement[]
            {
                new Placement(5.5f, 1.4f),
                new Placement(10.5f, 2.6f),
                new Placement(21.5f, 1.4f),
                new Placement(30f, 2.6f),
                new Placement(52.5f, 2.6f)
            };

            data.decor = new Placement[]
            {
                new Placement(6f, 0.6f),
                new Placement(15f, 0.6f),
                new Placement(23f, 0.6f),
                new Placement(36f, 0.6f),
                new Placement(46f, 0.6f),
                new Placement(58f, 0.6f)
            };

            data.guards = new GuardPlacement[]
            {
                new GuardPlacement(5f, 0.75f, 2.5f, 1, 6.2f),
                new GuardPlacement(19f, 0.75f, 2f, -1, 6f),
                new GuardPlacement(24f, 0.75f, 1.5f, 1, 6.5f),
                new GuardPlacement(31f, 0.75f, 1.5f, -1, 6.5f),
                new GuardPlacement(45f, 0.75f, 2.5f, 1, 6.5f),
                new GuardPlacement(56f, 0.75f, 2f, -1, 6.5f)
            };

            data.gate = new Placement(60f, 0f);
            data.key = null;
            return data;
        }

        static LevelData BuildLevel2()
        {
            LevelData data = new LevelData();
            data.sceneName = "Level2_Sanctum";
            data.index = 1;
            data.width = 72f;
            data.playerStart = new Vector2(2f, 1.2f);
            data.boundsMin = new Vector2(-6f, -4f);
            data.boundsMax = new Vector2(76f, 13f);
            data.cameraColor = new Color(0.04f, 0.02f, 0.04f, 1f);
            data.globalLightColor = new Color(0.6f, 0.42f, 0.42f, 1f);
            data.globalLightIntensity = 1.15f;
            data.bgFar = "bg_sanctum_far";
            data.bgMid = "bg_sanctum_mid";
            data.requiresKey = true;
            data.musicPath = GameConfig.Res.MusicSanctum;
            data.objective = "Find the gate key, then reach the sanctum gate";

            data.blocks = new Block[]
            {
                new Block(0f, -1f, 22.5f, 1f, "floor_top", true, false),
                new Block(0f, -3f, 22.5f, 2f, "floor_mid", false, false),
                new Block(25f, -1f, 21.5f, 1f, "floor_top", true, false),
                new Block(25f, -3f, 21.5f, 2f, "floor_mid", false, false),
                new Block(49f, -1f, 23f, 1f, "floor_top", true, false),
                new Block(49f, -3f, 23f, 2f, "floor_mid", false, false),

                new Block(-1f, 0f, 1f, 10f, "wall", true, false),
                new Block(72f, 0f, 1f, 10f, "wall", true, false),

                new Block(6f, 1.4f, 5f, 0.6f, "ledge", true, false),
                new Block(11f, 0f, 0.8f, 2f, "vines", true, true),
                new Block(13f, 2.8f, 4f, 0.6f, "ledge", true, false),

                new Block(27f, 1.4f, 6f, 0.6f, "ledge", true, false),
                new Block(33f, 0f, 0.8f, 2f, "vines", true, true),
                new Block(35f, 2.8f, 5f, 0.6f, "ledge", true, false),

                new Block(52f, 1.4f, 6f, 0.6f, "ledge", true, false),

                new Block(0f, 0f, 0.8f, 4.8f, "vines", true, true),
                new Block(0.8f, 4.8f, 3.5f, 0.6f, "ledge", true, false)
            };

            data.torches = new Placement[]
            {
                new Placement(3f, 1.75f),
                new Placement(9f, 1.75f),
                new Placement(19f, 1.75f),
                new Placement(26f, 1.75f),
                new Placement(31f, 1.75f),
                new Placement(43f, 1.75f),
                new Placement(51f, 1.75f),
                new Placement(56f, 1.75f),
                new Placement(63f, 1.75f),
                new Placement(68f, 1.75f)
            };

            data.sigils = new Placement[]
            {
                new Placement(8.5f, 2.6f),
                new Placement(17f, 1.4f),
                new Placement(29f, 2.6f),
                new Placement(39f, 1.4f),
                new Placement(54f, 2.6f)
            };

            data.decor = new Placement[]
            {
                new Placement(4f, 0.6f),
                new Placement(19f, 0.6f),
                new Placement(28f, 0.6f),
                new Placement(41f, 0.6f),
                new Placement(50f, 0.6f),
                new Placement(66f, 0.6f)
            };

            data.guards = new GuardPlacement[]
            {
                new GuardPlacement(4f, 0.75f, 2f, 1, 6f),
                new GuardPlacement(18f, 0.75f, 2.5f, -1, 6.5f),
                new GuardPlacement(29f, 0.75f, 2.5f, 1, 7f),
                new GuardPlacement(41f, 0.75f, 2.5f, -1, 7f),
                new GuardPlacement(54f, 0.75f, 0f, -1, 7f),
                new GuardPlacement(64f, 0.75f, 2.5f, -1, 6.5f)
            };

            data.key = new Placement(37f, 4f);
            data.gate = new Placement(70f, 0f);
            return data;
        }

        static LevelData BuildLevel3()
        {
            LevelData data = new LevelData();
            data.sceneName = "Level3_Vault";
            data.index = 2;
            data.width = 46f;
            data.playerStart = new Vector2(3f, 10.6f);
            data.boundsMin = new Vector2(-4f, -3f);
            data.boundsMax = new Vector2(50f, 16f);
            data.cameraColor = new Color(0.02f, 0.03f, 0.05f, 1f);
            data.globalLightColor = new Color(0.5f, 0.56f, 0.8f, 1f);
            data.globalLightIntensity = 1.15f;
            data.bgFar = "bg_sanctum_far";
            data.bgMid = "bg_sanctum_mid";
            data.requiresKey = true;
            data.musicPath = GameConfig.Res.MusicSanctum;
            data.objective = "Take the vault key, then reach the vault door";

            data.blocks = new Block[]
            {
                new Block(0f, -1f, 46f, 1f, "floor_top", true, false),
                new Block(0f, -3f, 46f, 2f, "floor_mid", false, false),
                new Block(-1f, 0f, 1f, 16f, "wall", true, false),
                new Block(46f, 0f, 1f, 16f, "wall", true, false),

                new Block(0f, 9.4f, 9f, 0.6f, "ledge", true, false),
                new Block(11f, 8.4f, 8f, 0.6f, "ledge", true, false),
                new Block(21f, 7.4f, 8f, 0.6f, "ledge", true, false),
                new Block(11f, 6.4f, 8f, 0.6f, "ledge", true, false),
                new Block(21f, 5.4f, 10f, 0.6f, "ledge", true, false),
                new Block(11f, 4.4f, 10f, 0.6f, "ledge", true, false),
                new Block(23f, 3.4f, 12f, 0.6f, "ledge", true, false),

                // ladders back up: floor to the wide bottom landing, floor to the start platform
                new Block(22.2f, 0f, 0.8f, 4f, "ladder", true, true),
                new Block(0f, 0f, 0.8f, 9.4f, "ladder", true, true)
            };

            data.torches = new Placement[]
            {
                new Placement(2f, 11.75f),
                new Placement(13f, 10.75f),
                new Placement(23f, 9.75f),
                new Placement(13f, 8.75f),
                new Placement(23f, 7.75f),
                new Placement(13f, 6.75f),
                new Placement(25f, 5.75f),
                new Placement(30f, 1.75f),
                new Placement(40f, 1.75f)
            };

            data.sigils = new Placement[]
            {
                new Placement(4.5f, 11.2f),
                new Placement(15f, 10.2f),
                new Placement(25f, 9.2f),
                new Placement(15f, 8.2f),
                new Placement(29f, 5.2f)
            };

            data.decor = new Placement[]
            {
                new Placement(6f, 10.6f),
                new Placement(17f, 9.4f),
                new Placement(27f, 8.4f),
                new Placement(17f, 7.4f),
                new Placement(27f, 6.4f),
                new Placement(17f, 5.4f),
                new Placement(33f, 1.6f)
            };

            data.guards = new GuardPlacement[]
            {
                new GuardPlacement(15f, 9.75f, 2f, 1, 5.5f),
                new GuardPlacement(25f, 8.75f, 2f, -1, 5.5f),
                new GuardPlacement(26f, 6.75f, 2f, 1, 5.5f),
                new GuardPlacement(20f, 0.75f, 3f, 1, 6f)
            };

            data.key = new Placement(16f, 6.2f);
            data.gate = new Placement(42f, 0f);
            return data;
        }

        // ---------------------------------------------------------------- level scene
        static GameObject NewChild(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        static void BuildLevelScene(LevelData data)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // The whole level lives under one root named after the scene, the way the lab lays it out.
            GameObject levelRoot = new GameObject(data.sceneName);
            GameObject wallsRoot = NewChild("walls", levelRoot.transform);
            GameObject shootersRoot = NewChild("shooters", levelRoot.transform);
            GameObject decorationRoot = NewChild("decoration", levelRoot.transform);
            GameObject spawnersRoot = NewChild("spawners", levelRoot.transform);
            GameObject collectiblesRoot = NewChild("collectibles", levelRoot.transform);
            GameObject exitRoot = NewChild("exit", levelRoot.transform);

            Camera camera = MakeCamera(new Vector3(data.playerStart.x, data.playerStart.y + 1.4f, -10f), 5.6f, data.cameraColor);
            camera.transform.SetParent(levelRoot.transform, true);

            CameraFollow follow = camera.gameObject.AddComponent<CameraFollow>();
            follow.offset = new Vector2(0f, 1.4f);
            follow.useBounds = true;
            follow.minBounds = data.boundsMin;
            follow.maxBounds = data.boundsMax;

            GameObject globalLight = NewChild("GlobalLight", levelRoot.transform);
            AddGlobalLight(globalLight, data.globalLightColor, data.globalLightIntensity);

            MakeBackgroundLayer("BG_Far", S(data.bgFar), data.width, 6f, 0.18f, 0, camera.transform);
            MakeBackgroundLayer("BG_Mid", S(data.bgMid), data.width, 5f, 0.42f, 5, camera.transform);

            for (int i = 0; i < data.blocks.Length; i++)
            {
                Block block = data.blocks[i];
                MakeBlock(wallsRoot.transform, Tile(block.tile), block, block.climbable ? 6 : 4);
            }

            for (int i = 0; i < data.decor.Length; i++)
            {
                Sprite decorSprite = (i % 2 == 0) ? Tile("crystal") : Tile("crate");
                if (decorSprite == null) decorSprite = Tile("crate");
                MakeDecor(decorationRoot.transform, decorSprite, data.decor[i], 5);
            }

            for (int i = 0; i < data.torches.Length; i++)
            {
                SpawnNamed("Torch", new Vector3(data.torches[i].x, data.torches[i].y, 0f), decorationRoot.transform, i + 1);
            }

            for (int i = 0; i < data.sigils.Length; i++)
            {
                SpawnNamed("Sigil", new Vector3(data.sigils[i].x, data.sigils[i].y, 0f), collectiblesRoot.transform, i + 1);
                NewChild("spawner sigil " + (i + 1), spawnersRoot.transform)
                    .transform.position = new Vector3(data.sigils[i].x, data.sigils[i].y, 0f);
            }

            if (data.key != null)
            {
                SpawnNamed("GateKey", new Vector3(data.key.x, data.key.y, 0f), collectiblesRoot.transform, 1);
            }

            GameObject gateObject = InstantiatePrefab("ExitGate", new Vector3(data.gate.x, data.gate.y, 0f), exitRoot.transform);

            GameObject playerObject = InstantiatePrefab("Player", new Vector3(data.playerStart.x, data.playerStart.y, 0f), levelRoot.transform);
            if (playerObject != null) playerObject.name = "player";
            PlayerHealth health = playerObject != null ? playerObject.GetComponent<PlayerHealth>() : null;
            PlayerController controller = playerObject != null ? playerObject.GetComponent<PlayerController>() : null;

            for (int i = 0; i < data.guards.Length; i++)
            {
                GuardPlacement placement = data.guards[i];
                GameObject guardObject = SpawnNamed("Guard", new Vector3(placement.x, placement.y, 0f), shootersRoot.transform, i + 1);
                NewChild("spawner enemy " + (i + 1), spawnersRoot.transform)
                    .transform.position = new Vector3(placement.x, placement.y, 0f);
                if (guardObject == null) continue;

                Guard guard = guardObject.GetComponent<Guard>();
                if (guard == null) continue;

                guard.patrolRange = placement.patrol;
                guard.startFacing = placement.facing;
                guard.viewDistance = placement.view;
                PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
            }

            GameObject respawn = NewChild("RespawnPoint", levelRoot.transform);
            respawn.transform.position = new Vector3(data.playerStart.x, data.playerStart.y, 0f);

            GameObject hudObject = InstantiatePrefab("HUD", Vector3.zero, levelRoot.transform);
            if (hudObject != null) hudObject.name = "Canvas";
            InstantiatePrefab("PauseMenu", Vector3.zero, levelRoot.transform);
            MakeFadeCanvas(levelRoot.transform);
            NewEventSystem();
            MakeManagers(levelRoot.transform, true, data.index);

            LevelManager levelManager = Object.FindObjectOfType<LevelManager>();
            if (levelManager != null)
            {
                levelManager.levelIndex = data.index;
                levelManager.totalSigils = data.sigils.Length;
                levelManager.requiresKey = data.requiresKey;
                levelManager.killY = -14f;
                levelManager.player = health;
                levelManager.controller = controller;
                levelManager.respawnPoint = respawn.transform;
            }

            GameManager manager = Object.FindObjectOfType<GameManager>();
            if (manager != null)
            {
                manager.pauseMenu = Object.FindObjectOfType<PauseMenuUI>();
                manager.screenFader = Object.FindObjectOfType<ScreenFader>();
            }

            SaveScene(data.sceneName);
        }

        // ---------------------------------------------------------------- main menu
        static void BuildMainMenuScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Camera camera = MakeCamera(new Vector3(0f, 3f, -10f), 5.6f, new Color(0.03f, 0.03f, 0.06f, 1f));

            Sprite bg = S("bg_court_far");
            GameObject background = new GameObject("BG");
            SpriteRenderer renderer = background.AddComponent<SpriteRenderer>();
            renderer.sprite = bg;
            ApplySorting(renderer, GameConfig.Sorting.Background, 0);
            background.transform.position = new Vector3(0f, 3f, 5f);
            background.transform.localScale = new Vector3(0.85f, 0.85f, 1f);

            GameObject vignetteObject = new GameObject("Vignette");
            SpriteRenderer vignetteRenderer = vignetteObject.AddComponent<SpriteRenderer>();
            vignetteRenderer.sprite = S("vignette");
            ApplySorting(vignetteRenderer, GameConfig.Sorting.Foreground, 90);
            vignetteObject.transform.position = new Vector3(0f, 3f, 4f);
            vignetteObject.transform.localScale = new Vector3(2.6f, 1.5f, 1f);

            GameObject uiRoot = new GameObject("UI");
            GameObject canvas = NewCanvasRoot("MenuCanvas");
            canvas.transform.SetParent(uiRoot.transform, false);
            MainMenuUI menu = canvas.AddComponent<MainMenuUI>();

            Text title = NewText("Title", canvas.transform, "DUSKBLADE", 132, TextGold, TextAnchor.MiddleCenter);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(1400f, 170f));

            Text subtitle = NewText("Subtitle", canvas.transform, "Slip through the temple. Leave no trace.", 42, TextLight, TextAnchor.MiddleCenter);
            Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -300f), new Vector2(1400f, 70f));

            NewButton("StartButton", canvas.transform, "START", MenuAction.StartGame, new Vector2(460f, 92f), new Vector2(0f, 30f), 44);
            NewButton("HowToButton", canvas.transform, "HOW TO PLAY", MenuAction.HowTo, new Vector2(460f, 92f), new Vector2(0f, -90f), 44);
            NewButton("QuitButton", canvas.transform, "QUIT", MenuAction.Quit, new Vector2(460f, 92f), new Vector2(0f, -210f), 44);

            GameObject howTo = new GameObject("HowToPanel", typeof(RectTransform));
            howTo.transform.SetParent(canvas.transform, false);
            RectTransform howToRect = howTo.GetComponent<RectTransform>();
            Place(howToRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 720f));

            Image howToBg = NewImage("Panel", howTo.transform, S("panel"), new Color(1f, 1f, 1f, 0.97f));
            Stretch(howToBg.rectTransform);
            howToBg.raycastTarget = true;

            Text controls = NewText("Controls", howTo.transform,
                "MOVE      A / D  or  Left / Right\n" +
                "JUMP      W  or  Up\n" +
                "SNEAK     hold Ctrl or S\n" +
                "CLIMB     hold toward a vine wall and press W\n" +
                "DAGGER    Space, Left Mouse or F\n" +
                "TAKEDOWN  E  (behind an unaware guard)\n" +
                "PAUSE     Esc\n\n" +
                "Stay in shadow. Guards cannot see far in the dark.",
                34, TextLight, TextAnchor.MiddleLeft);
            Stretch(controls.rectTransform, 60f);

            NewButton("HowToBackButton", howTo.transform, "BACK   (Esc)", MenuAction.HowTo,
                new Vector2(380f, 86f), new Vector2(0f, -280f), 36);

            menu.howToPanel = howTo;
            howTo.SetActive(false);

            MakeFadeCanvas(uiRoot.transform);
            NewEventSystem();
            MakeManagers(null, false, 0);

            SaveScene("MainMenu");
        }

        // ---------------------------------------------------------------- win / lose
        static void BuildEndScene(bool win)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            MakeCamera(new Vector3(0f, 3f, -10f), 5.6f, new Color(0.02f, 0.02f, 0.04f, 1f));

            GameObject background = new GameObject("BG");
            SpriteRenderer renderer = background.AddComponent<SpriteRenderer>();
            renderer.sprite = S(win ? "bg_court_far" : "bg_sanctum_far");
            renderer.color = win ? new Color(1f, 1f, 1f, 1f) : new Color(0.7f, 0.4f, 0.4f, 1f);
            ApplySorting(renderer, GameConfig.Sorting.Background, 0);
            background.transform.position = new Vector3(0f, 3f, 5f);
            background.transform.localScale = new Vector3(0.85f, 0.85f, 1f);

            GameObject uiRoot = new GameObject("UI");
            GameObject canvas = NewCanvasRoot("EndCanvas");
            canvas.transform.SetParent(uiRoot.transform, false);
            EndScreenUI endScreen = canvas.AddComponent<EndScreenUI>();
            endScreen.winScreen = win;

            Text title = NewText("Title", canvas.transform, win ? "THE DEED IS DONE" : "YOU WERE SEEN", 108,
                win ? TextGold : new Color(0.95f, 0.4f, 0.4f, 1f), TextAnchor.MiddleCenter);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -180f), new Vector2(1500f, 140f));
            endScreen.titleText = title;

            Text stats = NewText("Stats", canvas.transform, "", 38, TextLight, TextAnchor.MiddleCenter);
            Place(stats.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(900f, 260f));
            endScreen.statsText = stats;

            if (win)
            {
                Button next = NewButton("NextButton", canvas.transform, "NEXT LEVEL", MenuAction.NextLevel,
                    new Vector2(460f, 92f), new Vector2(0f, -160f), 40);
                endScreen.nextButton = next;
                NewButton("ReplayButton", canvas.transform, "PLAY AGAIN", MenuAction.Replay,
                    new Vector2(460f, 92f), new Vector2(0f, -270f), 40);
                NewButton("MenuButton", canvas.transform, "MAIN MENU", MenuAction.MainMenu,
                    new Vector2(460f, 92f), new Vector2(0f, -380f), 40);
            }
            else
            {
                NewButton("RetryButton", canvas.transform, "RETRY", MenuAction.Replay,
                    new Vector2(460f, 92f), new Vector2(0f, -160f), 40);
                NewButton("MenuButton", canvas.transform, "MAIN MENU", MenuAction.MainMenu,
                    new Vector2(460f, 92f), new Vector2(0f, -270f), 40);
            }

            MakeFadeCanvas(uiRoot.transform);
            NewEventSystem();
            MakeManagers(null, false, 0);

            SaveScene(win ? "WinScreen" : "LoseScreen");
        }

        static void SaveScene(string name)
        {
            EnsureFolder(SceneDir);
            string path = SceneDir + "/" + name + ".unity";
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), path);
        }
    }
}
