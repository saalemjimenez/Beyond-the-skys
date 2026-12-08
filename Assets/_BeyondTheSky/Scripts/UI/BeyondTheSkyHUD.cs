using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using BeyondTheSky.Core;
using BeyondTheSky.Combat;
using BeyondTheSky.AI;
using BeyondTheSky.World;
using StarterAssets;
using static BeyondTheSky.UI.BronzeUITheme;

namespace BeyondTheSky.UI
{
    /// <summary>
    /// Notificación temporal del sistema.
    /// </summary>
    [System.Serializable]
    public class SystemNotification
    {
        public string tag;
        public string message;
        public float timer = 5.5f;

        public SystemNotification(string tag, string message, float duration = 5.5f)
        {
            this.tag = tag;
            this.message = message;
            this.timer = duration;
        }
    }

    /// <summary>
    /// HUD Minimalista, Menú de Pausa Excluyente [Esc], Ventana de Estadísticas y Equipamiento [I]
    /// con Vista 3D Dinámica del Jugador en Tiempo Real, Notificaciones del Sistema y Badge Ámbar [E].
    /// </summary>
    public partial class BeyondTheSkyHUD : MonoBehaviour
    {
        public static BeyondTheSkyHUD Instance { get; private set; }

        [Header("Estados de Interfaz (Excluyentes)")]
        public bool isPauseMenuOpen = false;
        public bool isStatsAndEquipmentOpen = false;
        public bool isSettingsOpen = false;
        public bool isCheckpointMenuOpen = false;
        public bool showAndroidTouchControls = false;

        [Header("Ajustes del Sistema")]
        public float masterVolume = 1.0f;
        public float sfxVolume = 1.0f;
        public float cameraSensitivity = 1.0f;
        public int graphicsQualityIndex = 2; // 0=Baja, 1=Media, 2=Alta

        private VoxelEnemyAI _activeBoss;

        // Banner diegético
        private string _bannerTitle = "";
        private string _bannerMessage = "";
        private Color _bannerColor = Gold;
        private float _bannerTimer = 0f;

        // Diálogo NPC
        private string _dialogueText = "";
        private bool _dialogueIsGlitch = false;
        private float _dialogueTimer = 0f;

        // Flash de pantalla
        private Color _flashColor = Color.clear;
        private float _flashTimer = 0f;
        private bool _showDeathScreen = false;
        private bool _showPraderasVictory;
        private bool _showCredits;

        public void ShowPraderasVictory()
        {
            OpenPauseMenu();
            _showPraderasVictory = true;
        }
        private readonly List<SystemNotification> _notifications = new List<SystemNotification>();

        private float _uiScale = 1f;
        private Rect _safeArea;
        private float ViewWidth => _safeArea.width / _uiScale;
        private float ViewHeight => _safeArea.height / _uiScale;
        private int _equipmentTab;
        private float BottomControlsHeight => showAndroidTouchControls ? 222f : 0f;

        private void UpdateViewport()
        {
            _safeArea = Screen.safeArea;
            if (_safeArea.width <= 0f || _safeArea.height <= 0f)
                _safeArea = new Rect(0f, 0f, Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));

            bool narrow = _safeArea.width < _safeArea.height * 1.35f;
            float minHeight = narrow ? 790f : 560f;
            if (showAndroidTouchControls) minHeight += 222f;
            float minWidth = narrow ? 408f : 940f;
            if (IsMenuBlockingCombatInput || _showCredits || _showPraderasVictory)
            {
                // Reserve room for notices below interactive menus. End screens
                // have no notices and can use more of a short window.
                minHeight = _showCredits ? 482f : _showPraderasVictory ? 282f :
                    _showDeathScreen ? 152f : isStatsAndEquipmentOpen ? (narrow ? 790f : 704f) :
                    isCheckpointMenuOpen ? 490f : 582f;
                minWidth = _showCredits ? 624f : isSettingsOpen ? 524f :
                    (_showPraderasVictory || _showDeathScreen) ? 504f :
                    (isStatsAndEquipmentOpen || isCheckpointMenuOpen) ? 464f : 408f;
            }
            float preferred = Mathf.Max(1f, _safeArea.height / 720f);
            _uiScale = Mathf.Min(preferred, Mathf.Min(_safeArea.width / minWidth, _safeArea.height / minHeight));
        }

        private Vector2 ScreenToHud(Vector2 pixels)
        {
            return new Vector2(pixels.x - _safeArea.xMin, _safeArea.yMax - pixels.y) / _uiScale;
        }

        // Vista Previa 3D Real del Jugador (RenderTexture + Cámara Dedicada en Capa Aislada)
        private const int PreviewLayer = 31; // Capa 'PlayerPreview'
        private GameObject _previewStageRoot;
        private GameObject _previewModel;
        private Camera _previewCamera;
        private RenderTexture _previewRenderTexture;
        private MeshFilter _previewRightSocket;
        private MeshFilter _previewLeftSocket;

        private PlayerStatsAndSaveSystem _stats;
        private SoulslikeCombatController _combat;

        public PlayerStatsAndSaveSystem Stats => _stats != null ? _stats : (_stats = GetComponent<PlayerStatsAndSaveSystem>() ?? PlayerStatsAndSaveSystem.Instance);
        public SoulslikeCombatController Combat => _combat != null ? _combat : (_combat = GetComponent<SoulslikeCombatController>() ?? SoulslikeCombatController.Instance);

        public bool IsMenuBlockingCombatInput =>
            isPauseMenuOpen || isStatsAndEquipmentOpen || isSettingsOpen || isCheckpointMenuOpen || _showDeathScreen;

        private void Awake()
        {
            if (Instance != null && Instance != this) return;
            Instance = this;

            #if UNITY_ANDROID || UNITY_IOS
            showAndroidTouchControls = true;
            #endif

            masterVolume = PlayerPrefs.GetFloat("BTS_MasterVol", 1.0f);
            sfxVolume = PlayerPrefs.GetFloat("BTS_SfxVol", 1.0f);
            cameraSensitivity = PlayerPrefs.GetFloat("BTS_CamSens", 1.0f);
            graphicsQualityIndex = QualitySettings.GetQualityLevel();
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
        }

        private void Start()
        {
            SetupPlayer3DPreviewRig();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                CleanupPlayer3DPreviewRig();
            }
        }

        // ======================== RIG 3D DE VISTA PREVIA DEL JUGADOR ========================

        private void SetupPlayer3DPreviewRig()
        {
            CleanupPlayer3DPreviewRig();

            // Asegurar que la MainCamera NUNCA renderice la capa de vista previa 3D
            if (Camera.main != null)
            {
                Camera.main.cullingMask &= ~(1 << PreviewLayer);
            }

            // Eliminar cualquier rig residual del editor o recargas previas
            var staleStage = GameObject.Find("[BTS_PlayerPreviewStage]");
            if (staleStage != null)
            {
                Destroy(staleStage);
            }

            // Crear el escenario subterráneo aislado en y = -500f
            _previewStageRoot = new GameObject("[BTS_PlayerPreviewStage]");
            _previewStageRoot.transform.position = new Vector3(0f, -500f, 0f);

            // Clonar la jerarquía visual del jugador para la vista previa de forma segura
            gameObject.SetActive(false);
            _previewModel = Instantiate(gameObject, _previewStageRoot.transform);
            gameObject.SetActive(true);

            _previewModel.name = "PreviewCharacter_Model";
            _previewModel.transform.localPosition = Vector3.zero;
            _previewModel.transform.localRotation = Quaternion.Euler(0f, 15f, 0f);

            // Eliminar scripts en orden estricto de dependencias ([RequireComponent]) antes de activar el clon
            var tpc = _previewModel.GetComponent<StarterAssets.ThirdPersonController>();
            if (tpc != null) DestroyImmediate(tpc);

            var push = _previewModel.GetComponent<StarterAssets.BasicRigidBodyPush>();
            if (push != null) DestroyImmediate(push);

            var inputs = _previewModel.GetComponent<StarterAssets.StarterAssetsInputs>();
            if (inputs != null) DestroyImmediate(inputs);

            var stats = _previewModel.GetComponent<PlayerStatsAndSaveSystem>();
            if (stats != null) DestroyImmediate(stats);

            var combat = _previewModel.GetComponent<SoulslikeCombatController>();
            if (combat != null) DestroyImmediate(combat);

            var hud = _previewModel.GetComponent<BeyondTheSkyHUD>();
            if (hud != null) DestroyImmediate(hud);

            var pixel = _previewModel.GetComponent<Visuals.ProgressivePixelationController>();
            if (pixel != null) DestroyImmediate(pixel);

            // Ahora que ThirdPersonController ya fue removido, se pueden destruir PlayerInput y CharacterController de forma segura
            // También eliminar BeyondTheSkyAudio del clon para no duplicar AudioListener/sources
            var audio = _previewModel.GetComponent<BeyondTheSkyAudio>();
            if (audio != null) DestroyImmediate(audio);

            var pInput = _previewModel.GetComponent<PlayerInput>();
            if (pInput != null) DestroyImmediate(pInput);

            var cc = _previewModel.GetComponent<CharacterController>();
            if (cc != null) DestroyImmediate(cc);

            _previewModel.SetActive(true);

            var anim = _previewModel.GetComponent<Animator>();
            if (anim != null)
            {
                // UnscaledTime permite que el personaje siga animado en reposo mientras el juego está pausado
                anim.updateMode = AnimatorUpdateMode.UnscaledTime;
            }

            // Asignar capa PreviewLayer (31) a todos los objetos del clon
            SetLayerRecursively(_previewStageRoot, PreviewLayer);

            // Localizar los sockets de armas en el clon para sincronizarlos al equipar
            foreach (var mf in _previewModel.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.name.Contains("RightWeaponSocket")) _previewRightSocket = mf;
                if (mf.name.Contains("LeftWeaponSocket"))  _previewLeftSocket = mf;
            }

            // Crear RenderTexture para la vista 3D
            _previewRenderTexture = new RenderTexture(448, 528, 24, RenderTextureFormat.ARGB32)
            {
                name = "RT_Player3D_Preview",
                antiAliasing = 2,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            _previewRenderTexture.Create();

            // Cámara de Vista Previa
            var camObj = new GameObject("PreviewCamera");
            camObj.transform.SetParent(_previewStageRoot.transform);
            camObj.transform.localPosition = new Vector3(0f, 1.13f, 2.65f);
            camObj.transform.localRotation = Quaternion.Euler(3.5f, 180f, 0f);

            _previewCamera = camObj.AddComponent<Camera>();
            _previewCamera.clearFlags = CameraClearFlags.SolidColor;
            _previewCamera.backgroundColor = Inset;
            _previewCamera.cullingMask = 1 << PreviewLayer;
            _previewCamera.nearClipPlane = 0.1f;
            _previewCamera.farClipPlane = 10f;
            _previewCamera.fieldOfView = 44f;
            _previewCamera.targetTexture = _previewRenderTexture;
            _previewCamera.enabled = false; // Solo se activa cuando la ventana de estadísticas está abierta

            // Luz suave para el modelo 3D
            var lightObj = new GameObject("PreviewLight");
            lightObj.transform.SetParent(_previewStageRoot.transform);
            lightObj.transform.localPosition = new Vector3(0.6f, 2.2f, 1.6f);
            lightObj.transform.LookAt(_previewStageRoot.transform.position + Vector3.up * 1.0f);
            lightObj.layer = PreviewLayer;

            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.35f;
            light.color = Ivory;
            light.cullingMask = 1 << PreviewLayer;

            UpdatePreviewWeaponVisuals();
        }

        private void CleanupPlayer3DPreviewRig()
        {
            if (_previewStageRoot != null)
            {
                Destroy(_previewStageRoot);
                _previewStageRoot = null;
            }
            if (_previewRenderTexture != null)
            {
                _previewRenderTexture.Release();
                Destroy(_previewRenderTexture);
                _previewRenderTexture = null;
            }
        }

        private static void SetLayerRecursively(GameObject obj, int newLayer)
        {
            if (obj == null) return;
            obj.layer = newLayer;
            for (int i = 0; i < obj.transform.childCount; i++)
            {
                SetLayerRecursively(obj.transform.GetChild(i).gameObject, newLayer);
            }
        }

        public void UpdatePreviewWeaponVisuals()
        {
            var stats = Stats;
            var combat = Combat;
            if (stats == null || combat == null) return;

            Mesh rightMesh = null;
            Mesh leftMesh = null;

            switch (stats.equippedWeapon)
            {
                case WeaponType.WoodenSword:
                    rightMesh = combat.woodenSwordMesh;
                    leftMesh = null;
                    break;
                case WeaponType.IronSword:
                    rightMesh = combat.ironSwordMesh;
                    leftMesh = null;
                    break;
                case WeaponType.BlackSword:
                    rightMesh = combat.blackSwordMesh;
                    leftMesh = combat.ironSwordMesh != null ? combat.ironSwordMesh : combat.blackSwordMesh;
                    break;
            }

            if (_previewRightSocket != null)
            {
                _previewRightSocket.sharedMesh = rightMesh;
                var mr = _previewRightSocket.GetComponent<MeshRenderer>();
                if (mr != null && combat.voxelWeaponMaterial != null)
                    mr.sharedMaterial = combat.voxelWeaponMaterial;
                _previewRightSocket.gameObject.SetActive(rightMesh != null);
            }

            if (_previewLeftSocket != null)
            {
                _previewLeftSocket.sharedMesh = leftMesh;
                var mr = _previewLeftSocket.GetComponent<MeshRenderer>();
                if (mr != null && combat.voxelWeaponMaterial != null)
                    mr.sharedMaterial = combat.voxelWeaponMaterial;
                _previewLeftSocket.gameObject.SetActive(leftMesh != null);
            }
        }

        // ======================== GESTIÓN DE INPUT Y ESTADOS EXCLUYENTES ========================

        private void Update()
        {
            UpdateViewport();
            ReadTouchControls();
            if (_bannerTimer > 0f) _bannerTimer -= Time.deltaTime;
            if (_dialogueTimer > 0f) _dialogueTimer -= Time.deltaTime;
            if (_flashTimer > 0f) _flashTimer -= Time.deltaTime;

            for (int i = _notifications.Count - 1; i >= 0; i--)
            {
                _notifications[i].timer -= Time.unscaledDeltaTime;
                if (_notifications[i].timer <= 0f)
                    _notifications.RemoveAt(i);
            }

            // Habilitar la cámara de preview 3D SOLO mientras la ventana de estadísticas esté abierta
            if (_previewCamera != null)
            {
                _previewCamera.enabled = isStatsAndEquipmentOpen;
            }

            var kb = Keyboard.current;
            if (_showPraderasVictory)
            {
                if (kb != null && kb.escapeKey.wasPressedThisFrame) ResumeGame();
                return;
            }
            if (kb != null)
            {
                if (kb.f1Key.wasPressedThisFrame)
                    showAndroidTouchControls = !showAndroidTouchControls;

                // TECLA 'I': Abre y cierra ÚNICAMENTE la ventana de Estadísticas y Equipamiento
                if (kb.iKey.wasPressedThisFrame)
                {
                    if (isPauseMenuOpen || isSettingsOpen)
                    {
                        // No interfiere con pausa
                    }
                    else
                    {
                        ToggleStatsAndEquipment();
                    }
                }

                // TECLA 'Esc': Reglas estrictas del GDD y Requerimiento
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    if (isSettingsOpen)
                    {
                        // Desde ajustes, vuelve a la pausa
                        isSettingsOpen = false;
                        isPauseMenuOpen = true;
                    }
                    else if (isStatsAndEquipmentOpen)
                    {
                        // "Si el panel de estadísticas está abierto y pulso Esc, ciérralo y muestra solo el menú de pausa. Nunca dejes ambos visibles a la vez."
                        isStatsAndEquipmentOpen = false;
                        OpenPauseMenu();
                    }
                    else if (isCheckpointMenuOpen)
                    {
                        CloseCheckpointMenu();
                    }
                    else if (isPauseMenuOpen)
                    {
                        // "Esc abre y cierra únicamente el menú de pausa."
                        ResumeGame();
                    }
                    else
                    {
                        // Desde el juego, abre únicamente el menú de pausa
                        OpenPauseMenu();
                    }
                }
            }
        }

        public void OpenPauseMenu()
        {
            isPauseMenuOpen = true;
            isStatsAndEquipmentOpen = false;
            isSettingsOpen = false;
            isCheckpointMenuOpen = false;
            Time.timeScale = 0f;

            if (_previewCamera != null) _previewCamera.enabled = false;

            var inputs = GetComponent<StarterAssetsInputs>();
            if (inputs != null)
            {
                inputs.cursorLocked = false;
                inputs.cursorInputForLook = false;
                inputs.MoveInput(Vector2.zero);
                inputs.LookInput(Vector2.zero);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void ToggleStatsAndEquipment()
        {
            if (isStatsAndEquipmentOpen)
            {
                ResumeGame();
            }
            else
            {
                isStatsAndEquipmentOpen = true;
                isPauseMenuOpen = false;
                isSettingsOpen = false;
                isCheckpointMenuOpen = false;
                Time.timeScale = 0f;

                if (_previewCamera != null) _previewCamera.enabled = true;

                var inputs = GetComponent<StarterAssetsInputs>();
                if (inputs != null)
                {
                    inputs.cursorLocked = false;
                    inputs.cursorInputForLook = false;
                    inputs.MoveInput(Vector2.zero);
                    inputs.LookInput(Vector2.zero);
                }

                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                UpdatePreviewWeaponVisuals();
            }
        }

        public void ResumeGame()
        {
            _showCredits = false;
            _showPraderasVictory = false;
            isPauseMenuOpen = false;
            isStatsAndEquipmentOpen = false;
            isSettingsOpen = false;
            isCheckpointMenuOpen = false;
            Time.timeScale = 1f;

            if (_previewCamera != null) _previewCamera.enabled = false;

            var inputs = GetComponent<StarterAssetsInputs>();
            if (inputs != null)
            {
                inputs.cursorLocked = true;
                inputs.cursorInputForLook = true;
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void SetActiveBoss(VoxelEnemyAI boss) => _activeBoss = boss;

        public void ShowNotification(string tag, string message, float duration = 5.5f)
        {
            if (_notifications.Count >= 4)
                _notifications.RemoveAt(0);
            _notifications.Add(new SystemNotification(tag, message, duration));
        }

        public void ShowDiegeticBanner(string title, string message, Color accent, float duration)
        {
            _bannerTitle = title;
            _bannerMessage = message;
            _bannerColor = AlertAccent(accent);
            _bannerTimer = duration;
        }

        public void ShowDialogue(string text, bool isGlitch)
        {
            _dialogueText = text;
            _dialogueIsGlitch = isGlitch;
            _dialogueTimer = 6.5f;
        }

        public void TriggerScreenFlash(Color color, float duration)
        {
            _flashColor = color;
            _flashTimer = duration;
        }

        public void OpenCheckpointMenu()
        {
            isCheckpointMenuOpen = true;
            isPauseMenuOpen = false;
            isStatsAndEquipmentOpen = false;
            isSettingsOpen = false;

            var inputs = GetComponent<StarterAssetsInputs>();
            if (inputs != null)
            {
                inputs.cursorLocked = false;
                inputs.cursorInputForLook = false;
                inputs.MoveInput(Vector2.zero);
                inputs.LookInput(Vector2.zero);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void CloseCheckpointMenu()
        {
            isCheckpointMenuOpen = false;
            ResumeGame();
        }

        public void ShowDeathScreen() => _showDeathScreen = true;
        public void HideDeathScreen() => _showDeathScreen = false;

        // ======================== RENDERIZADO ONGUI (VENTANAS EXCLUYENTES) ========================

        private void OnGUI()
        {
            UpdateViewport();
            Matrix4x4 previous = GUI.matrix;
            var origin = new Vector3(_safeArea.xMin, Screen.height - _safeArea.yMax, 0f);
            GUI.matrix = previous * Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(_uiScale, _uiScale, 1f));
            try
            {
                DrawInterface();
            }
            finally
            {
                GUI.matrix = previous;
            }
        }

        private void DrawInterface()
        {
            if (_showCredits)
            {
                DrawRect(new Rect(0, 0, ViewWidth, ViewHeight), Panel);
                var credits = new Rect((ViewWidth - 600f) / 2, (ViewHeight - 450f) / 2, 600, 450);
                DrawWindow(credits, "Beyond the Sky");
                DrawLabel(new Rect(credits.x, credits.y + 68, 600, 32), "Créditos", 24, FontStyle.Bold, Gold, TextAnchor.MiddleCenter);
                DrawLabel(new Rect(credits.x, credits.y + 112, 600, 200),
                    "Salem Román Jiménez\nJuan Pablo Esquivel Castillo\nJonathan Barrera Calderón\nÁngel Daniel Aguilar Popoca\nLeonardo Obed Sánchez Rocha\nFredy Julián Catarino Merino",
                    20, FontStyle.Normal, Ivory, TextAnchor.MiddleCenter);
                if (DrawBronzeButton(new Rect(credits.x + 44, credits.y + 355, 240, 45), "Seguir explorando")) ResumeGame();
                if (DrawBronzeButton(new Rect(credits.x + 316, credits.y + 355, 240, 45), "Volver al inicio", true))
                {
                    ResumeGame();
                    UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
                }
                return;
            }
            if (_showPraderasVictory)
            {
                DrawRect(new Rect(0, 0, ViewWidth, ViewHeight), Veil);
                var panel = new Rect((ViewWidth - 480f) / 2, (ViewHeight - 250f) / 2, 480f, 250f);
                bool final = Stats.campaign.area == 3;
                DrawWindow(panel, final ? "Registro del Administrador" : "Praderas del Origen");
                DrawLabel(new Rect(panel.x + 22, panel.y + 70, 436, 34), final ? "Campaña completada" : "Nivel 1 completado", 20, FontStyle.Bold, Gold, TextAnchor.MiddleCenter);
                DrawLabel(new Rect(panel.x + 30, panel.y + 107, 420, 42), final ? "Usuarios activos: 1. Tu identidad no consta en el registro. La opción de salida está deshabilitada." : "El Centinela ha caído. El sello del Bosque Fragmentado se ha abierto.", 14, FontStyle.Normal, Ivory, TextAnchor.MiddleCenter);
                if (DrawBronzeButton(new Rect(panel.x + 30, panel.y + 170, 200, 42), final ? "Ver créditos" : "Entrar al bosque", true))
                {
                    if (final) _showCredits = true;
                    else
                    {
                        ResumeGame();
                        PraderasRoute.Instance.Travel(Stats, 2);
                    }
                }
                if (DrawBronzeButton(new Rect(panel.x + 250, panel.y + 170, 200, 42), "Volver al inicio"))
                {
                    ResumeGame();
                    UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
                }
                return;
            }
            var stats = Stats;
            var combat = Combat;

            // 1. Overlay de Visión Fragmentada / Daño
            if (combat != null && combat.isFragmentedVisionActive)
            {
                DrawRect(new Rect(0, 0, ViewWidth, ViewHeight), new Color(0.08f, 0.55f, 0.78f, 0.16f));
                DrawBorderRect(new Rect(8, 8, ViewWidth - 16, ViewHeight - 16), new Color(0.28f, 0.92f, 1.0f, 0.55f), 2f);
            }
            if (_flashTimer > 0f)
            {
                Color c = _flashColor;
                c.a *= Mathf.Clamp01(_flashTimer * 4f);
                DrawRect(new Rect(0, 0, ViewWidth, ViewHeight), c);
            }

            bool hasModal = isPauseMenuOpen || isSettingsOpen || isStatsAndEquipmentOpen || isCheckpointMenuOpen;
            if (_showDeathScreen)
            {
                DrawDeathScreenOverlay();
                return;
            }
            if (!hasModal) DrawGameplayHud(stats, combat);

            if (hasModal)
                DrawRect(new Rect(0f, 0f, ViewWidth, ViewHeight), Veil);
            if (isPauseMenuOpen) DrawPauseMenuModal(stats);
            else if (isSettingsOpen) DrawSettingsModal();
            else if (isStatsAndEquipmentOpen) DrawStatsAndEquipmentModal(stats, combat);
            else if (isCheckpointMenuOpen && stats != null) DrawCheckpointModal(stats);

            bool stackedPrompt = !hasModal && ViewWidth < 610f && combat != null && combat.nearbyInteractable != null;
            float messagesBottom = ViewHeight - (hasModal ? 12f : BottomControlsHeight + 114f);
            if (stackedPrompt) messagesBottom -= 84f;
            if (_notifications.Count > 0) messagesBottom = DrawSystemNotificationsBanner(hasModal, messagesBottom);
            if (!hasModal && _dialogueTimer > 0f) DrawDialogueBox(messagesBottom);
        }

        private void DrawGameplayHud(PlayerStatsAndSaveSystem stats, SoulslikeCombatController combat)
        {
            if (stats != null)
            {
                DrawTopLeftStatusBars(stats);
                DrawTopCenterObjectiveAndBoss(stats);
            }
            else if (_bannerTimer > 0f) DrawDiegeticBanner(ObjectiveRect);

            if (combat != null && combat.lockedTarget != null && combat.lockedTarget.IsAlive)
            {
                DrawLockOnReticle(combat.lockedTarget);
            }

            if (combat != null && combat.nearbyInteractable != null && !IsMenuBlockingCombatInput)
            {
                DrawInteractPrompt(combat.nearbyInteractable, combat);
            }

            if (stats != null)
            {
                DrawBottomLeftEquipment(stats, combat);
            }


            if (showAndroidTouchControls && !IsMenuBlockingCombatInput && combat != null)
            {
                DrawAndroidTouchControls(combat);
            }

        }

        // ======================== VENTANA 1: MENÚ DE PAUSA (CENTRADO Y LIMPIO) ========================

        private void DrawPauseMenuModal(PlayerStatsAndSaveSystem stats)
        {
            float pw = 380f;
            float ph = 396f;
            float px = (ViewWidth - pw) * 0.5f;
            float py = (ViewHeight - ph) * 0.5f;
            Rect rect = new Rect(px, py, pw, ph);

            DrawWindow(rect, "Pausa");

            float btnX = px + 30f;
            float btnW = pw - 60f;
            float btnH = 40f;
            float curY = py + 84f;
            float spacing = 52f;

            // 1. Continuar Juego
            if (DrawBronzeButton(new Rect(btnX, curY, btnW, btnH), "Continuar", true))
            {
                ResumeGame();
            }

            // 2. Ajustes / Opciones
            if (DrawBronzeButton(new Rect(btnX, curY + spacing, btnW, btnH), "Ajustes"))
            {
                isSettingsOpen = true;
                isPauseMenuOpen = false;
            }

            // 3. Guardar Partida
            if (DrawBronzeButton(new Rect(btnX, curY + spacing * 2, btnW, btnH), "Guardar partida"))
            {
                if (stats != null) stats.SaveCurrentGame();
            }

            // 4. Cargar Partida
            if (DrawBronzeButton(new Rect(btnX, curY + spacing * 3, btnW, btnH), "Cargar partida"))
            {
                if (stats != null && stats.LoadSavedGame())
                    ShowNotification("SISTEMA", "Partida cargada exitosamente.");
                else
                    ShowNotification("ERROR", "No se encontró archivo de guardado previo.");
            }

            // 5. Volver al Título Principal
            if (DrawBronzeButton(new Rect(btnX, curY + spacing * 4, btnW, btnH), "Volver al inicio"))
            {
                Time.timeScale = 1f;
                UnityEngine.SceneManagement.SceneManager.LoadScene(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
                return;
            }

            DrawLabel(new Rect(px, py + ph - 47f, pw, 25f), "Esc   ·   Continuar", 11, FontStyle.Normal, Muted, TextAnchor.MiddleCenter);
        }

        // ======================== VENTANA 2: ESTADÍSTICAS Y EQUIPAMIENTO (MODELO 3D REAL) ========================

        private void DrawStatsAndEquipmentModal(PlayerStatsAndSaveSystem stats, SoulslikeCombatController combat)
        {
            if (stats == null) stats = Stats;
            if (combat == null) combat = Combat;
            if (stats == null) return;

            bool compact = ViewWidth < 880f;
            float w = compact ? 440f : 840f;
            float h = compact ? 616f : 530f;
            float x = (ViewWidth - w) * 0.5f;
            float y = (ViewHeight - h) * 0.5f;
            DrawWindow(new Rect(x, y, w, h), "Estadísticas y equipamiento", 50f);
            float columnY = y + 58f;
            if (compact)
            {
                string[] tabs = { "Atributos", "Personaje", "Equipo" };
                for (int i = 0; i < tabs.Length; i++)
                    if (DrawBronzeButton(new Rect(x + 16f + i * 138f, columnY, 132f, 33f), tabs[i], _equipmentTab == i, 14))
                        _equipmentTab = i;
                columnY += 42f;
            }
            else
            {
                DrawLabel(new Rect(x + w - 220f, y + 14f, 200f, 24f), "I   ·   Cerrar",
                    11, FontStyle.Normal, Muted, TextAnchor.MiddleRight);
            }

            if (!compact || _equipmentTab == 0)
                DrawAttributes(stats, combat, x + 18f, columnY, compact ? w - 36f : 245f, 456f);
            if (!compact || _equipmentTab == 1)
                DrawCharacter(stats, compact ? x + (w - 286f) / 2f : x + 279f, columnY, 286f, 456f);
            if (!compact || _equipmentTab == 2)
                DrawEquipment(stats, combat, compact ? x + 18f : x + 581f, columnY, compact ? w - 36f : 245f, 456f);
            if (compact && _equipmentTab != 2 &&
                DrawBronzeButton(new Rect(x + w / 2f - 88f, columnY + 466f, 176f, 36f), "Cerrar panel", false, 12))
                ResumeGame();
        }

        private void DrawAttributes(PlayerStatsAndSaveSystem stats, SoulslikeCombatController combat, float c1X, float c1Y, float c1W, float c1H)
        {
            Rect c1Rect = new Rect(c1X, c1Y, c1W, c1H);

            DrawRect(c1Rect, Inset);
            DrawBorderRect(c1Rect, DarkBronze, 1f);

            DrawLabel(new Rect(c1X + 14f, c1Y + 12f, c1W - 28f, 20f),
                "ATRIBUTOS", 11, FontStyle.Bold, Gold);

            float lineY = c1Y + 38f;
            float lineH = 22f;

            DrawLabel(new Rect(c1X + 14f, lineY, c1W - 28f, lineH),
                $"Nivel de Personaje:  Nv. {stats.playerLevel}", 11, FontStyle.Bold, Color.white);
            lineY += lineH;

            DrawLabel(new Rect(c1X + 14f, lineY, c1W - 28f, lineH),
                $"Fragmentos XP:  {stats.currentXP} / {stats.NextLevelXPCost}", 10, FontStyle.Normal, Ivory);
            lineY += lineH;

            DrawLabel(new Rect(c1X + 14f, lineY, c1W - 28f, lineH),
                $"Ecos de la Instancia:  {stats.ecos}", 10, FontStyle.Normal, new Color(1.0f, 0.88f, 0.45f));
            lineY += lineH;

            DrawLabel(new Rect(c1X + 14f, lineY, c1W - 28f, lineH),
                $"Frascos de Memoria:  {stats.currentFlasks} / {stats.maxFlasks}", 10, FontStyle.Normal, new Color(0.55f, 0.95f, 0.65f));
            lineY += lineH;

            DrawLabel(new Rect(c1X + 14f, lineY, c1W - 28f, lineH),
                $"Fragmentos Inestables:  {stats.unstableFragments} / 3", 10, FontStyle.Normal, new Color(0.75f, 0.55f, 1.0f));
            lineY += lineH + 8f;

            // Separador
            DrawRect(new Rect(c1X + 12f, lineY, c1W - 24f, 1f), DarkBronze);
            lineY += 10f;

            // Vitalidad y Barra
            DrawLabel(new Rect(c1X + 14f, lineY, c1W - 28f, lineH),
                $"Vitalidad ({stats.vitality}): {Mathf.CeilToInt(stats.currentHP)} / {Mathf.RoundToInt(stats.MaxHP)} HP",
                11, FontStyle.Bold, new Color(1.0f, 0.6f, 0.6f));
            lineY += lineH;

            float hpPct = Mathf.Clamp01(stats.currentHP / Mathf.Max(1f, stats.MaxHP));
            DrawRect(new Rect(c1X + 14f, lineY, c1W - 28f, 12f), new Color(0.2f, 0.05f, 0.06f, 0.9f));
            DrawRect(new Rect(c1X + 14f, lineY, (c1W - 28f) * hpPct, 12f), new Color(0.85f, 0.15f, 0.20f, 0.95f));
            lineY += 20f;

            // Resistencia y Barra
            DrawLabel(new Rect(c1X + 14f, lineY, c1W - 28f, lineH),
                $"Resistencia ({stats.endurance}): {Mathf.CeilToInt(stats.currentStamina)} / {Mathf.RoundToInt(stats.MaxStamina)} ST",
                11, FontStyle.Bold, new Color(0.6f, 1.0f, 0.7f));
            lineY += lineH;

            float stPct = Mathf.Clamp01(stats.currentStamina / Mathf.Max(1f, stats.MaxStamina));
            DrawRect(new Rect(c1X + 14f, lineY, c1W - 28f, 12f), new Color(0.05f, 0.18f, 0.08f, 0.9f));
            DrawRect(new Rect(c1X + 14f, lineY, (c1W - 28f) * stPct, 12f), new Color(0.22f, 0.78f, 0.32f, 0.95f));
            lineY += 20f;

            // Fuerza y Daño Físico
            int lightDmg = combat != null ? combat.GetAttackDamage(false) : 15;
            int heavyDmg = combat != null ? combat.GetAttackDamage(true) : 26;
            DrawLabel(new Rect(c1X + 14f, lineY, c1W - 28f, lineH),
                $"Fuerza ({stats.strength}): +{(int)((stats.strength - 1) * 16)}% Daño",
                11, FontStyle.Bold, new Color(1.0f, 0.85f, 0.45f));
            lineY += lineH;

            DrawLabel(new Rect(c1X + 14f, lineY, c1W - 28f, 36f),
                $"• Ataque Ligero: {lightDmg} DMG\n• Tajo Rompepostura: {heavyDmg} DMG",
                10, FontStyle.Normal, Ivory);
            lineY += 38f;

            // Estado de degradación de píxeles
            int pStage = stats.playerLevel >= 8 ? 3 : (stats.playerLevel >= 5 ? 2 : (stats.playerLevel >= 2 ? 1 : 0));
            DrawLabel(new Rect(c1X + 14f, lineY, c1W - 28f, 40f),
                $"Degradación Visual: Etapa {pStage}/3\n[Shader de Pixelación Progresiva]",
                9, FontStyle.Italic, Muted);
        }

        private void DrawCharacter(PlayerStatsAndSaveSystem stats, float c2X, float c2Y, float c2W, float c2H)
        {
            Rect c2Rect = new Rect(c2X, c2Y, c2W, c2H);

            DrawRect(c2Rect, Inset);
            DrawBorderRect(c2Rect, DarkBronze, 1f);

            DrawLabel(new Rect(c2X + 14f, c2Y + 12f, c2W - 28f, 20f),
                "PERSONAJE", 11, FontStyle.Bold, Gold, TextAnchor.MiddleCenter);

            // Espacio de RenderTexture
            Rect previewRect = new Rect(c2X + 12f, c2Y + 36f, c2W - 24f, 310f);
            if (_previewRenderTexture != null)
            {
                GUI.DrawTexture(previewRect, _previewRenderTexture, ScaleMode.StretchToFill);
            }
            else
            {
                DrawRect(previewRect, Panel);
                DrawLabel(previewRect, "Cargando modelo 3D…", 11, FontStyle.Italic, Gold, TextAnchor.MiddleCenter);
            }
            DrawBorderRect(previewRect, Bronze, 1f);

            // Interacción: Arrastrar con ratón para rotar el modelo 3D 360 grados
            Event e = Event.current;
            if (previewRect.Contains(e.mousePosition))
            {
                if (e.type == EventType.MouseDrag && e.button == 0 && _previewModel != null)
                {
                    _previewModel.transform.Rotate(Vector3.up, -e.delta.x * 0.9f);
                    e.Use();
                }
            }

            DrawLabel(new Rect(c2X + 12f, c2Y + 350f, c2W - 24f, 18f),
                "[ Arrastra con el ratón para rotar 360° ]", 9, FontStyle.Italic, Muted, TextAnchor.MiddleCenter);

            // Resumen de Arma en mano del modelo
            float infoY = c2Y + 372f;
            DrawRect(new Rect(c2X + 12f, infoY, c2W - 24f, 74f), Panel);
            DrawBorderRect(new Rect(c2X + 12f, infoY, c2W - 24f, 74f), DarkBronze, 1f);

            DrawLabel(new Rect(c2X + 20f, infoY + 6f, c2W - 40f, 20f),
                $"ARMA: {stats.EquippedWeaponName.ToUpper()}", 11, FontStyle.Bold, new Color(1.0f, 0.88f, 0.45f));

            string specLine = stats.equippedWeapon == WeaponType.None ? "Busca la espada de madera en el altar del sendero."
                : stats.equippedWeapon == WeaponType.WoodenSword
                ? "Daño Base: 15 | Estamina: 18 | Postura: 25\nTalla de roble del Altar de las Praderas."
                : (stats.equippedWeapon == WeaponType.IronSword
                    ? "Daño Base: 26 | Estamina: 24 | Postura: 45\nHoja de acero templado de alto alcance."
                    : "Daño Base: 40 | Estamina: 28 | Postura: 65\nCorte dual oscuro de fragmentos inestables.");

            DrawLabel(new Rect(c2X + 20f, infoY + 28f, c2W - 40f, 40f),
                specLine, 9, FontStyle.Normal, Ivory);
        }

        private void DrawEquipment(PlayerStatsAndSaveSystem stats, SoulslikeCombatController combat, float c3X, float c3Y, float c3W, float c3H)
        {
            Rect c3Rect = new Rect(c3X, c3Y, c3W, c3H);

            DrawRect(c3Rect, Inset);
            DrawBorderRect(c3Rect, DarkBronze, 1f);

            DrawLabel(new Rect(c3X + 14f, c3Y + 12f, c3W - 28f, 20f),
                "EQUIPAMIENTO", 11, FontStyle.Bold, Gold);

            float eqY = c3Y + 38f;

            // 1. Espada de Madera
            bool isWoodEquipped = stats.equippedWeapon == WeaponType.WoodenSword;
            if (stats.unlockedWoodenSword)
            {
                string woodLabel = isWoodEquipped ? "• Espada de Madera [EQUIPADA]" : "Equipar Espada de Madera";
                if (DrawBronzeButton(new Rect(c3X + 14f, eqY, c3W - 28f, 36f), woodLabel, isWoodEquipped, 10))
                {
                    stats.EquipWeapon(WeaponType.WoodenSword);
                    combat.RefreshWeaponVisuals();
                    UpdatePreviewWeaponVisuals();
                    ShowNotification("EQUIPAMIENTO", "Espada de Madera empuñada.");
                }
            }
            else
            {
                DrawBronzeButton(new Rect(c3X + 14f, eqY, c3W - 28f, 36f), "[Espada Madera - Altar]", false, 10);
            }
            eqY += 46f;

            // 2. Espada de Hierro
            bool isIronEquipped = stats.equippedWeapon == WeaponType.IronSword;
            if (stats.unlockedIronSword)
            {
                string ironLabel = isIronEquipped ? "• Espada de Hierro [EQUIPADA]" : "Equipar Espada de Hierro";
                if (DrawBronzeButton(new Rect(c3X + 14f, eqY, c3W - 28f, 36f), ironLabel, isIronEquipped, 10))
                {
                    stats.EquipWeapon(WeaponType.IronSword);
                    combat.RefreshWeaponVisuals();
                    UpdatePreviewWeaponVisuals();
                    ShowNotification("EQUIPAMIENTO", "Espada de Hierro empuñada.");
                }
            }
            else
            {
                DrawBronzeButton(new Rect(c3X + 14f, eqY, c3W - 28f, 36f), "[Espada Hierro - En Cofre]", false, 10);
            }
            eqY += 46f;

            // 3. Espada Negra
            bool isBlackEquipped = stats.equippedWeapon == WeaponType.BlackSword;
            if (stats.unlockedBlackSword)
            {
                string blackLabel = isBlackEquipped ? "• Espada Negra [EQUIPADA]" : "Equipar Espada Negra (Dual)";
                if (DrawBronzeButton(new Rect(c3X + 14f, eqY, c3W - 28f, 36f), blackLabel, isBlackEquipped, 10))
                {
                    stats.EquipWeapon(WeaponType.BlackSword);
                    combat.RefreshWeaponVisuals();
                    UpdatePreviewWeaponVisuals();
                    ShowNotification("EQUIPAMIENTO", "Espada Negra (Dual Wield) empuñada.");
                }
            }
            else
            {
                DrawBronzeButton(new Rect(c3X + 14f, eqY, c3W - 28f, 36f), $"[Espada Negra: {stats.unstableFragments}/3 Frag.]", false, 10);
            }
            eqY += 56f;

            // Ranuras Pasivas / Atuendo
            DrawRect(new Rect(c3X + 12f, eqY, c3W - 24f, 1f), DarkBronze);
            eqY += 10f;

            DrawLabel(new Rect(c3X + 14f, eqY, c3W - 28f, 20f),
                "• Armadura: Túnica de Errante", 10, FontStyle.Normal, Color.white);
            eqY += 22f;

            DrawLabel(new Rect(c3X + 14f, eqY, c3W - 28f, 20f),
                "• Vaina: Cuero Reforzado", 10, FontStyle.Normal, Color.white);
            eqY += 22f;

            DrawLabel(new Rect(c3X + 14f, eqY, c3W - 28f, 20f),
                $"• Curación: Frasco de Memoria ({stats.currentFlasks})", 10, FontStyle.Normal, new Color(0.55f, 0.95f, 0.65f));
            eqY += 22f;

            DrawLabel(new Rect(c3X + 14f, eqY, c3W - 28f, 20f),
                $"• Reliquia: Resonancia ({stats.unstableFragments}/3)", 10, FontStyle.Normal, new Color(0.75f, 0.55f, 1.0f));
            eqY += 34f;

            // Botón Cerrar
            if (DrawBronzeButton(new Rect(c3X + 24f, c3Y + c3H - 46f, c3W - 48f, 36f), "Cerrar Panel [I]", false, 11))
            {
                ResumeGame();
            }
        }

        // ======================== VENTANA DE AJUSTES DEL SISTEMA ========================

        private void DrawSettingsModal()
        {
            float sw = 500f;
            float sh = 408f;
            float sx = (ViewWidth - sw) * 0.5f;
            float sy = (ViewHeight - sh) * 0.5f;
            Rect rect = new Rect(sx, sy, sw, sh);

            DrawWindow(rect, "Ajustes");

            float optX = sx + 40f;
            float optW = sw - 80f;
            float curY = sy + 80f;

            // 1. Volumen Maestro
            DrawLabel(new Rect(optX, curY, optW, 20f),
                $"VOLUMEN GENERAL: {(int)(masterVolume * 100)}%", 11, FontStyle.Bold, Color.white);
            masterVolume = DrawBronzeSlider(new Rect(optX, curY + 22f, optW, 20f), masterVolume);
            AudioListener.volume = masterVolume;
            curY += 50f;

            // 2. Efectos y Combate
            DrawLabel(new Rect(optX, curY, optW, 20f),
                $"EFECTOS Y COMBATE: {(int)(sfxVolume * 100)}%", 11, FontStyle.Bold, Color.white);
            sfxVolume = DrawBronzeSlider(new Rect(optX, curY + 22f, optW, 20f), sfxVolume);
            curY += 50f;

            // 3. Calidad Gráfica
            DrawLabel(new Rect(optX, curY, optW, 20f),
                "CALIDAD GRÁFICA:", 11, FontStyle.Bold, Color.white);
            string[] qualityLevels = QualitySettings.names;
            float qualityWidth = (optW + 8f) / qualityLevels.Length - 8f;
            for (int i = 0; i < qualityLevels.Length; i++)
            {
                Rect option = new Rect(optX + i * (qualityWidth + 8f), curY + 22f, qualityWidth, 30f);
                if (DrawBronzeButton(option, qualityLevels[i], graphicsQualityIndex == i, 11))
                {
                    graphicsQualityIndex = i;
                    QualitySettings.SetQualityLevel(i, true);
                }
            }
            curY += 60f;

            // 4. Sensibilidad de Cámara
            DrawLabel(new Rect(optX, curY, optW, 20f),
                $"SENSIBILIDAD DE CÁMARA: {cameraSensitivity:0.0}x", 11, FontStyle.Bold, Color.white);
            float sW = 60f;
            if (DrawBronzeButton(new Rect(optX, curY + 22f, sW, 28f), "[ - ]", false, 11))
            {
                cameraSensitivity = Mathf.Max(0.4f, cameraSensitivity - 0.2f);
            }
            DrawLabel(new Rect(optX + sW + 10f, curY + 24f, 80f, 24f), $"{cameraSensitivity:0.0}x", 12, FontStyle.Bold, Gold);
            if (DrawBronzeButton(new Rect(optX + sW + 90f, curY + 22f, sW, 28f), "[ + ]", false, 11))
            {
                cameraSensitivity = Mathf.Min(3.0f, cameraSensitivity + 0.2f);
            }
            curY += 56f;

            // 5. Controles Táctiles Android
            string touchLabel = showAndroidTouchControls ? "Controles Táctiles Android: [ACTIVADOS]" : "Controles Táctiles Android: [DESACTIVADOS]";
            if (DrawBronzeButton(new Rect(optX, curY, optW, 32f), touchLabel, showAndroidTouchControls, 10))
            {
                showAndroidTouchControls = !showAndroidTouchControls;
            }
            curY += 46f;

            // Botones
            float bW2 = (optW - 16f) / 2f;
            if (DrawBronzeButton(new Rect(optX, curY, bW2, 34f), "Guardar Cambios", true, 11))
            {
                PlayerPrefs.SetFloat("BTS_MasterVol", masterVolume);
                PlayerPrefs.SetFloat("BTS_SfxVol", sfxVolume);
                PlayerPrefs.SetFloat("BTS_CamSens", cameraSensitivity);
                PlayerPrefs.Save();
                ShowNotification("SISTEMA", "Ajustes del sistema guardados correctamente.");
                isSettingsOpen = false;
                isPauseMenuOpen = true;
            }

            if (DrawBronzeButton(new Rect(optX + bW2 + 16f, curY, bW2, 34f), "Volver a Pausa [Esc]", false, 11))
            {
                isSettingsOpen = false;
                isPauseMenuOpen = true;
            }
        }

        // ======================== AVISO DE INTERACCIÓN ========================

        private void DrawInteractPrompt(InteractableProp prop, SoulslikeCombatController combat)
        {
            float bw = 220f;
            float bh = 76f;
            float bx = ViewWidth - bw - 16f;
            float by = ViewHeight - BottomControlsHeight - bh - 20f;
            if (ViewWidth < 610f) by = ViewHeight - BottomControlsHeight - 192f;
            Rect rect = new Rect(bx, by, bw, bh);

            DrawPanel(rect, Gold, true);

            DrawLabel(new Rect(bx, by + 10f, bw, 24f),
                showAndroidTouchControls ? "INTERACTUAR" : "E   ·   INTERACTUAR", 15, FontStyle.Bold, Gold, TextAnchor.MiddleCenter);

            string subtitle = prop.GetSubtitle();
            DrawLabel(new Rect(bx + 12f, by + 33f, bw - 24f, 33f),
                subtitle, 12, FontStyle.Normal, Ivory, TextAnchor.MiddleCenter);

            if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
            {
                combat.PerformInteract();
            }
        }

        // ======================== NOTIFICACIONES DEL SISTEMA ========================

        private float DrawSystemNotificationsBanner(bool hasModal, float bottom)
        {
            float width = Mathf.Min(560f, ViewWidth - 32f);
            float messageX = width < 480f ? 120f : 172f;
            float messageWidth = width - messageX - 18f;
            int count = Mathf.Min(hasModal ? 1 : 3, _notifications.Count);
            var messageStyle = LabelStyle(13, FontStyle.Normal, Ivory, TextAnchor.MiddleLeft);
            float height = 22f;
            for (int i = _notifications.Count - count; i < _notifications.Count; i++)
                height += Mathf.Max(34f, messageStyle.CalcHeight(new GUIContent(_notifications[i].message), messageWidth));
            float x = (ViewWidth - width) * 0.5f;
            float y = bottom - height;
            var rect = new Rect(x, y, width, height);
            DrawPanel(rect, Gold, true);

            float rowY = y + 11f;
            for (int i = 0; i < count; i++)
            {
                var notif = _notifications[_notifications.Count - count + i];
                float lineHeight = Mathf.Max(34f, messageStyle.CalcHeight(new GUIContent(notif.message), messageWidth));
                float opacity = Mathf.Clamp01(notif.timer);
                Color accent = notif.tag == "ERROR" || notif.tag == "SYS_ALERTA" ? Warning : Gold;
                accent.a = opacity;
                Color messageColor = Ivory;
                messageColor.a = opacity;
                DrawRect(new Rect(x + 16f, rowY + 6f, 2f, lineHeight - 12f), accent);
                DrawLabel(new Rect(x + 25f, rowY, messageX - 31f, lineHeight),
                    notif.tag, 11, FontStyle.Bold, accent);
                DrawLabel(new Rect(x + messageX, rowY, messageWidth, lineHeight),
                    notif.message, 13, FontStyle.Normal, messageColor);
                rowY += lineHeight;
            }
            return y - 10f;
        }

        private void DrawWindow(Rect rect, string title, float headerHeight = 64f)
        {
            DrawPanel(rect, Gold);
            DrawLabel(new Rect(rect.x + 20f, rect.y + 11f, rect.width - 40f, headerHeight - 15f),
                title, 26, FontStyle.Bold, Gold, TextAnchor.MiddleCenter);
            DrawDivider(new Rect(rect.x + 26f, rect.y + headerHeight, rect.width - 52f, 1f), Gold);
        }

        private bool DrawBronzeButton(Rect rect, string text, bool isSelected = false, int fontSize = 16)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            Color edge = hover ? Gold : (isSelected ? Bronze : DarkBronze);
            Color fill = isSelected ? DarkBronze : Inset;
            if (hover)
                fill = Color.Lerp(fill, Bronze, 0.26f);

            DrawRect(new Rect(rect.x, rect.y + 2f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.52f));
            DrawRect(rect, fill);
            DrawBorderRect(rect, edge, 1f);
            DrawRect(new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, 1f), isSelected || hover ? Bronze : DarkBronze);
            DrawLabel(new Rect(rect.x + 4f, rect.y, rect.width - 8f, rect.height),
                text, fontSize, FontStyle.Bold, Ivory, TextAnchor.MiddleCenter);

            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private float DrawBronzeSlider(Rect rect, float value)
        {
            Color previous = GUI.color;
            GUI.color = Gold;
            float result = GUI.HorizontalSlider(rect, value, 0f, 1f);
            GUI.color = previous;
            return result;
        }

        // ======================== ELEMENTOS BÁSICOS DEL HUD ========================

        private void DrawTopLeftStatusBars(PlayerStatsAndSaveSystem stats)
        {
            float x = 22f;
            float y = 20f;
            float panelW = 310f;
            float panelH = 98f;

            DrawPanel(new Rect(x - 8, y - 8, panelW, panelH), Bronze, true);

            // Barra de Vitalidad
            float hpRatio = Mathf.Clamp01(stats.currentHP / Mathf.Max(1f, stats.MaxHP));
            DrawRect(new Rect(x, y, 260f, 20f), new Color(0.16f, 0.06f, 0.07f, 0.95f));
            DrawRect(new Rect(x, y, 260f * hpRatio, 20f), new Color(0.72f, 0.14f, 0.16f, 0.98f));
            DrawBorderRect(new Rect(x, y, 260f, 20f), new Color(0.45f, 0.20f, 0.22f, 0.9f), 1f);
            DrawLabel(new Rect(x + 8, y + 1, 250f, 18f), $"VITALIDAD  {Mathf.CeilToInt(stats.currentHP)} / {Mathf.RoundToInt(stats.MaxHP)}", 11, FontStyle.Bold, Color.white);

            // Barra de Resistencia
            float stRatio = Mathf.Clamp01(stats.currentStamina / Mathf.Max(1f, stats.MaxStamina));
            float stY = y + 26f;
            DrawRect(new Rect(x, stY, 230f, 16f), new Color(0.06f, 0.14f, 0.07f, 0.95f));
            DrawRect(new Rect(x, stY, 230f * stRatio, 16f), new Color(0.26f, 0.56f, 0.24f, 0.98f));
            DrawBorderRect(new Rect(x, stY, 230f, 16f), new Color(0.22f, 0.40f, 0.22f, 0.9f), 1f);
            DrawLabel(new Rect(x + 8, stY - 1, 220f, 16f), $"RESISTENCIA  {Mathf.CeilToInt(stats.currentStamina)}", 10, FontStyle.Bold, new Color(0.9f, 1f, 0.9f));

            // Nivel, XP, Ecos
            int pixelStage = stats.playerLevel >= 8 ? 3 : (stats.playerLevel >= 5 ? 2 : (stats.playerLevel >= 2 ? 1 : 0));
            DrawLabel(new Rect(x, y + 48f, 295f, 20f),
                $"Nv. {stats.playerLevel}  |  XP: {stats.currentXP}/{stats.NextLevelXPCost}  |  Ecos: {stats.ecos}",
                11, FontStyle.Bold, Gold);

            DrawLabel(new Rect(x, y + 66f, 295f, 18f),
                $"Estado Sistema: Pixelación Etapa {pixelStage}/3  (VIT {stats.vitality} | RES {stats.endurance} | FUE {stats.strength})",
                10, FontStyle.Normal, Muted);
        }

        private void DrawTopCenterObjectiveAndBoss(PlayerStatsAndSaveSystem stats)
        {
            string objective = stats.currentObjective + (PraderasRoute.Instance != null ? PraderasRoute.Instance.Bearing(stats.transform) : "");
            Rect objRect = ObjectiveRect;
            var objectiveStyle = LabelStyle(13, FontStyle.Bold, Ivory, TextAnchor.MiddleCenter);
            objRect.height = Mathf.Max(objRect.height, objectiveStyle.CalcHeight(new GUIContent(objective), objRect.width - 24f) + 12f);
            float cx = objRect.center.x;
            DrawPanel(objRect, Bronze, true);
            GUI.Label(new Rect(objRect.x + 12f, objRect.y, objRect.width - 24f, objRect.height), objective, objectiveStyle);

            if (_activeBoss != null && _activeBoss.IsAlive)
            {
                float bw = Mathf.Min(480f, objRect.width);
                Rect bossBg = new Rect(cx - bw * 0.5f, objRect.yMax + 24f, bw, 22f);
                float ratio = Mathf.Clamp01(_activeBoss.CurrentHP / Mathf.Max(1f, _activeBoss.MaxHP));

                DrawLabel(new Rect(cx - bw * 0.5f, objRect.yMax + 4f, bw, 20f),
                    $"{_activeBoss.DisplayName}  (Fase {_activeBoss.bossPhase})",
                    12, FontStyle.Bold, new Color(1.0f, 0.85f, 0.55f), TextAnchor.MiddleCenter);

                DrawRect(bossBg, new Color(0.12f, 0.04f, 0.05f, 0.92f));
                DrawRect(new Rect(bossBg.x, bossBg.y, bw * ratio, 22f),
                    _activeBoss.bossPhase == 2 ? new Color(0.88f, 0.18f, 0.35f, 0.98f) : new Color(0.78f, 0.16f, 0.16f, 0.98f));
                DrawBorderRect(bossBg, new Color(0.85f, 0.68f, 0.32f, 0.95f), 1.5f);
            }
            if (_bannerTimer > 0f) DrawDiegeticBanner(objRect);
        }

        private void DrawLockOnReticle(IDamageable target)
        {
            if (Camera.main == null || target.LockOnPoint == null) return;
            Vector3 sp = Camera.main.WorldToScreenPoint(target.LockOnPoint.position);
            if (sp.z <= 0f) return;

            Vector2 point = ScreenToHud(sp);
            float guiX = Mathf.Clamp(point.x, 16f, ViewWidth - 16f);
            float guiY = Mathf.Clamp(point.y, 16f, ViewHeight - 16f);
            Rect r = new Rect(guiX - 16f, guiY - 16f, 32f, 32f);
            DrawBorderRect(r, new Color(0.32f, 0.95f, 1.0f, 0.95f), 2f);
            DrawLabel(new Rect(Mathf.Clamp(guiX - 90f, 0f, ViewWidth - 180f), guiY < 36f ? guiY + 16f : guiY - 36f, 180f, 18f),
                $"{target.DisplayName} ({Mathf.CeilToInt(target.CurrentHP)} HP)",
                11, FontStyle.Bold, new Color(0.45f, 0.95f, 1.0f), TextAnchor.MiddleCenter);
        }

        private void DrawBottomLeftEquipment(PlayerStatsAndSaveSystem stats, SoulslikeCombatController combat)
        {
            float x = 22f;
            float y = ViewHeight - BottomControlsHeight - 96f;

            DrawPanel(new Rect(x - 8, y - 8, 335f, 82f), Bronze, true);

            DrawLabel(new Rect(x, y, 320f, 20f),
                $"[R] Frasco: {stats.currentFlasks}/{stats.maxFlasks}   |   Arma: {stats.EquippedWeaponName}",
                11, FontStyle.Bold, Gold);

            string visionStatus = (combat != null && combat.isFragmentedVisionActive)
                ? "ACTIVA"
                : (combat != null && combat.VisionCooldownRemaining > 0f ? $"CD {combat.VisionCooldownRemaining:0.0}s" : "LISTA");

            DrawLabel(new Rect(x, y + 22f, 320f, 18f),
                $"[Q] Visión Fragmentada: {visionStatus}   |   Fragmentos: {stats.unstableFragments}/3",
                10, FontStyle.Normal, Ivory);

            string controls = showAndroidTouchControls ? "Usa la palanca para moverte y desliza para mirar." :
                "Esc: Pausa · I: Equipo · Shift: Esquivar\nClic izquierdo: Ligero · Clic derecho: Pesado";
            DrawLabel(new Rect(x, y + 39f, 319f, 34f), controls, 11, FontStyle.Normal, Muted);
        }

        private Rect ObjectiveRect
        {
            get
            {
                bool stacked = ViewWidth < 900f;
                float left = stacked ? 16f : 340f;
                float right = ViewWidth - (!stacked && showAndroidTouchControls ? 126f : 16f);
                float width = Mathf.Min(520f, right - left);
                float x = Mathf.Clamp((ViewWidth - width) * 0.5f, left, right - width);
                return new Rect(x, stacked ? 120f : 16f, width, 38f);
            }
        }

        private void DrawDiegeticBanner(Rect objective)
        {
            float width = Mathf.Min(496f, objective.width);
            float top = objective.yMax + (_activeBoss != null && _activeBoss.IsAlive ? 54f : 10f);
            var style = LabelStyle(13, FontStyle.Normal, Ivory, TextAnchor.MiddleCenter);
            float bodyHeight = Mathf.Max(34f, style.CalcHeight(new GUIContent(_bannerMessage), width - 32f));
            Rect r = new Rect(objective.center.x - width / 2f, top, width, 48f + bodyHeight);
            DrawPanel(r, _bannerColor, true);

            DrawLabel(new Rect(r.x + 16f, r.y + 8f, r.width - 32f, 23f),
                _bannerTitle, 14, FontStyle.Bold, _bannerColor, TextAnchor.MiddleCenter);
            DrawDivider(new Rect(r.x + 20f, r.y + 34f, r.width - 40f, 1f), _bannerColor);
            GUI.Label(new Rect(r.x + 16f, r.y + 39f, r.width - 32f, bodyHeight), _bannerMessage, style);
        }

        private void DrawDialogueBox(float bottom)
        {
            float cx = ViewWidth * 0.5f;
            float width = Mathf.Min(620f, ViewWidth - 32f);
            var style = LabelStyle(14, _dialogueIsGlitch ? FontStyle.Bold : FontStyle.Normal,
                _dialogueIsGlitch ? Warning : Ivory, TextAnchor.MiddleCenter);
            float height = Mathf.Max(72f, style.CalcHeight(new GUIContent(_dialogueText), width - 32f) + 20f);
            Rect r = new Rect(cx - width / 2f, bottom - height, width, height);

            DrawPanel(r, _dialogueIsGlitch ? Warning : Gold, true);

            GUI.Label(new Rect(r.x + 16f, r.y + 10f, r.width - 32f, height - 20f), _dialogueText, style);
        }

        private void DrawAndroidTouchControls(SoulslikeCombatController combat)
        {
            DrawTouchOverlay(combat);
        }

        private void DrawCheckpointModal(PlayerStatsAndSaveSystem stats)
        {
            float cx = ViewWidth * 0.5f;
            float cy = ViewHeight * 0.5f;
            Rect r = new Rect(cx - 220f, cy - 158f, 440f, 316f);
            DrawWindow(r, "Santuario");

            DrawLabel(new Rect(r.x, r.y + 75f, r.width, 20f),
                $"Nivel Actual: {stats.playerLevel}   |   XP Disponible: {stats.currentXP}   |   Costo: {stats.NextLevelXPCost} XP",
                11, FontStyle.Bold, Ivory, TextAnchor.MiddleCenter);

            float btnY = r.y + 105f;
            if (DrawBronzeButton(new Rect(r.x + 30f, btnY, 380f, 38f),
                $"Vitalidad ({stats.vitality})  ·  +20 HP máximos", false, 12))
            {
                stats.TryUpgradeAttribute("Vitalidad");
            }

            if (DrawBronzeButton(new Rect(r.x + 30f, btnY + 46f, 380f, 38f),
                $"Resistencia ({stats.endurance})  ·  +15 de estamina y recuperación", false, 12))
            {
                stats.TryUpgradeAttribute("Resistencia");
            }

            if (DrawBronzeButton(new Rect(r.x + 30f, btnY + 92f, 380f, 38f),
                $"Fuerza ({stats.strength})  ·  +16% de daño físico y postura", false, 12))
            {
                stats.TryUpgradeAttribute("Fuerza");
            }

            if (DrawBronzeButton(new Rect(r.x + 120f, r.y + 260f, 200f, 34f), "Continuar   ·   Esc", true, 12))
            {
                CloseCheckpointMenu();
            }
        }

        private void DrawDeathScreenOverlay()
        {
            DrawRect(new Rect(0, 0, ViewWidth, ViewHeight), new Color(0.05f, 0.01f, 0.02f, 0.85f));
            var rect = new Rect((ViewWidth - 480f) * 0.5f, (ViewHeight - 120f) * 0.5f, 480f, 120f);
            DrawPanel(rect, Warning);
            DrawLabel(new Rect(rect.x, rect.y + 18f, rect.width, 35f),
                "Vitalidad agotada", 24, FontStyle.Bold, Warning, TextAnchor.MiddleCenter);
            DrawDivider(new Rect(rect.x + 26f, rect.y + 59f, rect.width - 52f, 1f), Warning);
            DrawLabel(new Rect(rect.x + 20f, rect.y + 70f, rect.width - 40f, 30f),
                "Reconstruyendo entidad en el último checkpoint…", 14, FontStyle.Normal, Ivory, TextAnchor.MiddleCenter);
        }

        // ======================== HELPERS DE DIBUJO GUI ========================

        private void DrawLabel(Rect r, string text, int fontSize, FontStyle style, Color col, TextAnchor align = TextAnchor.MiddleLeft)
        {
            GUI.Label(r, text, LabelStyle(fontSize, style, col, align));
        }

        private static GUIStyle LabelStyle(int fontSize, FontStyle style, Color col, TextAnchor align)
        {
            var s = new GUIStyle(GUI.skin.label)
            {
                fontSize = fontSize,
                fontStyle = style,
                alignment = align,
                wordWrap = true
            };
            s.normal.textColor = col;
            return s;
        }
    }
}
