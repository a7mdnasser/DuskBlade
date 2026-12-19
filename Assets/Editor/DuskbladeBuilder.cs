using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Duskblade.EditorTools
{
    /// <summary>
    /// One-click project builder.
    /// Creates the sorting layers, the URP 2D render pipeline, imports the art with the right
    /// settings, builds every animation / animator / prefab / scene, and fills the Build Settings.
    ///
    /// Menu: Tools > Duskblade > 1. Build Everything
    /// </summary>
    public static partial class DuskbladeBuilder
    {
        public const string ArtDir = "Assets/Art";
        public const string PrefabDir = "Assets/Prefabs";
        public const string AnimDir = "Assets/Animations";
        public const string ClipDir = "Assets/Animations/Clips";
        public const string MatDir = "Assets/Materials";
        public const string SceneDir = "Assets/Scenes";
        public const string SettingsDir = "Assets/Settings";

        public const float PPU = 32f;

        static readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();

        // ---------------------------------------------------------------- menu
        [MenuItem("Tools/Duskblade/1. Build Everything", false, 0)]
        public static void BuildEverything()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EditorUtility.DisplayProgressBar("Duskblade", "Preparing folders and project settings...", 0.05f);
            try
            {
                EnsureFolders();
                ConfigurePlayerSettings();
                EnsureSortingLayers();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            bool urp = false;
            try
            {
                EditorUtility.DisplayProgressBar("Duskblade", "Checking the 2D render pipeline...", 0.1f);
                urp = EnsureUrpPipeline();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            try
            {
                EditorUtility.DisplayProgressBar("Duskblade", "Importing sprites and slicing the tileset...", 0.25f);
                ImportAllArt();
                BuildMaterials();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            try
            {
                EditorUtility.DisplayProgressBar("Duskblade", "Building animations...", 0.45f);
                BuildAnimationClips();
                BuildAnimatorControllers();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            try
            {
                EditorUtility.DisplayProgressBar("Duskblade", "Building prefabs...", 0.6f);
                BuildAllPrefabs();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            try
            {
                EditorUtility.DisplayProgressBar("Duskblade", "Building scenes...", 0.8f);
                BuildAllScenes();
                ConfigureBuildSettings();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(SceneDir + "/MainMenu.unity");

            Debug.Log("<b>[Duskblade] Build finished.</b> Press Play from the MainMenu scene. " +
                      (urp ? "2D lighting is active." : "2D lighting still needs the 4 manual clicks listed above."));
            EditorUtility.DisplayDialog("Duskblade",
                urp
                    ? "Project built successfully.\n\nThe MainMenu scene is now open. Press Play to test the game."
                    : "Project built, but the 2D render pipeline could not be created automatically.\n\n" +
                      "See the Console for the 4 manual clicks. Without them the game runs but has no 2D lights.",
                "OK");
        }

        [MenuItem("Tools/Duskblade/2. Verify Project", false, 20)]
        public static void VerifyProject()
        {
            int problems = 0;

            if (EditorBuildSettings.scenes.Length < 6)
            {
                Debug.LogError("[Duskblade] Build Settings should contain 6 scenes. Run '1. Build Everything'.");
                problems++;
            }

            if (!Is2DPipelineActive())
            {
                Debug.LogWarning("[Duskblade] No URP 2D pipeline is active - 2D lights will not render. See the manual steps.");
                problems++;
            }

            string[] prefabs = { "Player", "Guard", "Dagger", "Sigil", "GateKey", "Torch", "ExitGate", "HUD", "PauseMenu" };
            for (int i = 0; i < prefabs.Length; i++)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + prefabs[i] + ".prefab") == null)
                {
                    Debug.LogError("[Duskblade] Missing prefab: " + prefabs[i]);
                    problems++;
                }
            }

            string[] scenes = { "MainMenu", "Level1_Court", "Level2_Sanctum", "Level3_Vault", "WinScreen", "LoseScreen" };
            for (int i = 0; i < scenes.Length; i++)
            {
                if (AssetDatabase.LoadAssetAtPath<Object>(SceneDir + "/" + scenes[i] + ".unity") == null)
                {
                    Debug.LogError("[Duskblade] Missing scene: " + scenes[i]);
                    problems++;
                }
            }

            if (problems == 0) Debug.Log("<b>[Duskblade] Verify: everything is in place.</b>");
            else Debug.LogWarning("[Duskblade] Verify finished with " + problems + " problem(s).");
        }

        // ---------------------------------------------------------------- folders
        static void EnsureFolders()
        {
            EnsureFolder(ArtDir);
            EnsureFolder(PrefabDir);
            EnsureFolder(AnimDir);
            EnsureFolder(ClipDir);
            EnsureFolder(MatDir);
            EnsureFolder(SceneDir);
            EnsureFolder(SettingsDir);
        }

        public static void EnsureFolder(string path)
        {
            if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) return;
            if (path.IndexOf('/') < 0) return;

            string parent = path.Substring(0, path.LastIndexOf('/'));
            string name = path.Substring(path.LastIndexOf('/') + 1);
            EnsureFolder(parent);
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, name);
        }

        // ---------------------------------------------------------------- player settings
        static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "Ahmed Nasser";
            PlayerSettings.productName = "Duskblade";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
        }

        // ---------------------------------------------------------------- sorting layers
        static void EnsureSortingLayers()
        {
            string[] wanted =
            {
                GameConfig.Sorting.Background,
                GameConfig.Sorting.Midground,
                GameConfig.Sorting.Ground,
                GameConfig.Sorting.Props,
                GameConfig.Sorting.Characters,
                GameConfig.Sorting.Effects,
                GameConfig.Sorting.Foreground
            };

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                Debug.LogWarning("[Duskblade] Could not open TagManager.asset - sorting layers unchanged.");
                return;
            }

            SerializedObject tagManager = new SerializedObject(assets[0]);
            SerializedProperty layers = tagManager.FindProperty("m_SortingLayers");
            if (layers == null)
            {
                Debug.LogWarning("[Duskblade] m_SortingLayers not found - sorting layers unchanged.");
                return;
            }

            for (int w = 0; w < wanted.Length; w++)
            {
                if (HasSortingLayer(layers, wanted[w])) continue;

                layers.InsertArrayElementAtIndex(layers.arraySize);
                SerializedProperty element = layers.GetArrayElementAtIndex(layers.arraySize - 1);
                element.FindPropertyRelative("name").stringValue = wanted[w];
                SerializedProperty id = element.FindPropertyRelative("uniqueID");
                if (id != null) id.intValue = Mathf.Abs(wanted[w].GetHashCode());
                SerializedProperty locked = element.FindPropertyRelative("locked");
                if (locked != null) locked.boolValue = false;
            }

            tagManager.ApplyModifiedProperties();
        }

        static bool HasSortingLayer(SerializedProperty layers, string name)
        {
            for (int i = 0; i < layers.arraySize; i++)
            {
                SerializedProperty element = layers.GetArrayElementAtIndex(i);
                SerializedProperty n = element.FindPropertyRelative("name");
                if (n != null && n.stringValue == name) return true;
            }
            return false;
        }

        public static bool SortingLayerExists(string name)
        {
            SortingLayer[] layers = SortingLayer.layers;
            for (int i = 0; i < layers.Length; i++)
            {
                if (layers[i].name == name) return true;
            }
            return false;
        }

        public static void ApplySorting(Renderer renderer, string layerName, int order)
        {
            if (renderer == null) return;
            if (SortingLayerExists(layerName)) renderer.sortingLayerName = layerName;
            renderer.sortingOrder = order;
        }

        // ---------------------------------------------------------------- URP 2D pipeline
        public static bool Is2DPipelineActive()
        {
            RenderPipelineAsset asset = GraphicsSettings.defaultRenderPipeline;
            if (asset == null) return false;

            SerializedObject so = new SerializedObject(asset);
            SerializedProperty list = so.FindProperty("m_RendererDataList");
            if (list == null || list.arraySize == 0) return false;

            Object data = list.GetArrayElementAtIndex(0).objectReferenceValue;
            return data != null && data.GetType().Name.Contains("Renderer2D");
        }

        static bool EnsureUrpPipeline()
        {
            if (Is2DPipelineActive())
            {
                Debug.Log("[Duskblade] URP 2D pipeline already active.");
                return true;
            }

            if (GraphicsSettings.defaultRenderPipeline != null)
            {
                Debug.LogWarning("[Duskblade] A render pipeline is assigned but it is not the 2D renderer. " +
                                 "Assign a URP asset created with 'Create > Rendering > URP Asset (with 2D Renderer)'.");
                return false;
            }

            Object rendererData = null;
            Object pipelineAsset = null;

            try
            {
                System.Type dataType = FindType("UnityEngine.Rendering.Universal.Renderer2DData");
                System.Type assetType = FindType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset");

                if (dataType != null && assetType != null)
                {
                    rendererData = ScriptableObject.CreateInstance(dataType);
                    if (rendererData != null)
                    {
                        string dataPath = SettingsDir + "/Duskblade2DRenderer.asset";
                        AssetDatabase.DeleteAsset(dataPath);
                        AssetDatabase.CreateAsset(rendererData, dataPath);
                        ReloadRendererResources(rendererData);
                        EditorUtility.SetDirty(rendererData);
                        AssetDatabase.SaveAssets();

                        MethodInfo create = null;
                        MethodInfo[] candidates = assetType.GetMethods(
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

                        for (int i = 0; i < candidates.Length; i++)
                        {
                            if (candidates[i].Name != "Create") continue;
                            if (candidates[i].GetParameters().Length > 1) continue;
                            if (create == null || candidates[i].GetParameters().Length == 1) create = candidates[i];
                        }

                        if (create != null)
                        {
                            ParameterInfo[] ps = create.GetParameters();
                            object[] args = new object[ps.Length];
                            for (int i = 0; i < ps.Length; i++) args[i] = rendererData;

                            pipelineAsset = create.Invoke(null, args) as Object;
                        }
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Duskblade] Automatic URP setup failed: " + e.Message);
            }

            if (pipelineAsset != null)
            {
                string pipePath = SettingsDir + "/DuskbladeURP.asset";
                AssetDatabase.DeleteAsset(pipePath);
                AssetDatabase.CreateAsset(pipelineAsset, pipePath);
                AssetDatabase.SaveAssets();

                GraphicsSettings.defaultRenderPipeline = pipelineAsset as RenderPipelineAsset;

                string[] qualityNames = QualitySettings.names;
                int current = QualitySettings.GetQualityLevel();
                for (int i = 0; i < qualityNames.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = pipelineAsset as RenderPipelineAsset;
                }
                QualitySettings.SetQualityLevel(current, false);

                AssetDatabase.SaveAssets();

                if (Is2DPipelineActive() && RendererDataHasShaders(rendererData))
                {
                    Debug.Log("[Duskblade] Created a URP 2D render pipeline at " + pipePath + ".");
                    if (!RendererShadersWereChecked(rendererData))
                    {
                        Debug.LogWarning("[Duskblade] The 2D renderer was created but its shaders could not be " +
                                         "verified on this Unity version. If the game renders black or pink, delete " +
                                         "Assets/Settings and follow ASSEMBLY_GUIDE.md section 5.");
                    }
                    return true;
                }

                Debug.LogWarning("[Duskblade] The generated 2D renderer is incomplete, so it was removed again.");
                GraphicsSettings.defaultRenderPipeline = null;
                AssetDatabase.DeleteAsset(pipePath);
                if (rendererData != null) AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(rendererData));
            }

            Debug.LogWarning(
                "<b>[Duskblade] 2D lights need one manual step (about 4 clicks):</b>\n" +
                "1. In the Project window right-click the Assets/Settings folder.\n" +
                "2. Create > Rendering > URP Asset (with 2D Renderer).\n" +
                "3. Edit > Project Settings > Graphics > set 'Default Render Pipeline' to the new asset.\n" +
                "4. Edit > Project Settings > Quality > set 'Render Pipeline Asset' to the same asset for every quality level.\n" +
                "Then run Tools > Duskblade > 1. Build Everything again.");
            return false;
        }

        static void ReloadRendererResources(Object rendererData)
        {
            try
            {
                System.Type reloader = FindType("UnityEditor.Rendering.ResourceReloader");
                if (reloader == null) return;

                MethodInfo[] methods = reloader.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                for (int i = 0; i < methods.Length; i++)
                {
                    if (methods[i].Name != "ReloadAllNullIn" && methods[i].Name != "TryReloadAllNullIn") continue;

                    ParameterInfo[] ps = methods[i].GetParameters();
                    if (ps.Length != 2) continue;

                    methods[i].Invoke(null, new object[] { rendererData, "Packages/com.unity.render-pipelines.universal" });
                    return;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Duskblade] Shader reload on the 2D renderer failed: " + e.Message);
            }
        }

        static bool RendererShadersWereChecked(Object rendererData)
        {
            if (rendererData == null) return false;
            SerializedObject so = new SerializedObject(rendererData);
            return so.FindProperty("m_Shaders") != null;
        }

        static bool RendererDataHasShaders(Object rendererData)
        {
            if (rendererData == null) return false;

            SerializedObject so = new SerializedObject(rendererData);
            SerializedProperty shaders = so.FindProperty("m_Shaders");
            if (shaders == null) return true; // nothing to check in this URP version

            int nulls = 0;
            SerializedProperty p = shaders.Copy();
            SerializedProperty end = p.GetEndProperty();
            while (p.NextVisible(true) && !SerializedProperty.EqualContents(p, end))
            {
                if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == null) nulls++;
            }
            return nulls == 0;
        }

        static System.Type FindType(string fullName)
        {
            Assembly[] assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                System.Type t = assemblies[i].GetType(fullName);
                if (t != null) return t;
            }
            return null;
        }

        // ---------------------------------------------------------------- build settings
        static void ConfigureBuildSettings()
        {
            string[] scenes =
            {
                SceneDir + "/MainMenu.unity",
                SceneDir + "/Level1_Court.unity",
                SceneDir + "/Level2_Sanctum.unity",
                SceneDir + "/Level3_Vault.unity",
                SceneDir + "/WinScreen.unity",
                SceneDir + "/LoseScreen.unity"
            };

            List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>();
            for (int i = 0; i < scenes.Length; i++)
            {
                if (AssetDatabase.LoadAssetAtPath<Object>(scenes[i]) == null)
                {
                    Debug.LogError("[Duskblade] Scene missing, cannot add to Build Settings: " + scenes[i]);
                    continue;
                }
                list.Add(new EditorBuildSettingsScene(scenes[i], true));
            }
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
