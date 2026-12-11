using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using Showroom.CameraSystem;
using Showroom.Interaction;

namespace Showroom.UI
{
    /// <summary>
    /// Complete Showroom UI & HUD Manager (Lecture 07 & Bonus [B] 3.4/3.5):
    /// - Start / Pause Menu with Controls Guide, Resume/Enter Showroom, Restart, and Quit.
    /// - Live Crosshair & Raycast Interaction Prompt HUD.
    /// - Quick Showcase Bar (Camera Modes, Perspective/Ortho, Paint, Hologram, Shading Mode).
    /// - In-App Debug Panel (Live FPS, Toggle Real-Time Shadows, Toggle Post-Processing, Manual LookAt).
    /// </summary>
    public class ShowroomUIManager : MonoBehaviour
    {
        public ShowroomCameraController cameraController;
        public RaycastInteractor raycastInteractor;
        public CarShowcaseController carController;
        public Light mainDirectionalLight;
        public Volume postProcessVolume;
        public AudioSource ambientAudio;

        private GameObject _menuPanel;
        private GameObject _hudPanel;
        private GameObject _debugPanel;
        private Text _promptText;
        private Text _statusText;
        private Text _fpsText;
        private Text _shadowBtnLabel;
        private Text _postBtnLabel;
        private Text _shadingBtnLabel;
        private Text _lookAtBtnLabel;

        private bool _menuOpen = true;
        private bool _debugOpen = true;
        private bool _shadowsEnabled = true;
        private bool _postEnabled = true;

        private float _fpsAccum;
        private int _fpsFrames;
        private float _fpsTimer;
        private float _currentFps = 60f;
        private Font _uiFont;

        private void Start()
        {
            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            BuildCanvasUI();
            SetMenuOpen(true);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
                {
                    SetMenuOpen(!_menuOpen);
                }
                if (_menuOpen && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                {
                    SetMenuOpen(false);
                }
                if (kb.f1Key.wasPressedThisFrame)
                {
                    _debugOpen = !_debugOpen;
                    if (_debugPanel != null) _debugPanel.SetActive(_debugOpen);
                }
                if (!_menuOpen)
                {
                    if (kb.hKey.wasPressedThisFrame && carController != null) carController.ToggleHologram();
                    if (kb.cKey.wasPressedThisFrame && carController != null) carController.CyclePaint();
                    if (kb.fKey.wasPressedThisFrame && carController != null) carController.ExecuteAction(CarInteractAction.ToggleHeadlights);
                    if (kb.gKey.wasPressedThisFrame && carController != null) carController.CycleShadingMode();
                    if (kb.rKey.wasPressedThisFrame && carController != null) carController.ExecuteAction(CarInteractAction.ToggleTurntable);
                    if (kb.pKey.wasPressedThisFrame && carController != null) carController.ExecuteAction(CarInteractAction.TriggerPlatform);
                    if (kb.mKey.wasPressedThisFrame && ambientAudio != null) ambientAudio.mute = !ambientAudio.mute;
                }
            }

            // FPS calculation
            _fpsAccum += Time.unscaledDeltaTime;
            _fpsFrames++;
            _fpsTimer += Time.unscaledDeltaTime;
            if (_fpsTimer >= 0.4f)
            {
                _currentFps = _fpsFrames / Mathf.Max(0.001f, _fpsAccum);
                _fpsAccum = 0f;
                _fpsFrames = 0;
                _fpsTimer = 0f;
            }

            UpdateHUDText();
        }

        private void UpdateHUDText()
        {
            if (_promptText != null && raycastInteractor != null)
            {
                _promptText.text = raycastInteractor.CurrentPrompt;
            }

            if (_statusText != null && cameraController != null && carController != null)
            {
                string modeStr = cameraController.CurrentMode.ToString();
                string projStr = cameraController.GetComponent<Camera>().orthographic ? "Orthographic" : "Perspective";
                string shaderStr = carController.HologramMode ? "Hologram/Dissolve" : carController.CurrentShadingName;
                _statusText.text = $"Camera: {modeStr} ({projStr})  |  Paint: {carController.CurrentPaintName}  |  Shader: {shaderStr}";
            }

            if (_fpsText != null)
            {
                _fpsText.text = $"FPS: {Mathf.RoundToInt(_currentFps)}  ({(1000f / Mathf.Max(1f, _currentFps)):F1} ms)";
            }

            if (_shadingBtnLabel != null && carController != null)
            {
                _shadingBtnLabel.text = "Shading: " + carController.CurrentShadingName;
            }

            if (_lookAtBtnLabel != null && cameraController != null)
            {
                _lookAtBtnLabel.text = "LookAt: " + (cameraController.useManualVectorLookAt ? "Manual Dot/Cross" : "Quaternion.LookRot");
            }
        }

        public void SetMenuOpen(bool open)
        {
            _menuOpen = open;
            if (_menuPanel != null) _menuPanel.SetActive(open);
            if (_hudPanel != null) _hudPanel.SetActive(!open);
            if (_debugPanel != null) _debugPanel.SetActive(!open && _debugOpen);

            if (cameraController != null) cameraController.IsPaused = open;
            if (raycastInteractor != null) raycastInteractor.isActive = !open;

            // Keep cursor visible so users can click both 3D car parts AND HUD buttons effortlessly in WebGL!
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                var uiModule = es.AddComponent<InputSystemUIInputModule>();
                uiModule.AssignDefaultActions();
            }
        }

        private void BuildCanvasUI()
        {
            GameObject canvasObj = new GameObject("ShowroomCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            BuildStartMenu(canvasObj.transform);
            BuildHUD(canvasObj.transform);
            BuildDebugPanel(canvasObj.transform);
        }

        private void BuildStartMenu(Transform parent)
        {
            _menuPanel = CreatePanel("StartMenuOverlay", parent, new Color(0.03f, 0.05f, 0.09f, 0.84f));
            StretchFull(_menuPanel.GetComponent<RectTransform>());

            GameObject card = CreatePanel("MenuCard", _menuPanel.transform, new Color(0.07f, 0.10f, 0.16f, 0.96f));
            RectTransform cr = card.GetComponent<RectTransform>();
            cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.5f);
            cr.sizeDelta = new Vector2(680, 490);
            cr.anchoredPosition = Vector2.zero;

            // Crimson top accent bar
            GameObject accent = CreatePanel("AccentBar", card.transform, new Color(0.86f, 0.12f, 0.16f, 1f));
            RectTransform ar = accent.GetComponent<RectTransform>();
            ar.anchorMin = new Vector2(0, 1);
            ar.anchorMax = new Vector2(1, 1);
            ar.pivot = new Vector2(0.5f, 1);
            ar.sizeDelta = new Vector2(0, 6);

            CreateText("Title", card.transform, "APEX GT — INTERACTIVE 3D CAR SHOWROOM", 24, FontStyle.Bold,
                Color.white, new Vector2(0, 195), new Vector2(620, 42), TextAnchor.MiddleCenter);

            CreateText("Subtitle", card.transform, "Computer Graphics Course Project (AI Edition)  •  Unity 6 LTS (URP)  •  WebGL", 13, FontStyle.Normal,
                new Color(0.65f, 0.78f, 0.92f), new Vector2(0, 162), new Vector2(620, 26), TextAnchor.MiddleCenter);

            string controlsInfo =
                "CONTROLS & INTERACTIONS\n\n" +
                "•  W A S D + Shift :  Walk & Sprint around the showroom\n" +
                "•  Left-Click Drag / Right-Click Drag / Q & E / V (Lock Mouse) :  Look around\n" +
                "•  Short Left Click / Space :  Raycast interact (Doors, Headlights, Paint, Hologram, Props)\n" +
                "•  1 / 2 / 3 :  Free Walk  /  Bezier Cinematic Rail  /  Orthographic Blueprint\n" +
                "•  O :  Perspective ↔ Orthographic   |   Scroll :  FOV / Zoom   |   C :  Cycle Paint\n" +
                "•  H :  Hologram Mode   |   F :  Headlights   |   G :  Shading (Per-Pixel/Gouraud/Flat)\n" +
                "•  R :  Turntable   |   F1 :  Debug Panel (FPS/Shadows/Post-FX)   |   M :  Mute   |   ESC :  Menu";

            CreateText("ControlsGuide", card.transform, controlsInfo, 13, FontStyle.Normal,
                new Color(0.88f, 0.91f, 0.96f), new Vector2(0, 20), new Vector2(610, 235), TextAnchor.MiddleLeft);

            // Buttons row
            CreateButton("EnterBtn", card.transform, "ENTER SHOWROOM", new Vector2(-180, -170), new Vector2(200, 46),
                new Color(0.82f, 0.12f, 0.16f), () => SetMenuOpen(false));

            CreateButton("RestartBtn", card.transform, "RESTART SCENE", new Vector2(30, -170), new Vector2(170, 46),
                new Color(0.16f, 0.24f, 0.36f), () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));

            CreateButton("QuitBtn", card.transform, "QUIT", new Vector2(205, -170), new Vector2(120, 46),
                new Color(0.22f, 0.24f, 0.28f), () =>
                {
                    Application.Quit();
                    SetMenuOpen(true);
                });
        }

        private void BuildHUD(Transform parent)
        {
            _hudPanel = new GameObject("HUDPanel");
            _hudPanel.transform.SetParent(parent, false);
            StretchFull(_hudPanel.AddComponent<RectTransform>());

            // Top status bar
            GameObject topBar = CreatePanel("TopStatusBar", _hudPanel.transform, new Color(0.05f, 0.07f, 0.11f, 0.78f));
            RectTransform tr = topBar.GetComponent<RectTransform>();
            tr.anchorMin = new Vector2(0, 1);
            tr.anchorMax = new Vector2(1, 1);
            tr.pivot = new Vector2(0.5f, 1);
            tr.sizeDelta = new Vector2(0, 42);

            _statusText = CreateText("StatusText", topBar.transform, "", 13, FontStyle.Bold,
                new Color(0.92f, 0.95f, 1f), new Vector2(-120, 0), new Vector2(920, 34), TextAnchor.MiddleLeft);

            CreateButton("MenuBtn", topBar.transform, "MENU (ESC)", new Vector2(560, 0), new Vector2(115, 30),
                new Color(0.75f, 0.14f, 0.18f), () => SetMenuOpen(true));

            // Center-bottom raycast interaction prompt
            _promptText = CreateText("RaycastPrompt", _hudPanel.transform, "", 16, FontStyle.Bold,
                new Color(1f, 0.92f, 0.45f), new Vector2(0, -255), new Vector2(620, 34), TextAnchor.MiddleCenter);

            // Bottom quick showcase toolbar
            GameObject bottomBar = CreatePanel("BottomQuickBar", _hudPanel.transform, new Color(0.05f, 0.07f, 0.11f, 0.80f));
            RectTransform br = bottomBar.GetComponent<RectTransform>();
            br.anchorMin = new Vector2(0.5f, 0);
            br.anchorMax = new Vector2(0.5f, 0);
            br.pivot = new Vector2(0.5f, 0);
            br.sizeDelta = new Vector2(1060, 48);
            br.anchoredPosition = new Vector2(0, 12);

            float bx = -455f;
            float step = 130f;
            CreateButton("WalkBtn", bottomBar.transform, "[1] Free Walk", new Vector2(bx, 0), new Vector2(120, 34),
                new Color(0.16f, 0.25f, 0.38f), () => cameraController?.SetMode(CameraViewMode.FreeWalk));
            CreateButton("BezierBtn", bottomBar.transform, "[2] Bezier Tour", new Vector2(bx + step, 0), new Vector2(122, 34),
                new Color(0.16f, 0.25f, 0.38f), () => cameraController?.SetMode(CameraViewMode.BezierTour));
            CreateButton("OrthoBtn", bottomBar.transform, "[3] Ortho View", new Vector2(bx + step * 2, 0), new Vector2(120, 34),
                new Color(0.16f, 0.25f, 0.38f), () => cameraController?.SetMode(CameraViewMode.OrthographicBlueprint));
            CreateButton("PaintBtn", bottomBar.transform, "[C] Paint", new Vector2(bx + step * 3, 0), new Vector2(115, 34),
                new Color(0.68f, 0.14f, 0.18f), () => carController?.CyclePaint());
            CreateButton("HoloBtn", bottomBar.transform, "[H] Hologram", new Vector2(bx + step * 4, 0), new Vector2(118, 34),
                new Color(0.08f, 0.45f, 0.62f), () => carController?.ToggleHologram());
            CreateButton("LightBtn", bottomBar.transform, "[F] Headlights", new Vector2(bx + step * 5, 0), new Vector2(120, 34),
                new Color(0.24f, 0.32f, 0.22f), () => carController?.ExecuteAction(CarInteractAction.ToggleHeadlights));
            CreateButton("TurnBtn", bottomBar.transform, "[R] Turntable", new Vector2(bx + step * 6, 0), new Vector2(118, 34),
                new Color(0.28f, 0.24f, 0.36f), () => carController?.ExecuteAction(CarInteractAction.ToggleTurntable));
            CreateButton("LiftBtn", bottomBar.transform, "[P] Hydraulic Lift", new Vector2(bx + step * 7, 0), new Vector2(124, 34),
                new Color(0.32f, 0.22f, 0.16f), () => carController?.ExecuteAction(CarInteractAction.TriggerPlatform));
        }

        private void BuildDebugPanel(Transform parent)
        {
            _debugPanel = CreatePanel("DebugPanel", parent, new Color(0.05f, 0.08f, 0.13f, 0.82f));
            RectTransform dr = _debugPanel.GetComponent<RectTransform>();
            dr.anchorMin = new Vector2(1, 1);
            dr.anchorMax = new Vector2(1, 1);
            dr.pivot = new Vector2(1, 1);
            dr.sizeDelta = new Vector2(238, 198);
            dr.anchoredPosition = new Vector2(-14, -52);

            CreateText("DebugHeader", _debugPanel.transform, "GRAPHICS DEBUG (F1)", 12, FontStyle.Bold,
                new Color(0.45f, 0.85f, 1f), new Vector2(0, 78), new Vector2(215, 22), TextAnchor.MiddleLeft);

            _fpsText = CreateText("FPSText", _debugPanel.transform, "FPS: 60", 13, FontStyle.Bold,
                new Color(0.45f, 1f, 0.58f), new Vector2(0, 52), new Vector2(215, 22), TextAnchor.MiddleLeft);

            _shadowBtnLabel = CreateButton("ShadowToggle", _debugPanel.transform, "Shadows: ON", new Vector2(0, 18), new Vector2(214, 28),
                new Color(0.16f, 0.26f, 0.36f), ToggleShadows);

            _postBtnLabel = CreateButton("PostToggle", _debugPanel.transform, "Post-Processing: ON", new Vector2(0, -16), new Vector2(214, 28),
                new Color(0.16f, 0.26f, 0.36f), TogglePostProcessing);

            _shadingBtnLabel = CreateButton("ShadingToggle", _debugPanel.transform, "Shading: Per-Pixel", new Vector2(0, -50), new Vector2(214, 28),
                new Color(0.28f, 0.20f, 0.36f), () => carController?.CycleShadingMode());

            _lookAtBtnLabel = CreateButton("LookAtToggle", _debugPanel.transform, "LookAt: Quaternion", new Vector2(0, -84), new Vector2(214, 28),
                new Color(0.18f, 0.30f, 0.28f), () =>
                {
                    if (cameraController != null) cameraController.useManualVectorLookAt = !cameraController.useManualVectorLookAt;
                });
        }

        private void ToggleShadows()
        {
            _shadowsEnabled = !_shadowsEnabled;
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.shadows = _shadowsEnabled ? LightShadows.Soft : LightShadows.None;
            }
            if (_shadowBtnLabel != null)
            {
                _shadowBtnLabel.text = "Shadows: " + (_shadowsEnabled ? "ON" : "OFF");
            }
        }

        private void TogglePostProcessing()
        {
            _postEnabled = !_postEnabled;
            if (postProcessVolume != null)
            {
                postProcessVolume.enabled = _postEnabled;
            }
            if (_postBtnLabel != null)
            {
                _postBtnLabel.text = "Post-Processing: " + (_postEnabled ? "ON" : "OFF");
            }
        }

        private GameObject CreatePanel(string name, Transform parent, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            img.color = color;
            return obj;
        }

        private Text CreateText(string name, Transform parent, string content, int fontSize, FontStyle style,
            Color color, Vector2 pos, Vector2 size, TextAnchor align)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Text txt = obj.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.raycastTarget = false;
            return txt;
        }

        private Text CreateButton(string name, Transform parent, string label, Vector2 pos, Vector2 size, Color bgColor, UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = CreatePanel(name, parent, bgColor);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Button btn = btnObj.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = bgColor * 1.25f;
            cb.pressedColor = bgColor * 0.8f;
            btn.colors = cb;
            btn.onClick.AddListener(onClick);

            return CreateText("Label", btnObj.transform, label, 12, FontStyle.Bold, Color.white, Vector2.zero, size, TextAnchor.MiddleCenter);
        }

        private void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
