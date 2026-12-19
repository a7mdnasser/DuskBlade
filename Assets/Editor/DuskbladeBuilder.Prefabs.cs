using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Duskblade.EditorTools
{
    /// <summary>Particle helpers, 2D light helpers and every gameplay prefab.</summary>
    public static partial class DuskbladeBuilder
    {
        // ---------------------------------------------------------------- save helper
        static GameObject SavePrefab(GameObject root, string name)
        {
            EnsureFolder(PrefabDir);
            string path = PrefabDir + "/" + name + ".prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            if (prefab == null) Debug.LogError("[Duskblade] Could not save prefab " + name);
            return prefab;
        }

        static GameObject LoadPrefab(string name)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + name + ".prefab");
            if (prefab == null) Debug.LogError("[Duskblade] Prefab not found: " + name);
            return prefab;
        }

        // ---------------------------------------------------------------- lights
        static Light2D AddPointLight(GameObject go, Color color, float intensity, float outerRadius, float innerRadius)
        {
            Light2D light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightOuterRadius = outerRadius;
            light.pointLightInnerRadius = innerRadius;
            return light;
        }

        static Light2D AddGlobalLight(GameObject go, Color color, float intensity)
        {
            Light2D light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = color;
            light.intensity = intensity;
            return light;
        }

        // ---------------------------------------------------------------- particles
        static ParticleSystem MakeBurst(string name, Transform parent, Vector3 localPosition,
            int count, float lifetime, float speed, float size, Color color, float gravity,
            Material material, string layerName, int order, bool worldSpace)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = ps.main;
            main.duration = 0.4f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.75f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(color);
            main.gravityModifier = gravity;
            main.maxParticles = 300;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.283f);
            main.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)count) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;

            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.55f), new GradientAlphaKey(0f, 1f) });

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.15f));

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                if (material != null) renderer.sharedMaterial = material;
                ApplySorting(renderer, layerName, order);
            }

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        static ParticleSystem MakeAmbient(string name, Transform parent, Vector3 localPosition,
            float rate, float lifetime, float speed, float size, Color color, float gravity,
            Material material, string layerName, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = ps.main;
            main.duration = 3f;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(color);
            main.gravityModifier = gravity;
            main.maxParticles = 80;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = rate;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.08f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.25f), new GradientAlphaKey(0f, 1f) });

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                if (material != null) renderer.sharedMaterial = material;
                ApplySorting(renderer, layerName, order);
            }

            ps.Play();
            return ps;
        }

        // ---------------------------------------------------------------- all prefabs
        static void BuildAllPrefabs()
        {
            EnsureFolder(PrefabDir);


            BuildDaggerPrefab();
            BuildSigilPrefab();
            BuildGateKeyPrefab();
            BuildTorchPrefab();
            BuildPlayerPrefab();
            BuildGuardPrefab();
            BuildExitGatePrefab();

            BuildHUDPrefab();
            BuildPauseMenuPrefab();

            AssetDatabase.SaveAssets();
        }

        static void BuildEffectPrefab(string name, int count, float lifetime, float speed, float size,
            Color color, float gravity, Material material, float autoDestroyAfter)
        {
            GameObject root = new GameObject(name);
            MakeBurst("Burst", root.transform, Vector3.zero, count, lifetime, speed, size, color, gravity,
                material, GameConfig.Sorting.Effects, 20, true);

            AutoDestroy autoDestroy = root.AddComponent<AutoDestroy>();
            autoDestroy.lifetime = autoDestroyAfter;

            SavePrefab(root, name);
        }

        // ---------------------------------------------------------------- dagger
        static void BuildDaggerPrefab()
        {
            GameObject root = new GameObject("Dagger");

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = S("dagger");
            ApplySorting(renderer, GameConfig.Sorting.Effects, 12);

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.1f;
            collider.isTrigger = true;

            Dagger dagger = root.AddComponent<Dagger>();
            dagger.speed = 14f;
            dagger.lifetime = 2.5f;

            SavePrefab(root, "Dagger");
        }

        // ---------------------------------------------------------------- sigil
        static void BuildSigilPrefab()
        {
            GameObject root = new GameObject("Sigil");

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = S("sigil_0");
            renderer.color = new Color(0.55f, 0.95f, 1f, 1f);
            ApplySorting(renderer, GameConfig.Sorting.Props, 14);

            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimDir + "/Sigil.controller");

            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.32f;
            collider.isTrigger = true;

            Sigil sigil = root.AddComponent<Sigil>();

            SavePrefab(root, "Sigil");
        }

        // ---------------------------------------------------------------- gate key
        static void BuildGateKeyPrefab()
        {
            GameObject root = new GameObject("GateKey");

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = S("key_0");
            renderer.color = new Color(1f, 0.88f, 0.55f, 1f);
            ApplySorting(renderer, GameConfig.Sorting.Props, 14);

            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimDir + "/GateKey.controller");

            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.36f;
            collider.isTrigger = true;

            GateKey key = root.AddComponent<GateKey>();

            SavePrefab(root, "GateKey");
        }

        // ---------------------------------------------------------------- torch
        static void BuildTorchPrefab()
        {
            GameObject root = new GameObject("Torch");

            // A real lantern: a floor post with the lamp housing hanging on top of it.
            GameObject post = new GameObject("Post");
            post.transform.SetParent(root.transform, false);
            post.transform.localPosition = new Vector3(0f, -0.75f, 0f);
            SpriteRenderer postRenderer = post.AddComponent<SpriteRenderer>();
            postRenderer.sprite = S("lantern_post");
            ApplySorting(postRenderer, GameConfig.Sorting.Props, 9);

            GameObject flame = new GameObject("Lantern");
            flame.transform.SetParent(root.transform, false);
            flame.transform.localPosition = new Vector3(0f, 0.875f, 0f);
            SpriteRenderer renderer = flame.AddComponent<SpriteRenderer>();
            renderer.sprite = S("lantern_body");
            ApplySorting(renderer, GameConfig.Sorting.Props, 10);

            // Lantern halo only: a soft warm sprite glow behind the housing. No light, no particles.
            GameObject halo = new GameObject("Glow");
            halo.transform.SetParent(root.transform, false);
            halo.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            SpriteRenderer haloRenderer = halo.AddComponent<SpriteRenderer>();
            haloRenderer.sprite = S("glow_radial");
            haloRenderer.sharedMaterial = GlowSprite;
            haloRenderer.color = new Color(1f, 0.72f, 0.36f, 0.38f);
            halo.transform.localScale = new Vector3(3.4f, 3.4f, 1f);
            ApplySorting(haloRenderer, GameConfig.Sorting.Props, 8);

            Torch torch = root.AddComponent<Torch>();
            torch.radius = 4.6f;
            torch.intensity = 0.85f;

            SavePrefab(root, "Torch");
        }

        // ---------------------------------------------------------------- player
        static void BuildPlayerPrefab()
        {
            GameObject root = new GameObject("Player");

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = S("assassin_idle_0");
            ApplySorting(renderer, GameConfig.Sorting.Characters, 10);

            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimDir + "/Player.controller");
            animator.applyRootMotion = false;

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 3.6f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CapsuleCollider2D capsule = root.AddComponent<CapsuleCollider2D>();
            capsule.direction = CapsuleDirection2D.Vertical;
            capsule.size = new Vector2(0.55f, 1.15f);
            capsule.offset = new Vector2(0f, -0.05f);

            GameObject groundCheck = new GameObject("GroundCheck");
            groundCheck.transform.SetParent(root.transform, false);
            groundCheck.transform.localPosition = new Vector3(0f, -0.62f, 0f);

            // Daggers are spawned under this holder, then released into world space on launch.
            GameObject throwPoint = new GameObject("projectile holder");
            throwPoint.transform.SetParent(root.transform, false);
            throwPoint.transform.localPosition = new Vector3(0.45f, 0.05f, 0f);

            AudioSource audioSource = root.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;

            PlayerController controller = root.AddComponent<PlayerController>();
            controller.spriteRenderer = renderer;
            controller.animator = animator;
            controller.groundCheck = groundCheck.transform;
            controller.audioSource = audioSource;

            PlayerHealth health = root.AddComponent<PlayerHealth>();
            health.controller = controller;
            health.spriteRenderer = renderer;
            health.maxHearts = 3;

            PlayerStealth stealth = root.AddComponent<PlayerStealth>();
            stealth.controller = controller;

            PlayerCombat combat = root.AddComponent<PlayerCombat>();
            combat.controller = controller;
            combat.projectileHolder = throwPoint.transform;
            combat.daggerPrefab = LoadPrefab("Dagger");

            SavePrefab(root, "Player");
        }

        // ---------------------------------------------------------------- guard
        static void BuildGuardPrefab()
        {
            GameObject root = new GameObject("Guard");

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = S("guard_idle_0");
            ApplySorting(renderer, GameConfig.Sorting.Characters, 8);

            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimDir + "/Guard.controller");

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 3.6f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            BoxCollider2D box = root.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.6f, 1.3f);
            box.offset = new Vector2(0f, -0.02f);

            GameObject eye = new GameObject("Eye");
            eye.transform.SetParent(root.transform, false);
            eye.transform.localPosition = new Vector3(0f, 0.85f, 0f);

            GameObject cone = new GameObject("VisionCone");
            cone.transform.SetParent(root.transform, false);
            cone.transform.localPosition = new Vector3(0.15f, 0.85f, 0f);
            cone.transform.localScale = new Vector3(1.625f, 1.625f, 1f);

            SpriteRenderer coneRenderer = cone.AddComponent<SpriteRenderer>();
            coneRenderer.sprite = S("vision_cone");
            coneRenderer.color = new Color(1f, 0.94f, 0.72f, 0.6f);
            ApplySorting(coneRenderer, GameConfig.Sorting.Props, 40);

            VisionCone visionCone = cone.AddComponent<VisionCone>();
            visionCone.coneRenderer = coneRenderer;

            GameObject prompt = new GameObject("TakedownPrompt");
            prompt.transform.SetParent(root.transform, false);
            prompt.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            SpriteRenderer promptRenderer = prompt.AddComponent<SpriteRenderer>();
            promptRenderer.sprite = S("prompt_takedown");
            ApplySorting(promptRenderer, GameConfig.Sorting.Effects, 30);
            prompt.SetActive(false);

            Guard guard = root.AddComponent<Guard>();
            guard.animator = animator;
            guard.spriteRenderer = renderer;
            guard.visionCone = visionCone;
            guard.eye = eye.transform;
            guard.takedownPrompt = prompt;

            SavePrefab(root, "Guard");
        }

        // ---------------------------------------------------------------- exit gate
        static void BuildExitGatePrefab()
        {
            GameObject root = new GameObject("ExitGate");

            SpriteRenderer bottom = null;
            for (int i = 0; i < 3; i++)
            {
                GameObject part = new GameObject("GatePart" + i);
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = new Vector3(0f, 0.5f + i, 0f);

                SpriteRenderer partRenderer = part.AddComponent<SpriteRenderer>();
                partRenderer.sprite = i == 2 ? Tile("gate_top") : Tile("gate_bottom");
                ApplySorting(partRenderer, GameConfig.Sorting.Props, 2);
                if (i == 0) bottom = partRenderer;
            }

            BoxCollider2D trigger = root.AddComponent<BoxCollider2D>();
            trigger.size = new Vector2(1.2f, 2.8f);
            trigger.offset = new Vector2(0f, 1.4f);
            trigger.isTrigger = true;

            ExitGate gate = root.AddComponent<ExitGate>();

            SavePrefab(root, "ExitGate");
        }
    }
}
