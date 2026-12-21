using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Varginha
{
    /// <summary>
    /// HUD touch uGUI instanciada em runtime para Android/iOS (e preview no Device Simulator).
    /// Mantém controles dentro de Screen.safeArea com alvos de toque >= 48dp em escala 1280x720.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class VarginhaTouchHUD : MonoBehaviour
    {
        public static VarginhaTouchHUD Instance { get; private set; }

        private static readonly Color PanelFill = new(.042f, .056f, .068f, .78f);
        private static readonly Color PanelPressedFill = new(.12f, .24f, .28f, .92f);
        private static readonly Color AccentCyan = new(.64f, .84f, .86f, .95f);
        private static readonly Color FocusGold = new(.96f, .78f, .34f, .96f);
        private static readonly Color PaperColor = new(.92f, .91f, .82f, .96f);
        private static readonly Color DisabledFill = new(.042f, .056f, .068f, .38f);
        private static readonly string[] HotbarShortLabels = { "MOC", "CHV", "CAD", "NBK", "DOC", "LNT" };

        private GameObject _canvasObject;
        private GameObject _controlsRoot;
        private GameObject _hotbarRoot;
        private GameObject _ownedEventSystem;
        private TMP_FontAsset _font;
        private Font _fallbackFont;

        private Texture2D _panelTexture;
        private Sprite _panelSprite;
        private Texture2D _circleTexture;
        private Sprite _circleSprite;

        private VirtualJoystickControl _joystick;
        private TouchActionButton _attackButton;
        private TouchActionButton _dodgeButton;
        private TouchActionButton _interactButton;
        private TouchActionButton _allyButton;
        private TouchActionButton _flashlightButton;
        private TouchActionButton _backpackButton;
        private TouchActionButton _pauseButton;

        private readonly UnityEngine.UI.Image[] _hotbarSlotImages = new UnityEngine.UI.Image[6];
        private readonly TMP_Text[] _hotbarSlotLabels = new TMP_Text[6];
        private readonly UnityEngine.UI.Text[] _hotbarSlotFallbackLabels = new UnityEngine.UI.Text[6];

        private EdelzioTopDownController _player;
        private VarginhaStudentAllySquad _squad;
        private float _nextSquadScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Instance != null || FindAnyObjectByType<VarginhaTouchHUD>() != null) return;
            var host = new GameObject("HUD_Touch_Mobile");
            DontDestroyOnLoad(host);
            host.AddComponent<VarginhaTouchHUD>();
        }

        /// <summary>Ativa ou desativa o preview do HUD touch no Editor / Device Simulator.</summary>
        public static void SetEditorPreviewEnabled(bool enabled)
        {
            VarginhaTouchInputState.ForceEnableInEditor = enabled;
            if (!enabled) VarginhaTouchInputState.ClearTransientInputs();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            VarginhaTouchInputState.IsTouchHudVisible = false;
            if (_panelSprite != null) Destroy(_panelSprite);
            if (_panelTexture != null) Destroy(_panelTexture);
            if (_circleSprite != null) Destroy(_circleSprite);
            if (_circleTexture != null) Destroy(_circleTexture);
            if (Instance == this) Instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _player = null;
            _squad = null;
            _nextSquadScan = 0f;
            VarginhaTouchInputState.ClearTransientInputs();
            if (_joystick != null) _joystick.ResetStick();
        }

        private void Update()
        {
            bool shouldShow = ShouldDisplayTouchHud(out bool dialogueOnly);
            VarginhaTouchInputState.IsTouchHudVisible = shouldShow;

            if (!shouldShow)
            {
                if (_canvasObject != null && _canvasObject.activeSelf)
                {
                    _canvasObject.SetActive(false);
                    if (_joystick != null) _joystick.ResetStick();
                    VarginhaTouchInputState.ClearTransientInputs();
                }

                return;
            }

            EnsureEventSystem();
            if (_canvasObject == null) BuildUI();
            if (!_canvasObject.activeSelf) _canvasObject.SetActive(true);

            RefreshDynamicState(dialogueOnly);
        }

        private bool ShouldDisplayTouchHud(out bool dialogueOnly)
        {
            dialogueOnly = false;
            if (!VarginhaTouchInputState.ShouldShowTouchHud) return false;
            if (VarginhaMainMenu.IsOpen || VarginhaTravelCinematic.IsTravelling) return false;
            if (SceneManager.GetActiveScene().name == VarginhaGameOverFlow.MenuScene) return false;

            var hud = VarginhaGameHUD.Instance;
            if (hud != null)
            {
                if (hud.IsPaused || hud.IsInventoryOpen || hud.IsVictoryOpen || hud.IsGameOver) return false;
                if (hud.IsDialogueOpen)
                {
                    dialogueOnly = true;
                    return true;
                }
            }

            if (VarginhaNotebookQuiz.Instance != null && VarginhaNotebookQuiz.Instance.IsOpen) return false;

            if (_player == null) _player = EdelzioTopDownController.Instance ?? FindAnyObjectByType<EdelzioTopDownController>();
            return _player != null && _player.isActiveAndEnabled;
        }

        private void RefreshDynamicState(bool dialogueOnly)
        {
            if (_player == null) _player = EdelzioTopDownController.Instance ?? FindAnyObjectByType<EdelzioTopDownController>();
            if (_player == null) return;

            if (Time.unscaledTime >= _nextSquadScan)
            {
                _nextSquadScan = Time.unscaledTime + 0.5f;
                _squad = Experiment.CampaignFinalAllies.Active?.Squad ?? FindAnyObjectByType<VarginhaStudentAllySquad>();
            }

            if (_joystick != null) _joystick.gameObject.SetActive(!dialogueOnly);
            if (_attackButton != null) _attackButton.gameObject.SetActive(!dialogueOnly);

            if (_dodgeButton != null)
            {
                bool showDodge = !dialogueOnly && _player.CanDodge;
                _dodgeButton.gameObject.SetActive(showDodge);
                if (showDodge)
                {
                    float cd = _player.DodgeCooldownRemaining;
                    _dodgeButton.SetCaption(cd > 0.05f ? $"{cd:0.0}s" : "ESQUIVA");
                    _dodgeButton.SetAccent(cd <= 0.05f ? AccentCyan : DisabledFill);
                }
            }

            if (_interactButton != null)
            {
                var prop = _player.NearestInteractable;
                bool showInteract = dialogueOnly || prop != null;
                _interactButton.gameObject.SetActive(showInteract);
                if (showInteract)
                {
                    string caption = dialogueOnly
                        ? "AVANÇAR"
                        : prop.Type == PropType.FuscaVehicle ? "FUSCA" : "EXAMINAR";
                    _interactButton.SetCaption(caption);
                    _interactButton.SetAccent(FocusGold);
                }
            }

            if (_allyButton != null)
            {
                bool hasAllies = !dialogueOnly && _squad != null && _squad.ActiveCount > 0;
                _allyButton.gameObject.SetActive(hasAllies);
                if (hasAllies)
                {
                    float cd = _squad.CommandCooldownRemaining;
                    bool hasSelected = _squad.SelectedStudent != null;
                    string caption = !hasSelected
                        ? "ALUNO"
                        : cd > 0.05f ? $"{cd:0.0}s" : "ESPECIAL";
                    _allyButton.SetCaption(caption);
                    _allyButton.SetAccent(hasSelected && cd <= 0.05f ? FocusGold : DisabledFill);
                }
            }

            if (_flashlightButton != null)
            {
                bool hasFlashlight = !dialogueOnly && _player.HasFlashlight && _player.IsFlashlightEquippedInHotbar;
                _flashlightButton.gameObject.SetActive(hasFlashlight);
                if (hasFlashlight)
                {
                    _flashlightButton.SetCaption(_player.FlashlightActive ? "LUZ ON" : "LUZ OFF");
                    _flashlightButton.SetAccent(_player.FlashlightActive ? FocusGold : AccentCyan);
                }
            }

            if (_backpackButton != null)
            {
                _backpackButton.gameObject.SetActive(!dialogueOnly && _player.HasBackpack);
            }

            if (_pauseButton != null)
            {
                _pauseButton.gameObject.SetActive(!dialogueOnly);
            }

            var hud = VarginhaGameHUD.Instance;
            bool showHotbar = !dialogueOnly && hud != null && !hud.CampaignInventoryOnly && hud.IsGameplayVisible;
            if (_hotbarRoot != null) _hotbarRoot.SetActive(showHotbar);
            if (showHotbar) RefreshHotbar(hud);
        }

        private void RefreshHotbar(VarginhaGameHUD hud)
        {
            int selected = hud.SelectedSlot;
            for (int i = 0; i < 6; i++)
            {
                bool owned = i == 5
                    ? (_player.HasFlashlight && _player.IsFlashlightEquippedInHotbar)
                    : _player.HasInventoryItem(i);
                bool isFlashlightOn = i == 5 && owned && _player.FlashlightActive;
                bool isSelected = i == selected;

                if (_hotbarSlotImages[i] != null)
                {
                    _hotbarSlotImages[i].color = isFlashlightOn
                        ? new Color(.52f, .42f, .12f, .92f)
                        : isSelected ? PanelPressedFill : owned ? PanelFill : DisabledFill;
                }

                string label = owned ? $"{i + 1}\n{HotbarShortLabels[i]}" : $"{i + 1}\n--";
                Color textColor = isFlashlightOn || isSelected ? FocusGold : owned ? PaperColor : new Color(.55f, .60f, .64f, .65f);
                if (_hotbarSlotLabels[i] != null)
                {
                    _hotbarSlotLabels[i].text = label;
                    _hotbarSlotLabels[i].color = textColor;
                }
                else if (_hotbarSlotFallbackLabels[i] != null)
                {
                    _hotbarSlotFallbackLabels[i].text = label;
                    _hotbarSlotFallbackLabels[i].color = textColor;
                }
            }
        }

        private void EnsureEventSystem()
        {
            var current = EventSystem.current ?? FindAnyObjectByType<EventSystem>();
            if (current == null)
            {
                if (_ownedEventSystem == null)
                {
                    _ownedEventSystem = new GameObject("EventSystem_MobileTouch", typeof(EventSystem), typeof(InputSystemUIInputModule));
                    _ownedEventSystem.transform.SetParent(transform, false);
                }

                _ownedEventSystem.SetActive(true);
                current = _ownedEventSystem.GetComponent<EventSystem>();
            }

            if (current == null) return;

            var inputModule = current.GetComponent<InputSystemUIInputModule>();
            if (inputModule == null)
            {
                inputModule = current.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            if (inputModule.actionsAsset == null) inputModule.AssignDefaultActions();
            inputModule.enabled = true;

            var legacyModule = current.GetComponent<StandaloneInputModule>();
            if (legacyModule != null && legacyModule.enabled) legacyModule.enabled = false;
        }

        private void BuildUI()
        {
            EnsureSpritesAndFonts();

            _canvasObject = new GameObject("Canvas_TouchControls",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvasObject.transform.SetParent(transform, false);

            var canvas = _canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;

            var scaler = _canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var safeAreaGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(SafeAreaFitter));
            var safeRect = safeAreaGo.GetComponent<RectTransform>();
            safeRect.SetParent(_canvasObject.transform, false);
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            _controlsRoot = safeAreaGo;

            BuildJoystick(safeRect);
            BuildActionButtons(safeRect);
            BuildTopUtilityButtons(safeRect);
            BuildHotbar(safeRect);
        }

        private void BuildJoystick(RectTransform parent)
        {
            var zone = new GameObject("JoystickZone", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var zoneRect = zone.GetComponent<RectTransform>();
            zoneRect.SetParent(parent, false);
            zoneRect.anchorMin = Vector2.zero;
            zoneRect.anchorMax = Vector2.zero;
            zoneRect.pivot = Vector2.zero;
            zoneRect.anchoredPosition = new Vector2(24f, 24f);
            zoneRect.sizeDelta = new Vector2(260f, 260f);

            var zoneImage = zone.GetComponent<UnityEngine.UI.Image>();
            zoneImage.color = new Color(0f, 0f, 0f, 0f);
            zoneImage.raycastTarget = true;

            var bg = new GameObject("JoystickRing", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var bgRect = bg.GetComponent<RectTransform>();
            bgRect.SetParent(zoneRect, false);
            bgRect.anchorMin = bgRect.anchorMax = Vector2.zero;
            bgRect.pivot = new Vector2(0.5f, 0.5f);
            bgRect.anchoredPosition = new Vector2(120f, 120f);
            bgRect.sizeDelta = new Vector2(156f, 156f);
            var bgImg = bg.GetComponent<UnityEngine.UI.Image>();
            bgImg.sprite = _circleSprite;
            bgImg.color = new Color(PanelFill.r, PanelFill.g, PanelFill.b, 0.62f);
            bgImg.raycastTarget = false;

            var knob = new GameObject("JoystickKnob", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var knobRect = knob.GetComponent<RectTransform>();
            knobRect.SetParent(bgRect, false);
            knobRect.anchorMin = knobRect.anchorMax = new Vector2(0.5f, 0.5f);
            knobRect.sizeDelta = new Vector2(68f, 68f);
            var knobImg = knob.GetComponent<UnityEngine.UI.Image>();
            knobImg.sprite = _circleSprite;
            knobImg.color = AccentCyan;
            knobImg.raycastTarget = false;

            _joystick = zone.AddComponent<VirtualJoystickControl>();
            _joystick.Initialize(bgRect, knobRect, knobImg, 62f, AccentCyan, FocusGold);
        }

        private void BuildActionButtons(RectTransform parent)
        {
            // Todos os alvos de toque usam >= 68px em referência 1280x720 (>= 48dp em telas mobile)
            _attackButton = CreateTouchButton(parent, "Btn_Ataque", "ATACAR",
                new Vector2(1f, 0f), new Vector2(-28f, 32f), new Vector2(104f, 104f), true,
                onPress: () => VarginhaTouchInputState.SetActionPressed(VarginhaInputAction.Attack, true),
                onRelease: () => VarginhaTouchInputState.SetActionPressed(VarginhaInputAction.Attack, false));

            _dodgeButton = CreateTouchButton(parent, "Btn_Esquiva", "ESQUIVA",
                new Vector2(1f, 0f), new Vector2(-150f, 36f), new Vector2(80f, 80f), true,
                onPress: () => VarginhaTouchInputState.TriggerActionPulse(VarginhaInputAction.Dodge));

            _interactButton = CreateTouchButton(parent, "Btn_Interagir", "EXAMINAR",
                new Vector2(1f, 0f), new Vector2(-36f, 154f), new Vector2(86f, 86f), true,
                onPress: HandleInteractPressed);

            _allyButton = CreateTouchButton(parent, "Btn_Aliado", "ESPECIAL",
                new Vector2(1f, 0f), new Vector2(-146f, 134f), new Vector2(80f, 80f), true,
                onPress: () => VarginhaTouchInputState.TriggerActionPulse(VarginhaInputAction.AllyCommand));

            _flashlightButton = CreateTouchButton(parent, "Btn_Lanterna", "LUZ",
                new Vector2(1f, 0f), new Vector2(-246f, 44f), new Vector2(72f, 72f), false,
                onPress: () => VarginhaTouchInputState.TriggerFlashlight());
        }

        private void BuildTopUtilityButtons(RectTransform parent)
        {
            _pauseButton = CreateTouchButton(parent, "Btn_Pausa", "PAUSA",
                new Vector2(1f, 1f), new Vector2(-20f, -18f), new Vector2(84f, 64f), false,
                onPress: () => VarginhaTouchInputState.TriggerPause());

            _backpackButton = CreateTouchButton(parent, "Btn_Mochila", "MOCHILA",
                new Vector2(1f, 1f), new Vector2(-116f, -18f), new Vector2(96f, 64f), false,
                onPress: () => VarginhaTouchInputState.TriggerInventory());
        }

        private void BuildHotbar(RectTransform parent)
        {
            _hotbarRoot = new GameObject("Hotbar_Touch", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            var rect = _hotbarRoot.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 14f);
            rect.sizeDelta = new Vector2(442f, 68f);

            var layout = _hotbarRoot.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            for (int i = 0; i < 6; i++)
            {
                int slotIndex = i;
                var slotGo = new GameObject("Slot_" + (i + 1), typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                var slotRect = slotGo.GetComponent<RectTransform>();
                slotRect.SetParent(rect, false);
                slotRect.sizeDelta = new Vector2(68f, 68f);

                var img = slotGo.GetComponent<UnityEngine.UI.Image>();
                img.sprite = _panelSprite;
                img.color = PanelFill;
                img.raycastTarget = true;
                _hotbarSlotImages[i] = img;

                var btn = slotGo.GetComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = img;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                btn.onClick.AddListener(() => VarginhaTouchInputState.TriggerHotbarSlot(slotIndex));

                CreateLabel(slotRect, $"{i + 1}\n--", 13, out _hotbarSlotLabels[i], out _hotbarSlotFallbackLabels[i]);
            }
        }

        private void HandleInteractPressed()
        {
            var hud = VarginhaGameHUD.Instance;
            if (hud != null && hud.IsDialogueOpen)
            {
                VarginhaTouchInputState.TriggerActionPulse(VarginhaInputAction.Interact);
                VarginhaTouchInputState.TriggerCarInteract();
                return;
            }

            if (_player != null && _player.NearestInteractable != null && _player.NearestInteractable.Type == PropType.FuscaVehicle)
            {
                VarginhaTouchInputState.TriggerCarInteract();
            }
            else
            {
                VarginhaTouchInputState.TriggerActionPulse(VarginhaInputAction.Interact);
            }
        }

        private TouchActionButton CreateTouchButton(
            RectTransform parent,
            string objectName,
            string caption,
            Vector2 anchorAndPivot,
            Vector2 anchoredPosition,
            Vector2 size,
            bool circular,
            System.Action onPress,
            System.Action onRelease = null)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorAndPivot;
            rect.anchorMax = anchorAndPivot;
            rect.pivot = anchorAndPivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var image = go.GetComponent<UnityEngine.UI.Image>();
            image.sprite = circular ? _circleSprite : _panelSprite;
            image.color = PanelFill;
            image.raycastTarget = true;

            CreateLabel(rect, caption, circular ? 15 : 14, out var tmpLabel, out var fallbackLabel);

            var actionButton = go.AddComponent<TouchActionButton>();
            actionButton.Initialize(image, tmpLabel, fallbackLabel, PanelFill, PanelPressedFill, AccentCyan, onPress, onRelease);
            return actionButton;
        }

        private void CreateLabel(RectTransform parent, string text, int fontSize, out TMP_Text tmpLabel, out UnityEngine.UI.Text fallbackLabel)
        {
            var labelGo = new GameObject("Label", typeof(RectTransform));
            var labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.SetParent(parent, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(4f, 4f);
            labelRect.offsetMax = new Vector2(-4f, -4f);

            if (_font != null)
            {
                var tmp = labelGo.AddComponent<TextMeshProUGUI>();
                tmp.font = _font;
                tmp.fontSize = fontSize;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = PaperColor;
                tmp.raycastTarget = false;
                tmp.text = text;
                tmpLabel = tmp;
                fallbackLabel = null;
            }
            else
            {
                var uiText = labelGo.AddComponent<UnityEngine.UI.Text>();
                uiText.font = _fallbackFont;
                uiText.fontSize = fontSize;
                uiText.fontStyle = FontStyle.Bold;
                uiText.alignment = TextAnchor.MiddleCenter;
                uiText.color = PaperColor;
                uiText.raycastTarget = false;
                uiText.text = text;
                tmpLabel = null;
                fallbackLabel = uiText;
            }
        }

        private void EnsureSpritesAndFonts()
        {
            if (_font == null)
            {
                _font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF") ?? TMP_Settings.defaultFontAsset;
            }

            if (_font == null && _fallbackFont == null)
            {
                _fallbackFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            if (_panelSprite == null)
            {
                _panelTexture = CreateBorderedBoxTexture(32, new Color32(255, 255, 255, 255), new Color32(190, 220, 228, 255));
                _panelSprite = Sprite.Create(_panelTexture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 100f);
            }

            if (_circleSprite == null)
            {
                _circleTexture = CreateCircleTexture(64);
                _circleSprite = Sprite.Create(_circleTexture, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        private static Texture2D CreateBorderedBoxTexture(int size, Color32 fill, Color32 border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "TouchHUD_Box",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool edge = x < 2 || y < 2 || x >= size - 2 || y >= size - 2;
                    pixels[y * size + x] = edge ? border : fill;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateCircleTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "TouchHUD_Circle",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            float outer = half - 1f;
            float innerBorder = outer - 2.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > outer)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    }
                    else if (dist >= innerBorder)
                    {
                        pixels[y * size + x] = new Color32(230, 245, 250, 255);
                    }
                    else
                    {
                        pixels[y * size + x] = new Color32(255, 255, 255, 225);
                    }
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private sealed class VirtualJoystickControl : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            private RectTransform _zoneRect;
            private RectTransform _ringRect;
            private RectTransform _knobRect;
            private UnityEngine.UI.Image _knobImage;
            private float _maxRadius;
            private Color _normalColor;
            private Color _runColor;
            private Vector2 _defaultRingPos;
            private int _activePointerId = int.MinValue;

            public void Initialize(RectTransform ring, RectTransform knob, UnityEngine.UI.Image knobImage,
                float maxRadius, Color normalColor, Color runColor)
            {
                _zoneRect = GetComponent<RectTransform>();
                _ringRect = ring;
                _knobRect = knob;
                _knobImage = knobImage;
                _maxRadius = maxRadius;
                _normalColor = normalColor;
                _runColor = runColor;
                _defaultRingPos = _ringRect.anchoredPosition;
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                if (_activePointerId != int.MinValue) return;
                _activePointerId = eventData.pointerId;

                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_zoneRect, eventData.position, eventData.pressEventCamera, out var localPoint))
                {
                    float pad = _maxRadius + 16f;
                    Rect r = _zoneRect.rect;
                    localPoint.x = Mathf.Clamp(localPoint.x, r.xMin + pad, r.xMax - pad);
                    localPoint.y = Mathf.Clamp(localPoint.y, r.yMin + pad, r.yMax - pad);
                    _ringRect.anchoredPosition = localPoint;
                }

                UpdateStick(eventData);
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (eventData.pointerId != _activePointerId) return;
                UpdateStick(eventData);
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (eventData.pointerId != _activePointerId) return;
                ResetStick();
            }

            private void OnDisable()
            {
                ResetStick();
            }

            public void ResetStick()
            {
                _activePointerId = int.MinValue;
                if (_ringRect != null) _ringRect.anchoredPosition = _defaultRingPos;
                if (_knobRect != null) _knobRect.anchoredPosition = Vector2.zero;
                if (_knobImage != null) _knobImage.color = _normalColor;
                VarginhaTouchInputState.SetMove(Vector2.zero);
            }

            private void UpdateStick(PointerEventData eventData)
            {
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_ringRect, eventData.position, eventData.pressEventCamera, out var offset))
                    return;

                Vector2 clamped = Vector2.ClampMagnitude(offset, _maxRadius);
                _knobRect.anchoredPosition = clamped;

                Vector2 normalized = _maxRadius > 0.01f ? clamped / _maxRadius : Vector2.zero;
                VarginhaTouchInputState.SetMove(normalized);
                if (_knobImage != null)
                {
                    _knobImage.color = VarginhaTouchInputState.IsAutoRunning ? _runColor : _normalColor;
                }
            }
        }

        private sealed class TouchActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            private UnityEngine.UI.Image _image;
            private TMP_Text _tmpLabel;
            private UnityEngine.UI.Text _fallbackLabel;
            private Color _normalColor;
            private Color _pressedColor;
            private Color _accentColor;
            private System.Action _onPress;
            private System.Action _onRelease;
            private int _activePointerId = int.MinValue;

            public void Initialize(
                UnityEngine.UI.Image image,
                TMP_Text tmpLabel,
                UnityEngine.UI.Text fallbackLabel,
                Color normalColor,
                Color pressedColor,
                Color accentColor,
                System.Action onPress,
                System.Action onRelease)
            {
                _image = image;
                _tmpLabel = tmpLabel;
                _fallbackLabel = fallbackLabel;
                _normalColor = normalColor;
                _pressedColor = pressedColor;
                _accentColor = accentColor;
                _onPress = onPress;
                _onRelease = onRelease;
            }

            public void SetCaption(string caption)
            {
                if (_tmpLabel != null) _tmpLabel.text = caption;
                else if (_fallbackLabel != null) _fallbackLabel.text = caption;
            }

            public void SetAccent(Color color)
            {
                _accentColor = color;
                if (_activePointerId == int.MinValue && _image != null)
                {
                    _image.color = Color.Lerp(_normalColor, _accentColor, 0.22f);
                }
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                if (_activePointerId != int.MinValue) return;
                _activePointerId = eventData.pointerId;
                if (_image != null) _image.color = _pressedColor;
                _onPress?.Invoke();
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (eventData.pointerId != _activePointerId) return;
                Release();
            }

            public void OnPointerExit(PointerEventData eventData)
            {
                if (eventData.pointerId != _activePointerId) return;
                Release();
            }

            private void OnDisable()
            {
                if (_activePointerId != int.MinValue) Release();
            }

            private void Release()
            {
                _activePointerId = int.MinValue;
                if (_image != null) _image.color = Color.Lerp(_normalColor, _accentColor, 0.22f);
                _onRelease?.Invoke();
            }
        }
    }
}
