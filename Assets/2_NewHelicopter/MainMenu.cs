using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NewHelicopter
{
    public class MainMenu : MonoBehaviour
    {
        [Header("Texts")]
        public string gameTitle = "SKYBOUND";
        public string subtitle = "Low poly helicopter flight";

        [Header("Scenes")]
        [Tooltip("Scene that starts when PLAY is pressed. Must be in Build Settings.")]
        public string gameScene = "FreeRide";

        [Header("Look")]
        [Tooltip("Image inside a Resources folder. Leave empty to use a plain colour.")]
        public string backgroundResource = "MenuBackground";
        public Color backgroundColor = new Color(0.07f, 0.1f, 0.08f, 1f);
        public Color accentColor = new Color(0.62f, 0.85f, 0.62f, 1f);

        [Header("Timing")]
        [Tooltip("Seconds the title stays on the black splash screen.")]
        public float splashHold = 1.2f;
        public float fadeDuration = 0.7f;

        private Font font;
        private CanvasGroup splashGroup;
        private CanvasGroup menuGroup;
        private GameObject controlsPanel;
        private Text splashTitle;
        private bool introDone;
        private bool splashSkipped;

        private void Start()
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (font == null)
                font = Font.CreateDynamicFontFromOSFont("Arial", 14);

            BuildUi();
            StartCoroutine(Intro());
        }

        private void Update()
        {
            if (!introDone)
            {
                if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) ||
                    Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape))
                    splashSkipped = true;
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (controlsPanel != null && controlsPanel.activeSelf)
                    controlsPanel.SetActive(false);
                else
                    Quit();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
            {
                if (controlsPanel == null || !controlsPanel.activeSelf)
                    Play();
            }
        }

        private IEnumerator Intro()
        {
            float time = 0f;
            splashGroup.alpha = 0f;
            while (time < fadeDuration)
            {
                time += Time.unscaledDeltaTime;
                splashGroup.alpha = Mathf.Clamp01(time / fadeDuration);
                yield return null;
            }
            splashGroup.alpha = 1f;

            time = 0f;
            while (time < splashHold && !splashSkipped)
            {
                time += Time.unscaledDeltaTime;
                yield return null;
            }

            const float target = 1f;
            menuGroup.alpha = 0f;
            time = 0f;
            while (time < fadeDuration)
            {
                time += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(time / fadeDuration);
                splashGroup.alpha = 1f - progress;
                menuGroup.alpha = Mathf.Lerp(0f, target, progress);
                yield return null;
            }

            splashGroup.alpha = 0f;
            splashGroup.gameObject.SetActive(false);
            menuGroup.alpha = target;
            menuGroup.interactable = true;
            menuGroup.blocksRaycasts = true;
            introDone = true;
        }

        public void Play()
        {
            if (!Application.CanStreamedLevelBeLoaded(gameScene))
            {
                Debug.LogError("MainMenu: scene '" + gameScene +
                               "' is not in the Build Settings. Add it, then press PLAY again.");
                return;
            }

            SceneManager.LoadScene(gameScene);
        }

        public void Quit()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ToggleControls()
        {
            if (controlsPanel != null)
                controlsPanel.SetActive(!controlsPanel.activeSelf);
        }

        private void BuildUi()
        {
            var canvasObject = new GameObject("Menu Canvas", typeof(RectTransform));

            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObject.AddComponent<GraphicRaycaster>();
            RectTransform root = (RectTransform)canvasObject.transform;

            BuildBackground(root);
            BuildMenu(root);
            BuildSplash(root);
            BuildControlsPanel(root);

            menuGroup.alpha = 0f;
            menuGroup.interactable = false;
            menuGroup.blocksRaycasts = false;
        }

        private void BuildBackground(RectTransform root)
        {
            Image background = NewImage("Background", root, backgroundColor);
            Stretch(background.rectTransform);

            Texture2D texture = null;
            if (!string.IsNullOrEmpty(backgroundResource))
                texture = Resources.Load<Texture2D>(backgroundResource);

            if (texture != null)
            {
                background.sprite = Sprite.Create(texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f), 100f);
                background.color = Color.white;
                background.preserveAspect = true;
            }

            Image shade = NewImage("Shade", root, new Color(0f, 0f, 0f, 0.32f));
            Stretch(shade.rectTransform);
        }

        private void BuildMenu(RectTransform root)
        {
            RectTransform group = NewRect("Menu", root);
            Stretch(group);
            menuGroup = group.gameObject.AddComponent<CanvasGroup>();

            Image backdrop = NewGradient("Title Backdrop", group,
                new Color(0f, 0f, 0f, 0.72f), new Color(0f, 0f, 0f, 0f));
            RectTransform backdropRect = backdrop.rectTransform;
            backdropRect.anchorMin = new Vector2(0f, 1f);
            backdropRect.anchorMax = new Vector2(1f, 1f);
            backdropRect.pivot = new Vector2(0.5f, 1f);
            backdropRect.sizeDelta = new Vector2(0f, 340f);
            backdropRect.anchoredPosition = Vector2.zero;
            backdrop.raycastTarget = false;

            Text title = NewText("Title", group, gameTitle, 84, TextAnchor.MiddleCenter,
                new Color(0.97f, 1f, 0.96f, 1f));
            title.fontStyle = FontStyle.Bold;
            PlaceCentred(title.rectTransform, 0f, -50f, 1200f, 110f, 0.5f, 1f, 1f);

            Text subtitleText = NewText("Subtitle", group, subtitle, 22, TextAnchor.MiddleCenter,
                accentColor);
            PlaceCentred(subtitleText.rectTransform, 0f, -150f, 1200f, 34f, 0.5f, 1f, 1f);

            Button playButton = NewButton(group, "PLAY", new Color(0.24f, 0.4f, 0.24f, 0.95f), 30);
            playButton.onClick.AddListener(Play);
            PlaceCentred(playButton.GetComponent<RectTransform>(), 0f, 190f, 340f, 66f, 0.5f, 0f, 0f);

            Button controlsButton = NewButton(group, "CONTROLS",
                new Color(0.12f, 0.18f, 0.13f, 0.9f), 20);
            controlsButton.onClick.AddListener(ToggleControls);
            PlaceCentred(controlsButton.GetComponent<RectTransform>(), 0f, 110f, 340f, 50f, 0.5f, 0f, 0f);

            Button quitButton = NewButton(group, "QUIT", new Color(0.12f, 0.18f, 0.13f, 0.9f), 20);
            quitButton.onClick.AddListener(Quit);
            PlaceCentred(quitButton.GetComponent<RectTransform>(), 0f, 52f, 340f, 50f, 0.5f, 0f, 0f);

            Text hint = NewText("Hint", group, "ENTER to play   \u00b7   ESC to quit", 15,
                TextAnchor.MiddleCenter, new Color(0.85f, 0.93f, 0.85f, 0.55f));
            PlaceCentred(hint.rectTransform, 0f, 20f, 700f, 24f, 0.5f, 0f, 0f);
        }

        private void BuildSplash(RectTransform root)
        {
            Image black = NewImage("Splash", root, new Color(0.04f, 0.05f, 0.04f, 1f));
            Stretch(black.rectTransform);
            splashGroup = black.gameObject.AddComponent<CanvasGroup>();

            splashTitle = NewText("Splash Title", black.rectTransform, gameTitle, 64,
                TextAnchor.MiddleCenter, new Color(0.9f, 0.96f, 0.88f, 1f));
            splashTitle.fontStyle = FontStyle.Bold;
            Stretch(splashTitle.rectTransform);

            Text note = NewText("Studio", black.rectTransform, subtitle, 20,
                TextAnchor.MiddleCenter, new Color(0.62f, 0.85f, 0.62f, 0.9f));
            RectTransform noteRect = note.rectTransform;
            noteRect.anchorMin = noteRect.anchorMax = new Vector2(0.5f, 0f);
            noteRect.pivot = new Vector2(0.5f, 0f);
            noteRect.sizeDelta = new Vector2(900f, 30f);
            noteRect.anchoredPosition = new Vector2(0f, 60f);
        }

        private void BuildControlsPanel(RectTransform root)
        {
            Image dim = NewImage("Controls Panel", root, new Color(0f, 0f, 0f, 0.82f));
            Stretch(dim.rectTransform);

            var dimButton = dim.gameObject.AddComponent<Button>();
            dimButton.transition = Selectable.Transition.None;
            dimButton.onClick.AddListener(ToggleControls);

            Image panel = NewImage("Panel", dim.rectTransform, new Color(0.06f, 0.1f, 0.07f, 0.97f));
            panel.raycastTarget = true;
            RectTransform panelRect = panel.rectTransform;
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(720f, 700f);

            Text title = NewText("Title", panelRect, "CONTROLS", 28, TextAnchor.MiddleCenter,
                new Color(0.95f, 0.98f, 0.92f, 1f));
            PlaceTopLeft(title.rectTransform, 20f, -22f, 680f, 40f);

            AddControlRow(panelRect, -95f, "W / S", "pitch forward / back");
            AddControlRow(panelRect, -135f, "A / D", "roll left / right");
            AddControlRow(panelRect, -175f, "LEFT / RIGHT", "yaw");
            AddControlRow(panelRect, -215f, "UP / DOWN", "engine power");
            AddControlRow(panelRect, -255f, "Z", "hover at the current height");
            AddControlRow(panelRect, -295f, "X", "circle the current spot");
            AddControlRow(panelRect, -335f, "L", "automatic landing");
            AddControlRow(panelRect, -375f, "F", "automatic cruise");
            AddControlRow(panelRect, -415f, "R", "restart at the helipad");
            AddControlRow(panelRect, -455f, "H", "choose a helicopter");
            AddControlRow(panelRect, -495f, "C", "camera: cockpit / chase / side / orbit");
            AddControlRow(panelRect, -535f, "M", "quit to this menu from the flight");
            AddControlRow(panelRect, -575f, "ESC", "close this panel");

            Button close = NewButton(panelRect, "CLOSE", new Color(0.13f, 0.2f, 0.15f, 0.95f), 18);
            close.onClick.AddListener(ToggleControls);
            PlaceBottomCentre(close.GetComponent<RectTransform>(), 0f, 30f, 180f, 44f);

            dim.gameObject.SetActive(false);
            controlsPanel = dim.gameObject;
        }

        private void AddControlRow(Transform panel, float y, string key, string description)
        {
            Text keyText = NewText("Key", panel, key, 18, TextAnchor.MiddleRight, accentColor);
            RectTransform keyRect = keyText.rectTransform;
            keyRect.anchorMin = keyRect.anchorMax = new Vector2(0f, 1f);
            keyRect.pivot = new Vector2(1f, 1f);
            keyRect.anchoredPosition = new Vector2(230f, y);
            keyRect.sizeDelta = new Vector2(180f, 26f);

            Text descriptionText = NewText("Description", panel, description, 18,
                TextAnchor.MiddleLeft, new Color(0.93f, 0.96f, 0.93f, 1f));
            PlaceTopLeft(descriptionText.rectTransform, 255f, y, 420f, 26f);
        }

        private Button NewButton(Transform parent, string label, Color background, int fontSize)
        {
            Image image = NewImage("Button - " + label, parent, background);
            image.raycastTarget = true;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.4f, 1.4f, 1.4f, 1f);
            colors.selectedColor = new Color(1.4f, 1.4f, 1.4f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            Text text = NewText("Label", image.rectTransform, label, fontSize,
                TextAnchor.MiddleCenter, new Color(0.94f, 0.98f, 0.94f, 1f));
            Stretch(text.rectTransform);

            return button;
        }

        private static void PlaceCentred(RectTransform rect, float x, float y,
            float width, float height, float anchorX, float anchorY, float pivotY)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(anchorX, anchorY);
            rect.pivot = new Vector2(0.5f, pivotY);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void PlaceTopLeft(RectTransform rect, float x, float y,
            float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void PlaceBottomCentre(RectTransform rect, float x, float y,
            float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image NewGradient(string name, Transform parent, Color top, Color bottom)
        {
            const int height = 64;
            var texture = new Texture2D(1, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < height; y++)
            {
                texture.SetPixel(0, y, Color.Lerp(bottom, top, y / (float)(height - 1)));
            }
            texture.Apply();

            RectTransform rect = NewRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, height),
                new Vector2(0.5f, 0.5f), 100f);
            image.color = Color.white;
            return image;
        }

        private static Image NewImage(string name, Transform parent, Color color)
        {
            RectTransform rect = NewRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private Text NewText(string name, Transform parent, string value, int size,
            TextAnchor anchor, Color color)
        {
            RectTransform rect = NewRect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color;
            text.text = value;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
