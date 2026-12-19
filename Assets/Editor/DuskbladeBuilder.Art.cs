using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Duskblade.EditorTools
{
    /// <summary>Sprite import, sprite-sheet slicing, materials, animation clips and animator controllers.</summary>
    public static partial class DuskbladeBuilder
    {
        // ---------------------------------------------------------------- lookup helpers
        static Sprite S(string key)
        {
            Sprite s;
            if (art.TryGetValue(key, out s) && s != null) return s;
            Debug.LogError("[Duskblade] Missing sprite '" + key + "'. Re-run Tools > Duskblade > 1. Build Everything.");
            return null;
        }

        static Sprite Tile(string name)
        {
            return S("tile:" + name);
        }

        static Sprite[] Frames(params string[] keys)
        {
            Sprite[] result = new Sprite[keys.Length];
            for (int i = 0; i < keys.Length; i++) result[i] = S(keys[i]);
            return result;
        }

        // ---------------------------------------------------------------- import
        static void ImportAllArt()
        {
            art.Clear();

            string[] folders = { "Characters", "Enemies", "Collectibles", "Projectiles", "Environment", "UI", "Particles" };
            for (int f = 0; f < folders.Length; f++)
            {
                string dir = ArtDir + "/" + folders[f];
                if (!Directory.Exists(dir)) continue;

                string[] files = Directory.GetFiles(dir, "*.png");
                for (int i = 0; i < files.Length; i++)
                {
                    string path = files[i].Replace('\\', '/');
                    if (path.EndsWith("tileset.png")) continue;
                    ImportSingleSprite(path);
                }
            }

            SliceTileset();
        }

        static void ImportSingleSprite(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(path) as TextureImporter;
            }
            if (importer == null)
            {
                Debug.LogError("[Duskblade] Could not import " + path);
                return;
            }

            string file = Path.GetFileNameWithoutExtension(path);
            Vector2 pivot = new Vector2(0.5f, 0.5f);
            Vector4 border = Vector4.zero;

            if (file == "vision_cone") pivot = new Vector2(0f, 0.5f);
            if (file == "panel" || file == "panel_gold" || file.StartsWith("button_")) border = new Vector4(12f, 12f, 12f, 12f);
            if (file == "floor_top" || file == "floor_mid" || file == "block" || file == "ledge" || file == "wall")
                border = new Vector4(8f, 8f, 8f, 8f);

            // UI panels are imported at 100 pixels per unit so their 9-slice border
            // lands on 12 real pixels; world sprites stay at 32.
            bool uiSprite = file.StartsWith("panel") || file.StartsWith("button_")
                            || file.StartsWith("heart_") || file == "sigil_icon" || file == "key_icon";
            float pixelsPerUnit = uiSprite ? 100f : PPU;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.wrapMode = TextureWrapMode.Clamp;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteBorder = border;
            settings.filterMode = FilterMode.Point;
            settings.mipmapEnabled = false;
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogError("[Duskblade] No sprite produced for " + path);
            else art[file] = sprite;
        }

        static readonly string[] TileNames =
        {
            "floor_top", "floor_mid", "wall", "ledge", "block", "vines", "torch", "pillar",
            "gate_top", "gate_bottom", "statue", "rug", "crystal", "crate", "stone", "stone2", "ladder"
        };

        static void SliceTileset()
        {
            string path = ArtDir + "/Environment/tileset.png";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(path) as TextureImporter;
            }
            if (importer == null)
            {
                Debug.LogError("[Duskblade] Could not import the tileset.");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PPU;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.wrapMode = TextureWrapMode.Clamp;

            int columns = 8;
            int cell = 32;
            int height = 256;

            List<SpriteMetaData> metas = new List<SpriteMetaData>();
            for (int i = 0; i < TileNames.Length; i++)
            {
                int col = i % columns;
                int row = i / columns;

                SpriteMetaData meta = new SpriteMetaData();
                meta.name = TileNames[i];
                meta.rect = new Rect(col * cell, height - (row + 1) * cell, cell, cell);
                meta.alignment = (int)SpriteAlignment.Center;
                meta.pivot = new Vector2(0.5f, 0.5f);
                meta.border = Vector4.zero;
                metas.Add(meta);
            }

            importer.spritesheet = metas.ToArray();
            importer.SaveAndReimport();

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < assets.Length; i++)
            {
                Sprite sprite = assets[i] as Sprite;
                if (sprite == null) continue;
                art["tile:" + sprite.name] = sprite;
            }

            if (!art.ContainsKey("tile:floor_top"))
            {
                Debug.LogError("[Duskblade] Tileset slicing did not produce sprites.");
            }
        }

        // ---------------------------------------------------------------- materials
        public static Material ParticleGlow { get; private set; }
        public static Material ParticleSpark { get; private set; }
        public static Material ParticleSmoke { get; private set; }
        public static Material GlowSprite { get; private set; }
        public static Material ParticleMaterial { get { return ParticleGlow; } }

        static Shader particleShader;

        static void BuildMaterials()
        {
            particleShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (particleShader == null) particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleShader == null) particleShader = Shader.Find("Sprites/Default");

            if (particleShader == null)
            {
                Debug.LogWarning("[Duskblade] No usable particle shader found - particles will look like plain squares.");
                return;
            }

            ParticleGlow = MakeParticleMaterial("ParticleGlow", S("soft_glow"));
            // No star texture anywhere: every burst uses the soft round glow so nothing reads as a white star.
            ParticleSpark = MakeParticleMaterial("ParticleSpark", S("soft_glow"));
            GlowSprite = MakeParticleMaterial("GlowSprite", S("glow_radial"));
            ParticleSmoke = MakeParticleMaterial("ParticleSmoke", S("smoke"));
        }

        static Material MakeParticleMaterial(string name, Sprite sprite)
        {
            string path = MatDir + "/" + name + ".mat";
            AssetDatabase.DeleteAsset(path);

            Material material = new Material(particleShader);
            material.name = name;
            if (sprite != null) material.mainTexture = sprite.texture;

            AssetDatabase.CreateAsset(material, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        // ---------------------------------------------------------------- clips
        static AnimationClip MakeClip(string name, Sprite[] frames, float fps, bool loop)
        {
            string path = ClipDir + "/" + name + ".anim";
            AssetDatabase.DeleteAsset(path);

            AnimationClip clip = new AnimationClip();
            clip.frameRate = fps;

            EditorCurveBinding binding = new EditorCurveBinding();
            binding.type = typeof(SpriteRenderer);
            binding.propertyName = "m_Sprite";
            binding.path = "";

            ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                keys[i] = new ObjectReferenceKeyframe();
                keys[i].time = i / fps;
                keys[i].value = frames[i];
            }
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AssetDatabase.CreateAsset(clip, path);
            return AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        }

        static void BuildAnimationClips()
        {
            EnsureFolder(ClipDir);

            MakeClip("player_idle", Frames("assassin_idle_0", "assassin_idle_1", "assassin_idle_2", "assassin_idle_3"), 8f, true);
            MakeClip("player_run", Frames("assassin_run_0", "assassin_run_1", "assassin_run_2", "assassin_run_3", "assassin_run_4", "assassin_run_5"), 12f, true);
            MakeClip("player_jump", Frames("assassin_jump_0", "assassin_jump_1"), 8f, true);
            MakeClip("player_fall", Frames("assassin_fall_0", "assassin_fall_1"), 8f, true);
            MakeClip("player_crouch", Frames("assassin_crouch_0", "assassin_crouch_1", "assassin_crouch_2", "assassin_crouch_3"), 8f, true);
            MakeClip("player_climb", Frames("assassin_climb_0", "assassin_climb_1", "assassin_climb_2", "assassin_climb_3"), 8f, true);
            MakeClip("player_hurt", Frames("assassin_hurt_0"), 8f, false);
            MakeClip("player_takedown", Frames("assassin_takedown_0"), 8f, false);

            MakeClip("guard_idle", Frames("guard_idle_0", "guard_idle_1"), 4f, true);
            MakeClip("guard_walk", Frames("guard_walk_0", "guard_walk_1", "guard_walk_2", "guard_walk_3", "guard_walk_4", "guard_walk_5"), 10f, true);
            MakeClip("guard_alert", Frames("guard_alert_0", "guard_alert_1"), 8f, true);
            MakeClip("guard_attack", Frames("guard_attack_0", "guard_attack_1"), 10f, true);

            MakeClip("sigil_float", Frames("sigil_0", "sigil_1", "sigil_2", "sigil_3", "sigil_4", "sigil_5"), 10f, true);
            MakeClip("key_float", Frames("key_0", "key_1", "key_2", "key_3"), 8f, true);
        }

        // ---------------------------------------------------------------- animators
        static AnimatorState AddState(AnimatorStateMachine machine, string name, string clipName, Vector3 position)
        {
            AnimatorState state = machine.AddState(name, position);
            state.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipDir + "/" + clipName + ".anim");
            return state;
        }

        static AnimatorStateTransition Link(AnimatorState from, AnimatorState to)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = 0.05f;
            t.hasFixedDuration = true;
            return t;
        }

        static AnimatorStateTransition LinkAny(AnimatorStateMachine machine, AnimatorState to)
        {
            AnimatorStateTransition t = machine.AddAnyStateTransition(to);
            t.hasExitTime = false;
            t.duration = 0.03f;
            t.hasFixedDuration = true;
            t.canTransitionToSelf = false;
            return t;
        }

        static AnimatorController NewController(string name)
        {
            string path = AnimDir + "/" + name + ".controller";
            AssetDatabase.DeleteAsset(path);
            return AnimatorController.CreateAnimatorControllerAtPath(path);
        }

        static void BuildAnimatorControllers()
        {
            EnsureFolder(AnimDir);
            BuildPlayerController();
            BuildGuardController();
            BuildSingleStateController("Sigil", "sigil_float");
            BuildSingleStateController("GateKey", "key_float");
        }

        static void BuildPlayerController()
        {
            AnimatorController controller = NewController("Player");
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Climbing", AnimatorControllerParameterType.Bool);
            controller.AddParameter("VelocityY", AnimatorControllerParameterType.Float);
            controller.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Takedown", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            AnimatorState idle = AddState(machine, "Idle", "player_idle", new Vector3(260f, 0f, 0f));
            AnimatorState run = AddState(machine, "Run", "player_run", new Vector3(260f, 80f, 0f));
            AnimatorState jump = AddState(machine, "Jump", "player_jump", new Vector3(520f, 120f, 0f));
            AnimatorState fall = AddState(machine, "Fall", "player_fall", new Vector3(520f, 40f, 0f));
            AnimatorState crouch = AddState(machine, "Crouch", "player_crouch", new Vector3(260f, -80f, 0f));
            AnimatorState climb = AddState(machine, "Climb", "player_climb", new Vector3(520f, -80f, 0f));
            AnimatorState hurt = AddState(machine, "Hurt", "player_hurt", new Vector3(780f, 80f, 0f));
            AnimatorState takedown = AddState(machine, "Takedown", "player_takedown", new Vector3(780f, -40f, 0f));

            machine.defaultState = idle;

            AnimatorStateTransition t;

            t = Link(idle, run);
            t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

            t = Link(run, idle);
            t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            t = Link(idle, jump);
            t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
            t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "VelocityY");

            t = Link(run, jump);
            t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
            t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "VelocityY");

            t = Link(idle, fall);
            t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
            t.AddCondition(AnimatorConditionMode.Less, -0.1f, "VelocityY");

            t = Link(run, fall);
            t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
            t.AddCondition(AnimatorConditionMode.Less, -0.1f, "VelocityY");

            t = Link(jump, fall);
            t.AddCondition(AnimatorConditionMode.Less, -0.1f, "VelocityY");

            t = Link(jump, idle);
            t.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            t = Link(jump, run);
            t.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

            t = Link(fall, idle);
            t.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            t = Link(fall, run);
            t.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

            t = LinkAny(machine, crouch);
            t.AddCondition(AnimatorConditionMode.If, 0f, "Crouch");
            t.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

            t = Link(crouch, idle);
            t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Crouch");

            t = LinkAny(machine, climb);
            t.AddCondition(AnimatorConditionMode.If, 0f, "Climbing");

            t = Link(climb, idle);
            t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Climbing");

            t = LinkAny(machine, hurt);
            t.AddCondition(AnimatorConditionMode.If, 0f, "Hurt");

            t = LinkAny(machine, takedown);
            t.AddCondition(AnimatorConditionMode.If, 0f, "Takedown");

            AnimatorStateTransition hurtOut = Link(hurt, idle);
            hurtOut.hasExitTime = true;
            hurtOut.exitTime = 0.8f;
            hurtOut.duration = 0.1f;

            AnimatorStateTransition takedownOut = Link(takedown, idle);
            takedownOut.hasExitTime = true;
            takedownOut.exitTime = 0.8f;
            takedownOut.duration = 0.1f;
        }

        static void BuildGuardController()
        {
            AnimatorController controller = NewController("Guard");
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Alert", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            AnimatorState idle = AddState(machine, "Idle", "guard_idle", new Vector3(260f, 0f, 0f));
            AnimatorState walk = AddState(machine, "Walk", "guard_walk", new Vector3(260f, 90f, 0f));
            AnimatorState alert = AddState(machine, "Alert", "guard_alert", new Vector3(520f, 90f, 0f));
            AnimatorState attack = AddState(machine, "Attack", "guard_attack", new Vector3(520f, -20f, 0f));

            machine.defaultState = idle;

            AnimatorStateTransition t;

            t = Link(idle, walk);
            t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

            t = Link(walk, idle);
            t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            t = Link(walk, alert);
            t.AddCondition(AnimatorConditionMode.If, 0f, "Alert");

            t = Link(idle, alert);
            t.AddCondition(AnimatorConditionMode.If, 0f, "Alert");

            t = Link(alert, walk);
            t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Alert");
            t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

            t = Link(alert, idle);
            t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Alert");
            t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            t = LinkAny(machine, attack);
            t.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

            AnimatorStateTransition back = Link(attack, walk);
            back.hasExitTime = true;
            back.exitTime = 0.8f;
        }

        static void BuildSingleStateController(string name, string clipName)
        {
            AnimatorController controller = NewController(name);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState state = AddState(machine, "Loop", clipName, new Vector3(300f, 100f, 0f));
            machine.defaultState = state;
        }
    }
}
