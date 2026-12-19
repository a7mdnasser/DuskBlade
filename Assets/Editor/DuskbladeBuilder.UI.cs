using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Duskblade.EditorTools
{
    /// <summary>UI helpers plus the HUD and pause-menu prefabs.</summary>
    public static partial class DuskbladeBuilder
    {
        static Font uiFont;

        static readonly Color TextLight = new Color(0.93f, 0.91f, 0.86f, 1f);
        static readonly Color TextGold = new Color(0.98f, 0.84f, 0.55f, 1f);
        static readonly Color TextDim = new Color(0.62f, 0.64f, 0.72f, 1f);

        static Font GetFont()
        {
            if (uiFont != null) return uiFont;

            try { uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
            catch (System.Exception) { uiFont = null; }

            if (uiFont == null)
            {
                try { uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
                catch (System.Exception) { uiFont = null; }
            }

            if (uiFont == null)
            {
                Debug.LogError("[Duskblade] Could not load Unity's built-in font. " +
                               "UI text will be invisible: select a Text object and assign any Font asset.");
            }
            return uiFont;
        }

        // ---------------------------------------------------------------- primitives
        static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        static void Stretch(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
        {
            RectTransform rt = NewRect(name, parent);
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            if (sprite != null && sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }

        static Text NewText(string name, Transform parent, string content, int size, Color color, TextAnchor anchor)
        {
            RectTransform rt = NewRect(name, parent);
            Text text = rt.gameObject.AddComponent<Text>();
            text.text = content;
            text.font = GetFont();
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        static Button NewButton(string name, Transform parent, string label, MenuAction action, Vector2 size, Vector2 position, int fontSize)
        {
            Image background = NewImage(name, parent, S("button_normal"), Color.white);
            Place(background.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
            background.raycastTarget = true;

            Button button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.SpriteSwap;

            SpriteState state = new SpriteState();
            state.highlightedSprite = S("button_hover");
            state.pressedSprite = S("button_hover");
            state.selectedSprite = S("button_hover");
            button.spriteState = state;

            Text text = NewText("Label", background.transform, label, fontSize, TextLight, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);

            MenuButtonAction menuAction = background.gameObject.AddComponent<MenuButtonAction>();
            menuAction.action = action;

            background.gameObject.AddComponent<UIButtonSfx>();
            return button;
        }

        static GameObject NewCanvasRoot(string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return go;
        }

        static GameObject NewEventSystem()
        {
            return new GameObject("EventSystem",
                typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.EventSystems.StandaloneInputModule));
        }

        // ---------------------------------------------------------------- HUD prefab
        static GameObject BuildHUDPrefab()
        {
            GameObject root = NewCanvasRoot("HUD");
            Transform parent = root.transform;

            Image vignette = NewImage("Vignette", parent, S("vignette"), new Color(1f, 1f, 1f, 0.85f));
            Stretch(vignette.rectTransform);

            HUD hud = root.AddComponent<HUD>();
            hud.heartFull = S("heart_full");
            hud.heartEmpty = S("heart_empty");

            Image damageFlash = NewImage("DamageFlash", parent, null, new Color(0.9f, 0.06f, 0.1f, 0f));
            Stretch(damageFlash.rectTransform);
            hud.damageFlash = damageFlash;

            Image[] hearts = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                Image heart = NewImage("Heart" + i, parent, S("heart_full"), Color.white);
                Place(heart.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(44f + i * 62f, -40f), new Vector2(52f, 52f));
                hearts[i] = heart;
            }
            hud.hearts = hearts;

            Image sigilIcon = NewImage("SigilIcon", parent, S("sigil_icon"), Color.white);
            Place(sigilIcon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(46f, -116f), new Vector2(46f, 46f));

            Text sigilText = NewText("SigilText", parent, "0 / 3", 40, TextLight, TextAnchor.MiddleLeft);
            Place(sigilText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(100f, -116f), new Vector2(240f, 50f));
            hud.sigilText = sigilText;

            Image keyIcon = NewImage("KeyIcon", parent, S("key_icon"), Color.white);
            Place(keyIcon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(46f, -176f), new Vector2(46f, 46f));
            hud.keyIcon = keyIcon;

            Text objective = NewText("Objective", parent, "Reach the temple gate", 34, TextGold, TextAnchor.MiddleCenter);
            Place(objective.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -44f), new Vector2(1100f, 50f));
            hud.objectiveText = objective;

            Text levelLabel = NewText("LevelText", parent, "LEVEL 1 / 3", 30, TextGold, TextAnchor.MiddleCenter);
            Place(levelLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -98f), new Vector2(600f, 40f));
            hud.levelText = levelLabel;

            Text toast = NewText("Toast", parent, "", 40, TextGold, TextAnchor.MiddleCenter);
            Place(toast.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 190f), new Vector2(1200f, 60f));
            hud.toastText = toast;

            Button pauseButton = NewButton("PauseButton", parent, "II", MenuAction.Pause,
                new Vector2(110f, 66f), new Vector2(-90f, -80f), 34);
            Place(pauseButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-44f, -40f), new Vector2(110f, 66f));

            return SavePrefab(root, "HUD");
        }

        // ---------------------------------------------------------------- pause menu prefab
        static GameObject BuildPauseMenuPrefab()
        {
            GameObject root = new GameObject("PauseMenu");
            PauseMenuUI menu = root.AddComponent<PauseMenuUI>();

            GameObject panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            Stretch(panel.GetComponent<RectTransform>());

            Canvas canvas = panel.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            CanvasScaler scaler = panel.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            panel.AddComponent<GraphicRaycaster>();

            Image dim = NewImage("Dim", panel.transform, null, new Color(0.02f, 0.02f, 0.05f, 0.8f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            Image window = NewImage("Window", panel.transform, S("panel"), Color.white);
            Place(window.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(820f, 660f));

            Text title = NewText("Title", window.transform, "PAUSED", 72, TextGold, TextAnchor.MiddleCenter);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -70f), new Vector2(700f, 90f));

            NewButton("ResumeButton", window.transform, "RESUME", MenuAction.Resume, new Vector2(460f, 88f), new Vector2(0f, 40f), 40);
            NewButton("RestartButton", window.transform, "RESTART LEVEL", MenuAction.Restart, new Vector2(460f, 88f), new Vector2(0f, -80f), 40);
            NewButton("MenuButton", window.transform, "MAIN MENU", MenuAction.MainMenu, new Vector2(460f, 88f), new Vector2(0f, -200f), 40);

            Text hint = NewText("Hint", window.transform, "Esc to resume", 30, TextDim, TextAnchor.MiddleCenter);
            Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 50f), new Vector2(600f, 40f));

            menu.panel = panel;
            panel.SetActive(false);

            return SavePrefab(root, "PauseMenu");
        }
    }
}
