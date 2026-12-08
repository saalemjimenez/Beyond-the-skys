using UnityEngine;
using UnityEngine.InputSystem;
using BeyondTheSky.Core;
using BeyondTheSky.AI;
using BeyondTheSky.World;
using BeyondTheSky.UI;

namespace BeyondTheSky.Combat
{
    /// <summary>
    /// Controlador de Combate Soulslike en 3ra Persona (GDD Secciones 4, 5, 14 y 15).
    /// Soporta Teclado/Ratón, Mando y Botones Táctiles Android mediante métodos públicos compartidos.
    /// </summary>
    public class SoulslikeCombatController : MonoBehaviour
    {
        public static SoulslikeCombatController Instance { get; private set; }

        [Header("Parámetros de Combate (GDD Sección 5)")]
        public float lightAttackRange = 2.4f;
        public float heavyAttackRange = 2.8f;
        public float lightStaminaCost = 14f;
        public float heavyStaminaCost = 26f;
        public float dodgeStaminaCost = 20f;
        public float dodgeSpeed = 9.5f;
        public float dodgeDuration = 0.34f;
        public float lockOnMaxDistance = 18.0f;

        [Header("Visión Fragmentada (GDD Sección 5)")]
        public bool isFragmentedVisionActive = false;
        public float visionDuration = 6.0f;
        public float visionCooldown = 10.0f;

        [Header("Modelos de Armas Voxel 3D")]
        public Mesh woodenSwordMesh;
        public Mesh ironSwordMesh;
        public Mesh blackSwordMesh;
        public Material voxelWeaponMaterial;

        [Header("Estado en Tiempo Real")]
        public IDamageable lockedTarget;
        public InteractableProp nearbyInteractable;
        public int comboStep = 0;

        private PlayerStatsAndSaveSystem _stats;
        private CharacterController _cc;

        private float _attackBusyTimer;
        private float _comboResetTimer;
        private float _dodgeTimer;
        private Vector3 _dodgeDir;
        private float _shiftPressTime;

        private float _visionActiveTimer;
        private float _visionCooldownTimer;

        private Transform _rightHandSocket;
        private Transform _leftHandSocket;
        private MeshFilter _rightWeaponFilter;
        private MeshFilter _leftWeaponFilter;
        private Transform _rightShoulderBone;

        public float VisionCooldownRemaining => Mathf.Max(0f, _visionCooldownTimer);

        public int GetAttackDamage(bool isHeavy)
        {
            if (_stats == null) _stats = GetComponent<PlayerStatsAndSaveSystem>();
            if (_stats == null) return isHeavy ? 26 : 15;
            float mult = isHeavy ? 1.90f : 1.0f;
            return Mathf.RoundToInt(_stats.BaseWeaponDamage * mult);
        }

        public int GetPostureDamage(bool isHeavy)
        {
            return isHeavy ? 28 : 10;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) return;
            Instance = this;
            _stats = GetComponent<PlayerStatsAndSaveSystem>();
            _cc = GetComponent<CharacterController>();
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            SetupWeaponSockets();
            RefreshWeaponVisuals();
        }

        public void SetupWeaponSockets()
        {
            if (_rightHandSocket == null)
            {
                var existingR = FindBoneRecursive(transform, "RightWeaponSocket_Voxel");
                if (existingR != null) _rightHandSocket = existingR;
            }
            if (_leftHandSocket == null)
            {
                var existingL = FindBoneRecursive(transform, "LeftWeaponSocket_Voxel");
                if (existingL != null) _leftHandSocket = existingL;
            }

            Transform rightHand = FindBoneRecursive(transform, "mixamorig:RightHand");
            if (rightHand == null) rightHand = FindBoneRecursive(transform, "Right_Hand");
            if (rightHand == null) rightHand = FindBoneRecursive(transform, "RightHand");
            if (rightHand == null) rightHand = FindBoneRecursive(transform, "Hand_R");

            Transform leftHand = FindBoneRecursive(transform, "mixamorig:LeftHand");
            if (leftHand == null) leftHand = FindBoneRecursive(transform, "Left_Hand");
            if (leftHand == null) leftHand = FindBoneRecursive(transform, "LeftHand");
            if (leftHand == null) leftHand = FindBoneRecursive(transform, "Hand_L");

            _rightShoulderBone = FindBoneRecursive(transform, "mixamorig:RightArm");
            if (_rightShoulderBone == null) _rightShoulderBone = FindBoneRecursive(transform, "Right_UpperArm");
            if (_rightShoulderBone == null) _rightShoulderBone = FindBoneRecursive(transform, "RightArm");

            if (_rightHandSocket == null)
            {
                var rSocket = new GameObject("RightWeaponSocket_Voxel");
                _rightHandSocket = rSocket.transform;
                _rightWeaponFilter = rSocket.AddComponent<MeshFilter>();
                rSocket.AddComponent<MeshRenderer>();
            }
            else
            {
                _rightWeaponFilter = _rightHandSocket.GetComponent<MeshFilter>();
            }

            if (rightHand != null && _rightHandSocket.parent != rightHand)
            {
                _rightHandSocket.SetParent(rightHand, false);
                _rightHandSocket.localPosition = new Vector3(0.02f, 0.09f, 0.02f);
                _rightHandSocket.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(-0.67f, 0.62f, -0.40f).normalized);
                _rightHandSocket.localScale = Vector3.one * 1.10f;
            }

            if (_leftHandSocket == null)
            {
                var lSocket = new GameObject("LeftWeaponSocket_Voxel");
                _leftHandSocket = lSocket.transform;
                _leftWeaponFilter = lSocket.AddComponent<MeshFilter>();
                lSocket.AddComponent<MeshRenderer>();
            }
            else
            {
                _leftWeaponFilter = _leftHandSocket.GetComponent<MeshFilter>();
            }

            if (leftHand != null && _leftHandSocket.parent != leftHand)
            {
                _leftHandSocket.SetParent(leftHand, false);
                _leftHandSocket.localPosition = new Vector3(-0.02f, 0.09f, 0.02f);
                _leftHandSocket.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(0.72f, 0.19f, -0.67f).normalized);
                _leftHandSocket.localScale = Vector3.one * 1.10f;
            }
        }

        public void RefreshWeaponVisuals()
        {
            SetupWeaponSockets();
            if (_stats == null || _rightWeaponFilter == null) return;

            var rMr = _rightWeaponFilter.GetComponent<MeshRenderer>();
            if (rMr != null && voxelWeaponMaterial != null)
                rMr.sharedMaterial = voxelWeaponMaterial;

            var lMr = _leftWeaponFilter != null ? _leftWeaponFilter.GetComponent<MeshRenderer>() : null;
            if (lMr != null && voxelWeaponMaterial != null)
                lMr.sharedMaterial = voxelWeaponMaterial;

            switch (_stats.equippedWeapon)
            {
                case WeaponType.WoodenSword:
                    _rightHandSocket.gameObject.SetActive(true);
                    _rightWeaponFilter.sharedMesh = woodenSwordMesh;
                    if (_leftHandSocket != null) _leftHandSocket.gameObject.SetActive(false);
                    break;

                case WeaponType.IronSword:
                    _rightHandSocket.gameObject.SetActive(true);
                    _rightWeaponFilter.sharedMesh = ironSwordMesh != null ? ironSwordMesh : woodenSwordMesh;
                    if (_leftHandSocket != null) _leftHandSocket.gameObject.SetActive(false);
                    break;

                case WeaponType.BlackSword:
                    _rightHandSocket.gameObject.SetActive(true);
                    _rightWeaponFilter.sharedMesh = blackSwordMesh != null ? blackSwordMesh : ironSwordMesh;
                    if (_leftHandSocket != null)
                    {
                        _leftHandSocket.gameObject.SetActive(true);
                        _leftWeaponFilter.sharedMesh = ironSwordMesh != null ? ironSwordMesh : woodenSwordMesh;
                    }
                    break;

                default:
                    _rightHandSocket.gameObject.SetActive(false);
                    if (_leftHandSocket != null) _leftHandSocket.gameObject.SetActive(false);
                    break;
            }
        }

        private void Update()
        {
            if (_stats == null || _stats.isDead) return;

            UpdateTimers();
            FindNearestInteractable();
            ValidateLockOnTarget();

            // Si hay un menú de Checkpoint o Pausa abierto, no procesar ataques con el clic del ratón
            if (BeyondTheSkyHUD.Instance != null && BeyondTheSkyHUD.Instance.IsMenuBlockingCombatInput)
                return;

            ReadKeyboardMouseAndGamepadInput();
            ApplyLockOnOrientation();
        }

        private void LateUpdate()
        {
            // Animación procedural de tajo en el hombro/mano derecha durante ataques o bloqueo
            if (_rightHandSocket == null) return;

            if (_attackBusyTimer > 0f)
            {
                float swingPhase = 1f - (_attackBusyTimer / 0.36f);
                float angle = Mathf.Lerp(-65f, 75f, swingPhase);
                float sideAngle = (comboStep % 2 == 1) ? 35f : -35f;
                if (_rightShoulderBone != null)
                {
                    _rightShoulderBone.localRotation *= Quaternion.Euler(angle, sideAngle * 0.5f, 0f);
                }
            }
            else if (_stats != null && _stats.isBlocking)
            {
                if (_rightShoulderBone != null)
                {
                    _rightShoulderBone.localRotation *= Quaternion.Euler(-45f, -35f, 25f);
                }
            }
        }

        private void UpdateTimers()
        {
            if (_attackBusyTimer > 0f)
                _attackBusyTimer -= Time.deltaTime;

            if (_comboResetTimer > 0f)
            {
                _comboResetTimer -= Time.deltaTime;
                if (_comboResetTimer <= 0f)
                    comboStep = 0;
            }

            if (_dodgeTimer > 0f)
            {
                _dodgeTimer -= Time.deltaTime;
                if (_cc != null && _cc.enabled)
                    _cc.Move(_dodgeDir * (dodgeSpeed * Time.deltaTime));

                if (_dodgeTimer <= 0f && _stats != null)
                    _stats.isInvulnerable = false;
            }

            if (isFragmentedVisionActive)
            {
                _visionActiveTimer -= Time.deltaTime;
                if (_visionActiveTimer <= 0f)
                    isFragmentedVisionActive = false;
            }

            if (_visionCooldownTimer > 0f)
                _visionCooldownTimer -= Time.deltaTime;
        }

        private void ReadKeyboardMouseAndGamepadInput()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;

            // 1. Bloqueo limitado (Ctrl Izquierdo o F / LB en mando)
            bool blockHeld = (kb != null && (kb.leftCtrlKey.isPressed || kb.fKey.isPressed))
                          || (pad != null && pad.leftShoulder.isPressed)
                          || (BeyondTheSkyHUD.Instance != null && BeyondTheSkyHUD.Instance.TouchBlockHeld);
            if (_stats != null)
                _stats.isBlocking = blockHeld && _attackBusyTimer <= 0f && _dodgeTimer <= 0f;

            // 2. Ataque Ligero (Clic Izquierdo / RB)
            bool lightPressed = (mouse != null && mouse.leftButton.wasPressedThisFrame)
                             || (pad != null && pad.rightShoulder.wasPressedThisFrame);
            if (lightPressed)
                PerformLightAttack();

            // 3. Ataque Pesado (Clic Derecho / RT)
            bool heavyPressed = (mouse != null && mouse.rightButton.wasPressedThisFrame)
                             || (pad != null && pad.rightTrigger.wasPressedThisFrame);
            if (heavyPressed)
                PerformHeavyAttack();

            // 4. Esquivar (Pulsación breve de Shift o Barra Espaciadora / B-Círculo)
            if (kb != null)
            {
                if (kb.leftShiftKey.wasPressedThisFrame)
                    _shiftPressTime = Time.time;
                if (kb.leftShiftKey.wasReleasedThisFrame && (Time.time - _shiftPressTime) < 0.28f)
                    PerformDodge();
            }
            if (pad != null && pad.buttonEast.wasPressedThisFrame)
                PerformDodge();

            // 5. Fijar Objetivo Lock-On (Tab o Clic Central / R3)
            bool lockPressed = (kb != null && kb.tabKey.wasPressedThisFrame)
                            || (mouse != null && mouse.middleButton.wasPressedThisFrame)
                            || (pad != null && pad.rightStickButton.wasPressedThisFrame);
            if (lockPressed)
                ToggleLockOn();

            // 6. Interactuar (E / Y-Triángulo)
            bool interactPressed = (kb != null && kb.eKey.wasPressedThisFrame)
                                || (pad != null && pad.buttonNorth.wasPressedThisFrame);
            if (interactPressed)
                PerformInteract();

            // 7. Curación con Frasco de Memoria (R / X-Cuadrado)
            bool healPressed = (kb != null && kb.rKey.wasPressedThisFrame)
                            || (pad != null && pad.buttonWest.wasPressedThisFrame);
            if (healPressed)
                PerformHeal();

            // 8. Visión Fragmentada (Q / LT-L2)
            bool visionPressed = (kb != null && kb.qKey.wasPressedThisFrame)
                              || (pad != null && pad.leftTrigger.wasPressedThisFrame);
            if (visionPressed)
                PerformFragmentedVision();
        }

        // ======================== ACCIONES COMPARTIDAS (PC + MANDO + ANDROID TÁCTIL) ========================

        public void PerformLightAttack()
        {
            if (_stats == null || _stats.isDead || _attackBusyTimer > 0f || _dodgeTimer > 0f) return;
            if (_stats.equippedWeapon == WeaponType.None || !_stats.ConsumeStamina(lightStaminaCost)) return;

            _stats.isBlocking = false;
            comboStep = (comboStep % 3) + 1; // Combo de hasta 3 golpes (GDD Sección 5)
            _attackBusyTimer = _stats.equippedWeapon == WeaponType.BlackSword ? 0.25f : 0.34f;
            _comboResetTimer = 1.15f;

            SnapOrientationTowardsTargetOrCamera();

            float comboMultiplier = comboStep == 3 ? 1.30f : (comboStep == 2 ? 1.12f : 1.0f);
            float dmg = _stats.BaseWeaponDamage * comboMultiplier;
            float postureDmg = 10f * comboMultiplier;

            SpawnSlashArcVFX(false, comboStep);
            BeyondTheSkyAudio.Play(SfxType.SwordSwing);
            ExecuteMeleeHitDetection(lightAttackRange, dmg, postureDmg, false);
        }

        public void PerformHeavyAttack()
        {
            if (_stats == null || _stats.isDead || _attackBusyTimer > 0f || _dodgeTimer > 0f) return;
            if (_stats.equippedWeapon == WeaponType.None || !_stats.ConsumeStamina(heavyStaminaCost)) return;

            _stats.isBlocking = false;
            comboStep = 0;
            _attackBusyTimer = 0.56f;

            SnapOrientationTowardsTargetOrCamera();

            // Avance de estocada pesada
            if (_cc != null && _cc.enabled)
                _cc.Move(transform.forward * 0.65f);

            float dmg = _stats.BaseWeaponDamage * 1.90f;
            float postureDmg = 28f; // Rompe la postura de Soldados Huecos (GDD Sección 5 y 12)

            SpawnSlashArcVFX(true, 0);
            BeyondTheSkyAudio.Play(SfxType.HeavySwing);
            ExecuteMeleeHitDetection(heavyAttackRange, dmg, postureDmg, true);
        }

        public void PerformDodge()
        {
            if (_stats == null || _stats.isDead || _dodgeTimer > 0f) return;
            if (!_stats.ConsumeStamina(dodgeStaminaCost)) return;

            _stats.isBlocking = false;
            _stats.isInvulnerable = true;
            _dodgeTimer = dodgeDuration;
            _attackBusyTimer = 0.15f;
            BeyondTheSkyAudio.Play(SfxType.DodgeWhoosh);

            Vector3 moveDir = transform.forward;
            if (Camera.main != null)
            {
                float h = 0f, v = 0f;
                var inputs = GetComponent<StarterAssets.StarterAssetsInputs>();
                if (inputs != null && inputs.move.sqrMagnitude > 0.01f)
                {
                    h = inputs.move.x;
                    v = inputs.move.y;
                }
                else
                {
                    var kb = Keyboard.current;
                    if (kb != null)
                    {
                        h = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                        v = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                    }
                }
                if (Mathf.Abs(h) > 0.1f || Mathf.Abs(v) > 0.1f)
                {
                    Vector3 camFwd = Camera.main.transform.forward; camFwd.y = 0f; camFwd.Normalize();
                    Vector3 camRight = Camera.main.transform.right; camRight.y = 0f; camRight.Normalize();
                    moveDir = (camFwd * v + camRight * h).normalized;
                    transform.rotation = Quaternion.LookRotation(moveDir, Vector3.up);
                }
            }
            _dodgeDir = moveDir;
        }

        public void ToggleLockOn()
        {
            if (lockedTarget != null && lockedTarget.IsAlive)
            {
                lockedTarget = null;
                return;
            }

            float bestDist = lockOnMaxDistance;
            IDamageable bestTarget = null;

            foreach (var enemy in VoxelEnemyAI.AllEnemies)
            {
                if (enemy == null || !enemy.IsAlive || !enemy.gameObject.activeInHierarchy) continue;
                float d = Vector3.Distance(transform.position, enemy.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestTarget = enemy;
                }
            }

            lockedTarget = bestTarget;
        }

        public void PerformInteract()
        {
            if (nearbyInteractable != null && _stats != null)
            {
                nearbyInteractable.Interact(_stats);
            }
        }

        public void PerformHeal()
        {
            if (_stats != null)
                _stats.UseHealingFlask();
        }

        public void PerformFragmentedVision()
        {
            if (_stats == null || !_stats.unlockedFragmentedVision || _visionCooldownTimer > 0f) return;

            isFragmentedVisionActive = true;
            _visionActiveTimer = visionDuration;
            _visionCooldownTimer = visionCooldown;
            BeyondTheSkyAudio.Play(SfxType.VisionPulse);

            DiegeticWindow3D.SpawnInFrontOfPlayer(
                transform,
                "VISIÓN FRAGMENTADA ACTIVA",
                "Escaneando anomalías, símbolos ocultos y entidades falsas...",
                new Color(0.28f, 0.92f, 1.0f, 0.95f),
                3.2f);
        }

        // ======================== DETECCIÓN DE GOLPES Y VFX DE TAJO ========================

        private void ExecuteMeleeHitDetection(float range, float damage, float postureDamage, bool isHeavy)
        {
            Vector3 origin = transform.position + Vector3.up * 1.0f + transform.forward * (range * 0.45f);
            float radius = isHeavy ? 1.55f : 1.30f;

            foreach (var enemy in VoxelEnemyAI.AllEnemies)
            {
                if (enemy == null || !enemy.IsAlive || !enemy.gameObject.activeInHierarchy) continue;

                float dist = Vector3.Distance(origin, enemy.transform.position + Vector3.up * 0.9f);
                if (dist <= radius + 0.65f)
                {
                    Vector3 knockDir = (enemy.transform.position - transform.position).normalized;
                    enemy.TakeDamage(damage, postureDamage, enemy.transform.position + Vector3.up * 1.0f, knockDir, isHeavy);
                }
            }
        }

        private void SpawnSlashArcVFX(bool isHeavy, int step)
        {
            var slash = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(slash.GetComponent<Collider>());
            slash.name = "SlashArc_VoxelVFX";

            slash.transform.position = transform.position + Vector3.up * 1.15f + transform.forward * 1.15f;
            float tilt = isHeavy ? 80f : (step == 1 ? 15f : (step == 2 ? -20f : 0f));
            slash.transform.rotation = transform.rotation * Quaternion.Euler(0f, 0f, tilt);
            slash.transform.localScale = isHeavy
                ? new Vector3(0.18f, 1.75f, 1.65f)
                : new Vector3(1.55f, 0.12f, 1.15f);

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = Shader.Find("Sprites/Default");
            var mat = new Material(unlit)
            {
                color = isHeavy
                    ? new Color(1.0f, 0.78f, 0.25f, 0.9f)
                    : new Color(0.85f, 0.95f, 1.0f, 0.85f)
            };
            slash.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Destroy(slash, 0.16f);
        }

        private void SnapOrientationTowardsTargetOrCamera()
        {
            if (lockedTarget != null && lockedTarget.IsAlive)
            {
                Vector3 dir = lockedTarget.LockOnPoint.position - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
        }

        private void ApplyLockOnOrientation()
        {
            if (lockedTarget != null && lockedTarget.IsAlive && _dodgeTimer <= 0f)
            {
                Vector3 dir = lockedTarget.LockOnPoint.position - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 8f * Time.deltaTime);
                }
            }
        }

        private void ValidateLockOnTarget()
        {
            if (lockedTarget == null) return;
            if (!lockedTarget.IsAlive || Vector3.Distance(transform.position, lockedTarget.LockOnPoint.position) > lockOnMaxDistance * 1.25f)
            {
                lockedTarget = null;
            }
        }

        private void FindNearestInteractable()
        {
            nearbyInteractable = null;
            float bestDist = 999f;

            foreach (var prop in InteractableProp.AllInteractables)
            {
                if (prop == null || !prop.gameObject.activeInHierarchy) continue;
                if (prop.CanInteract(transform.position))
                {
                    float d = Vector3.Distance(transform.position, prop.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        nearbyInteractable = prop;
                    }
                }
            }
        }

        private static Transform FindBoneRecursive(Transform parent, string partialName)
        {
            if (parent.name.IndexOf(partialName, System.StringComparison.OrdinalIgnoreCase) >= 0)
                return parent;

            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindBoneRecursive(parent.GetChild(i), partialName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
