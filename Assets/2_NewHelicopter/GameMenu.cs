using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NewHelicopter
{
    public class GameMenu : MonoBehaviour
    {
        [Header("Corner buttons")]
        [Tooltip("Size of the three corner buttons in UI pixels.")]
        public float buttonWidth = 96f;
        public float buttonHeight = 28f;
        public float buttonMargin = 16f;
        public float buttonGap = 6f;
        [Range(0f, 1f)]
        [Tooltip("How visible the corner buttons are while flying. They get brighter on hover.")]
        public float idleAlpha = 0.25f;
        [Range(0f, 1f)]
        public float hoverAlpha = 0.85f;

        [Header("Keys")]
        public KeyCode infoKey = KeyCode.I;
        public KeyCode settingsKey = KeyCode.O;
        public KeyCode restartKey = KeyCode.R;
        public KeyCode menuKey = KeyCode.M;
        public KeyCode closeKey = KeyCode.Escape;

        [Header("Startup")]
        [Tooltip("Shows the info panel as soon as the scene starts, like the old version did.")]
        public bool showInfoOnStart = false;

        [Header("Helicopter selection")]
        [Tooltip("Model prefabs offered in the selection panel. Only the visuals change, the flight stays the same.")]
        public GameObject[] helicopterModels;
        [Tooltip("Menu names for the models. When empty the prefab names are used.")]
        public string[] helicopterNames;
        [Tooltip("Model used the first time the scene runs. Remembered afterwards.")]
        public int defaultHelicopter = 1;
        [Tooltip("Local height of the model inside the helicopter, so it sits on the collider.")]
        public float helicopterModelY = -0.65f;
        public KeyCode helicopterKey = KeyCode.H;

        private const string MusicVolumeKey = "sb_music_volume";
        private const string SoundVolumeKey = "sb_sound_volume";
        private const string HelicopterKey = "sb_helicopter";

        private Font font;
        private RectTransform root;
        private GameObject cornerGroup;
        private GameObject infoPanel;
        private GameObject settingsPanel;
        private GameObject selectionPanel;
        private GameObject confirmPanel;
        private GameObject menuConfirmPanel;

        private Text autoCruiseLabel;
        private readonly List<Button> selectionButtons = new List<Button>();
        private GameObject currentModel;
        private int selectedHelicopter = -1;

        private HelicopterController player;
        private AudioSource music;

        private void Start()
        {
            EnsureCameraRig();

            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (font == null)
                font = Font.CreateDynamicFontFromOSFont("Arial", 14);

            BuildCanvas();
            BuildCornerButtons();
            BuildInfoPanel();
            BuildSettingsPanel();
            BuildSelectionPanel();
            BuildConfirmPanel();
            BuildMenuConfirmPanel();

            LoadSettings();
            ApplySavedHelicopter();

            if (showInfoOnStart)
                Show(infoPanel);
        }

        private void EnsureCameraRig()
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null || mainCamera.GetComponent<CameraRig>() != null)
                return;

            mainCamera.gameObject.AddComponent<CameraRig>();
        }

        private void Update()
        {
            if (Input.GetKeyDown(closeKey))
            {
                CloseAll();
                return;
            }

            if (Input.GetKeyDown(infoKey))
            {
                Toggle(infoPanel);
                return;
            }

            if (Input.GetKeyDown(settingsKey))
            {
                Toggle(settingsPanel);
                return;
            }

            if (Input.GetKeyDown(helicopterKey))
            {
                Toggle(selectionPanel);
                return;
            }

            if (Input.GetKeyDown(restartKey))
            {
                Show(confirmPanel);
                return;
            }

            if (Input.GetKeyDown(menuKey))
            {
                Show(menuConfirmPanel);
                return;
            }

            if (settingsPanel != null && settingsPanel.activeSelf)
                RefreshAutoCruiseLabel();
        }

        private void CloseAll()
        {
            Show(null);
            PlayerPrefs.Save();
        }

        private void Show(GameObject panel)
        {
            if (infoPanel != null)
                infoPanel.SetActive(panel == infoPanel);
            if (settingsPanel != null)
                settingsPanel.SetActive(panel == settingsPanel);
            if (selectionPanel != null)
                selectionPanel.SetActive(panel == selectionPanel);
            if (confirmPanel != null)
                confirmPanel.SetActive(panel == confirmPanel);
            if (menuConfirmPanel != null)
                menuConfirmPanel.SetActive(panel == menuConfirmPanel);
            if (cornerGroup != null)
                cornerGroup.SetActive(panel == null);

            if (panel == settingsPanel)
                RefreshAutoCruiseLabel();
        }

        private void Toggle(GameObject panel)
        {
            if (panel == null)
                return;

            Show(panel.activeSelf ? null : panel);
        }


        private HelicopterController FindPlayer()
        {
            HelicopterController[] controllers = FindObjectsOfType<HelicopterController>();
            HelicopterController fallback = null;

            for (int i = 0; i < controllers.Length; i++)
            {
                HelicopterController controller = controllers[i];
                if (controller == null || !controller.isActiveAndEnabled)
                    continue;

                if (fallback == null)
                    fallback = controller;

                Rigidbody body = controller.GetComponent<Rigidbody>();
                if (body != null && !body.isKinematic)
                    return controller;
            }

            return fallback;
        }

        private void ResolvePlayer()
        {
            if (player == null)
                player = FindPlayer();
        }

        private void RestartFlight()
        {
            ResolvePlayer();

            if (player != null)
            {
                player.RestartFlight();

                FollowTargetCamera[] cameras = FindObjectsOfType<FollowTargetCamera>();
                for (int i = 0; i < cameras.Length; i++)
                {
                    if (cameras[i] != null && cameras[i].Target == player.transform)
                        cameras[i].transform.position = player.transform.position;
                }
            }

            CloseAll();
        }

        private void QuitToMenu()
        {
            Time.timeScale = 1f;
            PlayerPrefs.Save();
            SceneManager.LoadScene("MainMenu");
        }

        private string ModelName(int index)
        {
            if (helicopterNames != null && index >= 0 && index < helicopterNames.Length &&
                !string.IsNullOrEmpty(helicopterNames[index]))
                return helicopterNames[index];

            if (helicopterModels != null && index >= 0 && index < helicopterModels.Length &&
                helicopterModels[index] != null)
                return helicopterModels[index].name;

            return "Helicopter " + (index + 1);
        }

        private void ApplySavedHelicopter()
        {
            if (helicopterModels == null || helicopterModels.Length == 0)
                return;

            int index = PlayerPrefs.GetInt(HelicopterKey, defaultHelicopter);
            SelectHelicopter(Mathf.Clamp(index, 0, helicopterModels.Length - 1));
        }

        public void SelectHelicopter(int index)
        {
            if (helicopterModels == null || index < 0 || index >= helicopterModels.Length)
                return;

            GameObject prefab = helicopterModels[index];
            if (prefab == null)
                return;

            ResolvePlayer();
            if (player == null)
                return;

            selectedHelicopter = index;
            PlayerPrefs.SetInt(HelicopterKey, index);
            RefreshSelectionButtons();

            if (currentModel == null)
                currentModel = FindModelInstance(player);

            if (currentModel != null && currentModel.name == prefab.name)
            {
                CloseAll();
                return;
            }

            GameObject model = Instantiate(prefab, player.transform);
            model.name = prefab.name;
            model.transform.localPosition = new Vector3(0f, helicopterModelY, 0f);
            model.transform.localRotation = Quaternion.identity;

            Transform mainRotor;
            Transform subRotor;
            FindRotors(model, out mainRotor, out subRotor);

            if (mainRotor == null)
            {
                Debug.LogWarning("GameMenu: no rotor was found on " + prefab.name +
                                 ", so the helicopter was not changed.");
                Destroy(model);
                return;
            }

            if (currentModel != null)
                Destroy(currentModel);

            string subName = subRotor != null ? subRotor.name.ToLowerInvariant() : string.Empty;
            bool twin = subName.Contains("upper") || subName.Contains("lower");
            bool tail = subName.Contains("back") || subName.Contains("tail") ||
                        subName.Contains("rear");

            player.MainRotorController = AttachRotor(mainRotor, HeliRotorController.Axis.Y, twin);
            player.SubRotorController = AttachRotor(
                subRotor != null ? subRotor : mainRotor,
                tail ? HeliRotorController.Axis.X : HeliRotorController.Axis.Y,
                false);
            player.RefreshRotors();

            currentModel = model;
            CloseAll();
        }

        private void RefreshSelectionButtons()
        {
            for (int i = 0; i < selectionButtons.Count; i++)
            {
                Text label = selectionButtons[i].GetComponentInChildren<Text>();
                if (label == null)
                    continue;

                label.text = ModelName(i) + (i == selectedHelicopter ? "   (selected)" : "");
            }
        }

        private static GameObject FindModelInstance(HelicopterController controller)
        {
            Transform root = controller.transform;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.GetComponentInChildren<MeshRenderer>(true) != null)
                    return child.gameObject;
            }

            return null;
        }

        private static void FindRotors(GameObject model, out Transform main, out Transform sub)
        {
            main = null;
            sub = null;

            Transform[] all = model.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                string name = all[i].name.ToLowerInvariant();
                bool isRotor = name.IndexOf("rotor") >= 0 ||
                               name.IndexOf("propeller") >= 0 ||
                               name.IndexOf("blade") >= 0;
                if (!isRotor)
                    continue;

                bool isSecondary = name.IndexOf("back") >= 0 ||
                                   name.IndexOf("tail") >= 0 ||
                                   name.IndexOf("rear") >= 0 ||
                                   name.IndexOf("lower") >= 0;

                if (isSecondary)
                {
                    if (sub == null)
                        sub = all[i];
                }
                else if (main == null)
                {
                    main = all[i];
                }
            }
        }

        private static HeliRotorController AttachRotor(Transform rotor,
            HeliRotorController.Axis axis, bool inverse)
        {
            if (rotor == null)
                return null;

            HeliRotorController controller = rotor.gameObject.AddComponent<HeliRotorController>();
            controller.RotateAxis = axis;
            controller.InverceRotate = inverse;
            return controller;
        }


        private void LoadSettings()
        {
            ApplyMusicVolume(PlayerPrefs.GetFloat(MusicVolumeKey, 1f));
            ApplySoundVolume(PlayerPrefs.GetFloat(SoundVolumeKey, 1f));
        }

        private void ApplyMusicVolume(float value)
        {
            if (music == null)
            {
                GameObject musicObject = GameObject.Find("ride of the valkyries");
                if (musicObject != null)
                    music = musicObject.GetComponent<AudioSource>();
            }

            if (music != null)
                music.volume = value;

            PlayerPrefs.SetFloat(MusicVolumeKey, value);
        }

        private void ApplySoundVolume(float value)
        {
            ResolvePlayer();

            if (player != null && player.HelicopterSound != null)
                player.HelicopterSound.volume = value;

            PlayerPrefs.SetFloat(SoundVolumeKey, value);
        }

        private void ToggleAutoCruise()
        {
            ResolvePlayer();

            if (player == null)
                return;

            player.SetAutoCruiseEnabled(!player.autoCruiseEnabled);
            RefreshAutoCruiseLabel();
        }

        private void RefreshAutoCruiseLabel()
        {
            ResolvePlayer();

            if (autoCruiseLabel == null || player == null)
                return;

            autoCruiseLabel.text = "Auto cruise: " + (player.autoCruiseEnabled ? "ON" : "OFF");
        }


        private void BuildCanvas()
        {
            var canvasObject = new GameObject("Game Menu Canvas", typeof(RectTransform));

            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObject.AddComponent<GraphicRaycaster>();

            root = (RectTransform)canvasObject.transform;
        }

        private void BuildCornerButtons()
        {
            RectTransform group = NewRect("Corner Buttons", root);
            Stretch(group);
            cornerGroup = group.gameObject;

            Button infoButton = NewCornerButton("Info Button", "INFO", 0);
            infoButton.onClick.AddListener(delegate { Toggle(infoPanel); });

            Button settingsButton = NewCornerButton("Settings Button", "SETTINGS", 1);
            settingsButton.onClick.AddListener(delegate { Toggle(settingsPanel); });

            Button helicopterButton = NewCornerButton("Helicopter Button", "HELI", 2);
            helicopterButton.onClick.AddListener(delegate { Toggle(selectionPanel); });

            Button restartButton = NewCornerButton("Restart Button", "RESTART", 3);
            restartButton.onClick.AddListener(delegate { Show(confirmPanel); });

            Button menuButton = NewCornerButton("Menu Button", "MENU", 4);
            menuButton.onClick.AddListener(delegate { Show(menuConfirmPanel); });
        }

        private Button NewCornerButton(string name, string label, int index)
        {
            Image image = NewImage(name, cornerGroup.transform, new Color(0.05f, 0.09f, 0.06f, 1f));
            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = new Vector2(buttonWidth, buttonHeight);
            rect.anchoredPosition = new Vector2(
                -buttonMargin,
                -buttonMargin - index * (buttonHeight + buttonGap));

            Text text = NewText("Label", rect, label, 12, TextAnchor.MiddleCenter,
                new Color(0.85f, 0.92f, 0.85f, 0.6f));
            Stretch(text.rectTransform);

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;

            ColorBlock colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, idleAlpha);
            colors.highlightedColor = new Color(1f, 1f, 1f, hoverAlpha);
            colors.selectedColor = new Color(1f, 1f, 1f, hoverAlpha);
            colors.pressedColor = new Color(1f, 1f, 1f, 0.95f);
            colors.disabledColor = new Color(1f, 1f, 1f, idleAlpha);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            return button;
        }

        private void BuildInfoPanel()
        {
            RectTransform panel;
            infoPanel = BuildOverlay("Info Panel", 660f, 740f, out panel);

            AddTitle(panel, "INFO");

            AddInfoRow(panel, -105f, "W / S", "pitch forward / back");
            AddInfoRow(panel, -145f, "A / D", "roll left / right");
            AddInfoRow(panel, -185f, "LEFT / RIGHT", "yaw (or Q / E)");
            AddInfoRow(panel, -225f, "UP / DOWN", "engine power 0 to 30 (or SHIFT / SPACE)");
            AddInfoRow(panel, -265f, "Z", "hover: hold the current height");
            AddInfoRow(panel, -305f, "X", "loiter: circle the current spot, same height");
            AddInfoRow(panel, -345f, "L", "auto land: one press to the ground");
            AddInfoRow(panel, -385f, "F", "auto cruise: full power and forward flight");
            AddInfoRow(panel, -425f, "R", "restart the flight at the helipad");
            AddInfoRow(panel, -465f, "C", "change the camera view");
            AddInfoRow(panel, -505f, "H", "choose a helicopter");
            AddInfoRow(panel, -545f, "I / O", "this info / settings");
            AddInfoRow(panel, -585f, "M", "quit to the title screen");
            AddInfoRow(panel, -625f, "ESC", "close the panel");

            Text hint = NewText("Hint", panel,
                "Click anywhere outside this panel to continue", 15, TextAnchor.MiddleCenter,
                new Color(0.75f, 0.85f, 0.75f, 1f));
            PlaceTopLeft(hint.rectTransform, 20f, -690f, 620f, 28f);
        }

        private void BuildSettingsPanel()
        {
            RectTransform panel;
            settingsPanel = BuildOverlay("Settings Panel", 600f, 430f, out panel);

            AddTitle(panel, "SETTINGS");

            AddSliderRow(panel, -105f, "Music volume", MusicVolumeKey, ApplyMusicVolume);
            AddSliderRow(panel, -165f, "Helicopter volume", SoundVolumeKey, ApplySoundVolume);

            Button cruiseButton = NewButton(panel, "Auto cruise: ON",
                new Color(0.15f, 0.23f, 0.17f, 0.95f));
            autoCruiseLabel = cruiseButton.GetComponentInChildren<Text>();
            cruiseButton.onClick.AddListener(ToggleAutoCruise);
            PlaceBottomCentre(cruiseButton.GetComponent<RectTransform>(), 0f, 140f, 300f, 34f);

            Button closeButton = NewButton(panel, "CLOSE", new Color(0.13f, 0.2f, 0.15f, 0.95f));
            closeButton.onClick.AddListener(CloseAll);
            PlaceBottomCentre(closeButton.GetComponent<RectTransform>(), 0f, 56f, 160f, 36f);
        }

        private void BuildSelectionPanel()
        {
            RectTransform panel;
            selectionPanel = BuildOverlay("Helicopter Panel", 540f, 400f, out panel);

            AddTitle(panel, "HELICOPTER");

            int count = helicopterModels != null ? helicopterModels.Length : 0;
            if (count == 0)
            {
                Text empty = NewText("Empty", panel, "No helicopter models assigned.", 18,
                    TextAnchor.MiddleCenter, new Color(0.85f, 0.9f, 0.85f, 1f));
                PlaceTopLeft(empty.rectTransform, 20f, -100f, 500f, 30f);
            }

            for (int i = 0; i < count; i++)
            {
                int index = i;
                Button button = NewButton(panel, ModelName(index),
                    new Color(0.15f, 0.23f, 0.17f, 0.95f));
                button.onClick.AddListener(delegate { SelectHelicopter(index); });
                PlaceTopLeft(button.GetComponent<RectTransform>(),
                    110f, -90f - index * 58f, 320f, 44f);
                selectionButtons.Add(button);
            }

            Button closeButton = NewButton(panel, "CLOSE", new Color(0.13f, 0.2f, 0.15f, 0.95f));
            closeButton.onClick.AddListener(CloseAll);
            PlaceBottomCentre(closeButton.GetComponent<RectTransform>(), 26f, 160f, 36f);
        }

        private void BuildConfirmPanel()
        {
            RectTransform panel;
            confirmPanel = BuildOverlay("Restart Panel", 520f, 250f, out panel);

            Text title = NewText("Title", panel, "RESTART FLIGHT?", 26, TextAnchor.MiddleCenter,
                new Color(0.95f, 0.98f, 0.92f, 1f));
            PlaceTopLeft(title.rectTransform, 20f, -30f, 480f, 40f);

            Text body = NewText("Body", panel,
                "The helicopter returns to the helipad and the current flight is reset.",
                17, TextAnchor.MiddleCenter, new Color(0.85f, 0.92f, 0.85f, 1f));
            PlaceTopLeft(body.rectTransform, 50f, -95f, 420f, 60f);

            Button yesButton = NewButton(panel, "RESTART", new Color(0.24f, 0.36f, 0.22f, 0.95f));
            yesButton.onClick.AddListener(RestartFlight);
            PlaceBottomCentre(yesButton.GetComponent<RectTransform>(), -90f, 30f, 160f, 40f);

            Button noButton = NewButton(panel, "CANCEL", new Color(0.16f, 0.2f, 0.17f, 0.95f));
            noButton.onClick.AddListener(CloseAll);
            PlaceBottomCentre(noButton.GetComponent<RectTransform>(), 90f, 30f, 160f, 40f);
        }

        private void BuildMenuConfirmPanel()
        {
            RectTransform panel;
            menuConfirmPanel = BuildOverlay("Menu Panel", 520f, 250f, out panel);

            Text title = NewText("Title", panel, "RETURN TO MAIN MENU?", 24, TextAnchor.MiddleCenter,
                new Color(0.95f, 0.98f, 0.92f, 1f));
            PlaceTopLeft(title.rectTransform, 20f, -30f, 480f, 40f);

            Text body = NewText("Body", panel,
                "The current flight ends and the title screen opens.",
                17, TextAnchor.MiddleCenter, new Color(0.85f, 0.92f, 0.85f, 1f));
            PlaceTopLeft(body.rectTransform, 50f, -95f, 420f, 60f);

            Button yesButton = NewButton(panel, "MAIN MENU", new Color(0.24f, 0.36f, 0.22f, 0.95f));
            yesButton.onClick.AddListener(QuitToMenu);
            PlaceBottomCentre(yesButton.GetComponent<RectTransform>(), -90f, 30f, 160f, 40f);

            Button noButton = NewButton(panel, "CANCEL", new Color(0.16f, 0.2f, 0.17f, 0.95f));
            noButton.onClick.AddListener(CloseAll);
            PlaceBottomCentre(noButton.GetComponent<RectTransform>(), 90f, 30f, 160f, 40f);
        }

        private GameObject BuildOverlay(string name, float width, float height, out RectTransform panel)
        {
            Image dim = NewImage(name, root, new Color(0f, 0f, 0f, 0.55f));
            Stretch(dim.rectTransform);

            var closeButton = dim.gameObject.AddComponent<Button>();
            closeButton.transition = Selectable.Transition.None;
            closeButton.onClick.AddListener(CloseAll);

            Image panelImage = NewImage("Panel", dim.rectTransform, new Color(0.06f, 0.1f, 0.07f, 0.96f));
            panelImage.raycastTarget = true;

            panel = panelImage.rectTransform;
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(width, height);

            dim.gameObject.SetActive(false);
            return dim.gameObject;
        }

        private void AddTitle(Transform panel, string title)
        {
            Text text = NewText("Title", panel, title, 28, TextAnchor.MiddleCenter,
                new Color(0.95f, 0.98f, 0.92f, 1f));

            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -24f);
            rect.sizeDelta = new Vector2(0f, 44f);
        }

        private void AddInfoRow(Transform panel, float y, string key, string description)
        {
            Text keyText = NewText("Key", panel, key, 18, TextAnchor.MiddleRight,
                new Color(0.62f, 0.82f, 0.62f, 1f));
            RectTransform keyRect = keyText.rectTransform;
            keyRect.anchorMin = keyRect.anchorMax = new Vector2(0f, 1f);
            keyRect.pivot = new Vector2(1f, 1f);
            keyRect.anchoredPosition = new Vector2(200f, y);
            keyRect.sizeDelta = new Vector2(160f, 26f);

            Text descText = NewText("Description", panel, description, 18, TextAnchor.MiddleLeft,
                new Color(0.93f, 0.96f, 0.93f, 1f));
            PlaceTopLeft(descText.rectTransform, 225f, y, 400f, 26f);
        }

        private Slider AddSliderRow(Transform panel, float y, string label, string prefKey,
            UnityAction<float> onChange)
        {
            Text text = NewText("Label", panel, label, 18, TextAnchor.MiddleLeft,
                new Color(0.93f, 0.96f, 0.93f, 1f));
            PlaceTopLeft(text.rectTransform, 40f, y, 240f, 30f);

            RectTransform sliderRect = NewRect("Slider", panel);
            sliderRect.anchorMin = sliderRect.anchorMax = new Vector2(1f, 1f);
            sliderRect.pivot = new Vector2(1f, 1f);
            sliderRect.anchoredPosition = new Vector2(-40f, y);
            sliderRect.sizeDelta = new Vector2(240f, 30f);

            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;

            Image track = NewImage("Track", sliderRect, new Color(1f, 1f, 1f, 0.15f));
            RectTransform trackRect = track.rectTransform;
            trackRect.anchorMin = new Vector2(0f, 0.5f);
            trackRect.anchorMax = new Vector2(1f, 0.5f);
            trackRect.sizeDelta = new Vector2(0f, 6f);
            trackRect.anchoredPosition = Vector2.zero;

            RectTransform fillArea = NewRect("Fill Area", sliderRect);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(-16f, 6f);
            fillArea.anchoredPosition = Vector2.zero;

            Image fill = NewImage("Fill", fillArea, new Color(0.62f, 0.85f, 0.62f, 0.9f));
            Stretch(fill.rectTransform);

            RectTransform handleArea = NewRect("Handle Slide Area", sliderRect);
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.sizeDelta = new Vector2(-16f, 0f);
            handleArea.anchoredPosition = Vector2.zero;

            Image handle = NewImage("Handle", handleArea, new Color(0.88f, 0.96f, 0.88f, 1f));
            handle.rectTransform.sizeDelta = new Vector2(16f, 24f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;

            slider.value = PlayerPrefs.GetFloat(prefKey, 1f);

            if (onChange != null)
                slider.onValueChanged.AddListener(onChange);

            return slider;
        }

        private Button NewButton(Transform parent, string label, Color background)
        {
            Image image = NewImage("Button - " + label, parent, background);
            image.raycastTarget = true;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.35f, 1.35f, 1.35f, 1f);
            colors.selectedColor = new Color(1.35f, 1.35f, 1.35f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            Text text = NewText("Label", image.rectTransform, label, 17, TextAnchor.MiddleCenter,
                new Color(0.94f, 0.98f, 0.94f, 1f));
            Stretch(text.rectTransform);

            return button;
        }

        private static void PlaceTopLeft(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void PlaceBottomCentre(RectTransform rect, float y, float width, float height)
        {
            PlaceBottomCentre(rect, 0f, y, width, height);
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
