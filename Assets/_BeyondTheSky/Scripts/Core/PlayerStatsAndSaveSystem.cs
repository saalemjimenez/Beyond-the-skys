using System;
using System.IO;
using UnityEngine;
using BeyondTheSky.Visuals;
using BeyondTheSky.UI;

namespace BeyondTheSky.Core
{
    public enum WeaponType
    {
        None = 0,
        WoodenSword = 1, // Espada de madera inicial (GDD Sección 18)
        IronSword   = 2, // Espada de hierro (Aldea / Cofre de Área I)
        BlackSword  = 3  // Espada negra secreta (Dual Wield)
    }

    [Serializable]
    public class SaveDataV1
    {
        public int version = 1;
        public string currentArea = "Praderas del Origen";
        public string lastCheckpointId = "Inicio_Praderas";
        public float checkpointX;
        public float checkpointY;
        public float checkpointZ;
        public Vector3 resumePosition;

        public int playerLevel = 1;
        public int vitality = 1;
        public int endurance = 1;
        public int strength = 1;
        public int currentXP = 0;
        public int ecos = 0;

        public int equippedWeapon = (int)WeaponType.WoodenSword;
        public bool unlockedWoodenSword = true;
        public bool unlockedIronSword = false;
        public bool unlockedBlackSword = false;
        public bool unlockedFragmentedVision = true; // Habilitado para pruebas en Área I/II

        public int maxFlasks = 3;
        public int unstableFragments = 0;

        public bool firstWolfRewardClaimed = false;
        public bool buggedNpcTalked = false;
        public bool boss1Defeated = false;
        public bool praderasCompleted;
        public World.CampaignProgress campaign = new World.CampaignProgress();
        public bool altarInspected;
        public bool areaOneFragmentTaken;
    }

    /// <summary>
    /// Gestiona Vitalidad, Resistencia, Fuerza, Stamina, XP, Frascos de Memoria,
    /// Pixelación Progresiva ligada al nivel y Guardado Local Seguro (GDD Secciones 6, 7, 18 y 26).
    /// </summary>
    public class PlayerStatsAndSaveSystem : MonoBehaviour
    {
        public static PlayerStatsAndSaveSystem Instance { get; private set; }

        [Header("Nivel y Atributos (GDD Sección 7)")]
        public int playerLevel = 1;
        public int vitality  = 1; // Aumenta HP máximo
        public int endurance = 1; // Aumenta Stamina máxima y recuperación
        public int strength  = 1; // Aumenta daño físico y ruptura de postura

        [Header("Recursos en Tiempo Real")]
        public float currentHP = 100f;
        public float currentStamina = 100f;
        public int currentXP = 0;
        public int ecos = 0;
        public int currentFlasks = 3;
        public int maxFlasks = 3;
        public int unstableFragments = 0;

        [Header("Armas y Habilidades (GDD Sección 18)")]
        public WeaponType equippedWeapon = WeaponType.WoodenSword;
        public bool unlockedWoodenSword = true;
        public bool unlockedIronSword = false;
        public bool unlockedBlackSword = false;
        public bool unlockedFragmentedVision = true;

        [Header("Hitos Narrativos (GDD Sección 8)")]
        public string currentObjective = "Explora las Praderas del Origen y derrota a los lobos del sendero";
        public bool firstWolfRewardClaimed = false;
        public bool buggedNpcTalked = false;
        public bool boss1Defeated = false;
        public bool praderasCompleted;
        public World.CampaignProgress campaign = new World.CampaignProgress();
        public bool altarInspected;
        public bool areaOneFragmentTaken;

        [Header("Estado de Combate")]
        public bool isInvulnerable = false;
        public bool isBlocking = false;
        public bool isDead = false;

        private float _staminaRegenCooldown;
        private Vector3 _lastCheckpointPos;
        private string _lastCheckpointId = "Inicio_Praderas";
        private ProgressivePixelationController _pixelController;

        public float MaxHP => 85f + vitality * 20f;
        public float MaxStamina => 85f + endurance * 15f;
        public float StaminaRegenRate => 24f + endurance * 3.5f;
        public int NextLevelXPCost => 45 + (playerLevel - 1) * 30;

        public float BaseWeaponDamage
        {
            get
            {
                float weaponBase = 10f;
                switch (equippedWeapon)
                {
                    case WeaponType.WoodenSword: weaponBase = 15f; break;
                    case WeaponType.IronSword:   weaponBase = 26f; break;
                    case WeaponType.BlackSword:  weaponBase = 34f; break;
                }
                return weaponBase * (1f + (strength - 1) * 0.16f);
            }
        }

        public string EquippedWeaponName
        {
            get
            {
                switch (equippedWeapon)
                {
                    case WeaponType.WoodenSword: return "Espada de Madera";
                    case WeaponType.IronSword:   return "Espada de Hierro";
                    case WeaponType.BlackSword:  return "Espada Negra (Dual)";
                    default:                     return "Desarmado";
                }
            }
        }

        public bool CanLeavePraderas => firstWolfRewardClaimed && buggedNpcTalked && boss1Defeated;

        private string SaveFilePath { get; set; }
        private string TempSaveFilePath => Path.ChangeExtension(SaveFilePath, ".tmp");
        private string BackupSaveFilePath => Path.ChangeExtension(SaveFilePath, ".bak");

        private void Awake()
        {
            if (Instance != null && Instance != this) return;
            Instance = this;
            SaveFilePath = Path.Combine(Application.persistentDataPath, "bts_save_slot1.json");
            _pixelController = GetComponent<ProgressivePixelationController>();
            _lastCheckpointPos = transform.position;

            currentHP = MaxHP;
            currentStamina = MaxStamina;
            currentFlasks = maxFlasks;
            SyncPixelationWithLevel();
            BeyondTheSkyAudio.EnsureExists();
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (isDead) return;

            if (_staminaRegenCooldown > 0f)
            {
                _staminaRegenCooldown -= Time.deltaTime;
            }
            else if (currentStamina < MaxStamina)
            {
                float mult = isBlocking ? 0.35f : 1.0f;
                currentStamina = Mathf.Min(MaxStamina, currentStamina + StaminaRegenRate * mult * Time.deltaTime);
            }
        }

        public bool ConsumeStamina(float amount)
        {
            if (currentStamina < amount * 0.4f)
                return false;

            currentStamina = Mathf.Max(0f, currentStamina - amount);
            _staminaRegenCooldown = 0.85f;
            return true;
        }

        public bool UseHealingFlask()
        {
            if (isDead || currentFlasks <= 0 || currentHP >= MaxHP - 0.5f)
                return false;

            currentFlasks--;
            float healAmount = MaxHP * 0.50f;
            currentHP = Mathf.Min(MaxHP, currentHP + healAmount);
            BeyondTheSkyAudio.Play(SfxType.HealChime);

            DiegeticWindow3D.SpawnInFrontOfPlayer(
                transform,
                "FRASCO DE MEMORIA",
                $"Vitalidad restaurada (+{Mathf.RoundToInt(healAmount)} HP)",
                new Color(0.95f, 0.78f, 0.28f, 0.95f),
                2.5f);
            return true;
        }

        public void ReceivePlayerDamage(float rawDamage, Vector3 attackerPos)
        {
            if (isDead || isInvulnerable) return;

            float finalDamage = rawDamage;
            if (isBlocking)
            {
                Vector3 toAttacker = (attackerPos - transform.position);
                toAttacker.y = 0f;
                if (Vector3.Dot(transform.forward, toAttacker.normalized) > -0.2f && currentStamina >= 12f)
                {
                    ConsumeStamina(16f);
                    finalDamage *= 0.25f; // Bloqueo reduce 75% del daño frontal (GDD Sección 5)
                    BeyondTheSkyAudio.Play(SfxType.BlockClang);
                    if (BeyondTheSkyHUD.Instance != null)
                        BeyondTheSkyHUD.Instance.TriggerScreenFlash(new Color(0.4f, 0.75f, 1f, 0.25f), 0.18f);
                }
            }

            BeyondTheSkyAudio.Play(SfxType.PlayerHit);
            currentHP = Mathf.Max(0f, currentHP - finalDamage);
            if (BeyondTheSkyHUD.Instance != null)
                BeyondTheSkyHUD.Instance.TriggerScreenFlash(new Color(0.85f, 0.12f, 0.12f, 0.38f), 0.25f);

            if (currentHP <= 0f)
            {
                HandlePlayerDeath();
            }
        }

        private void HandlePlayerDeath()
        {
            isDead = true;
            if (BeyondTheSkyHUD.Instance != null)
                BeyondTheSkyHUD.Instance.ShowDeathScreen();

            Invoke(nameof(RespawnAtLastCheckpoint), 2.8f);
        }

        public void WarpTo(Vector3 position, float heading)
        {
            Vector3 delta = position - transform.position;
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            transform.position = position;
            if (cc != null) cc.enabled = true;
            var motor = GetComponent<StarterAssets.ThirdPersonController>();
            if (motor != null && motor.CinemachineCameraTarget != null)
            {
                motor.ResetAfterTravel(heading);
                Unity.Cinemachine.CinemachineCore.OnTargetObjectWarped(motor.CinemachineCameraTarget.transform, delta);
            }
            Physics.SyncTransforms();
        }

        public void RespawnAtLastCheckpoint()
        {
            WarpTo(_lastCheckpointPos + Vector3.up * .15f, campaign.area == 1 ? 180f : 0f);

            currentHP = MaxHP;
            currentStamina = MaxStamina;
            currentFlasks = maxFlasks;
            isDead = false;

            // Al descansar o reaparecer en un checkpoint, reaparecen los enemigos comunes (GDD Sección 5 y 6)
            AI.VoxelEnemyAI.RespawnAllCommonEnemies();

            if (BeyondTheSkyHUD.Instance != null)
                BeyondTheSkyHUD.Instance.HideDeathScreen();
        }

        public void GrantXPAndEcos(int xpAmount, int ecosAmount, bool isWolfEnemy)
        {
            currentXP += xpAmount;
            ecos += ecosAmount;

            // Recompensa única del primer encuentro con lobos: Resistencia +1 diegética (GDD Sección 7 y 8)
            if (isWolfEnemy && !firstWolfRewardClaimed)
            {
                firstWolfRewardClaimed = true;
                endurance += 1;
                playerLevel += 1;
                currentStamina = MaxStamina;
                SyncPixelationWithLevel();
                SaveMilestone();

                currentObjective = "Sigue el camino hacia el Checkpoint, habla con el Aldeano Bugueado y enfrenta a El Centinela";

                DiegeticWindow3D.SpawnInFrontOfPlayer(
                    transform,
                    "SISTEMA // ANOMALÍA DETECTADA",
                    " Primer conflicto superado -> RESISTENCIA +1 \n[Sincronización de Nivel " + playerLevel + "]",
                    new Color(0.28f, 0.92f, 1.0f, 0.95f),
                    6.0f);
            }
        }

        public bool TryUpgradeAttribute(string attrName)
        {
            int cost = NextLevelXPCost;
            if (currentXP < cost) return false;

            currentXP -= cost;
            playerLevel++;

            if (attrName == "Vitalidad")
            {
                vitality++;
                currentHP = MaxHP;
            }
            else if (attrName == "Resistencia")
            {
                endurance++;
                currentStamina = MaxStamina;
            }
            else if (attrName == "Fuerza")
            {
                strength++;
            }

            SyncPixelationWithLevel();
            BeyondTheSkyAudio.Play(SfxType.LevelUpChord);
            SaveAtCheckpoint(_lastCheckpointId, _lastCheckpointPos, false);

            int stage = _pixelController != null ? _pixelController.CalculateStageForLevel(playerLevel) : 0;
            DiegeticWindow3D.SpawnInFrontOfPlayer(
                transform,
                "ACTUALIZACIÓN DE ATRIBUTOS",
                $"{attrName} +1 (Nivel {playerLevel}) — Pixelación Etapa {stage}/3",
                new Color(0.35f, 0.95f, 0.65f, 0.95f),
                4.5f);

            return true;
        }

        public void SyncPixelationWithLevel()
        {
            if (_pixelController == null)
                _pixelController = GetComponent<ProgressivePixelationController>();

            if (_pixelController != null)
                _pixelController.SetPlayerLevel(playerLevel);
        }

        public void EquipWeapon(WeaponType newWeapon)
        {
            equippedWeapon = newWeapon;
            if (newWeapon == WeaponType.WoodenSword) unlockedWoodenSword = true;
            if (newWeapon == WeaponType.IronSword)   unlockedIronSword = true;
            if (newWeapon == WeaponType.BlackSword)  unlockedBlackSword = true;

            var combat = GetComponent<Combat.SoulslikeCombatController>();
            if (combat != null)
                combat.RefreshWeaponVisuals();

            if (UI.BeyondTheSkyHUD.Instance != null)
                UI.BeyondTheSkyHUD.Instance.UpdatePreviewWeaponVisuals();
        }

        // ======================== GUARDADO ATÓMICO LOCAL (GDD SECCIÓN 26) ========================

        public void SaveCurrentGame()
        {
            WriteProgress(transform.position);
        }

        public void SaveMilestone()
        {
            WriteProgress(transform.position);
        }

        public void SaveAtCheckpoint(string checkpointId, Vector3 checkpointPos, bool restAndRespawnEnemies = true)
        {
            _lastCheckpointId = checkpointId;
            _lastCheckpointPos = checkpointPos;

            if (restAndRespawnEnemies)
            {
                currentHP = MaxHP;
                currentStamina = MaxStamina;
                currentFlasks = maxFlasks;
                AI.VoxelEnemyAI.RespawnAllCommonEnemies();
            }

            WriteProgress(transform.position);
        }

        private void WriteProgress(Vector3 resumePosition)
        {
            var data = new SaveDataV1
            {
                version = 5,
                campaign = campaign,
                resumePosition = resumePosition,
                currentArea = campaign.area == 2 ? "Bosque Fragmentado" : campaign.area == 3 ? "Ciudad Vacía" : "Praderas del Origen",
                lastCheckpointId = _lastCheckpointId,
                checkpointX = _lastCheckpointPos.x,
                checkpointY = _lastCheckpointPos.y,
                checkpointZ = _lastCheckpointPos.z,
                playerLevel = playerLevel,
                vitality = vitality,
                endurance = endurance,
                strength = strength,
                currentXP = currentXP,
                ecos = ecos,
                equippedWeapon = (int)equippedWeapon,
                unlockedWoodenSword = unlockedWoodenSword,
                unlockedIronSword = unlockedIronSword,
                unlockedBlackSword = unlockedBlackSword,
                unlockedFragmentedVision = unlockedFragmentedVision,
                maxFlasks = maxFlasks,
                unstableFragments = unstableFragments,
                firstWolfRewardClaimed = firstWolfRewardClaimed,
                buggedNpcTalked = buggedNpcTalked,
                boss1Defeated = boss1Defeated,
                praderasCompleted = praderasCompleted,
                altarInspected = altarInspected,
                areaOneFragmentTaken = areaOneFragmentTaken
            };

            try
            {
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(TempSaveFilePath, json);
                if (File.Exists(SaveFilePath))
                    File.Copy(SaveFilePath, BackupSaveFilePath, true);
                File.Copy(TempSaveFilePath, SaveFilePath, true);
                File.Delete(TempSaveFilePath);
                BeyondTheSkyHUD.Instance?.ShowNotification("SISTEMA", "Progreso guardado.");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BeyondTheSky] Error al guardar partida: " + e.Message);
                BeyondTheSkyHUD.Instance?.ShowNotification("ERROR", "No se pudo guardar el progreso.");
            }
        }

        public bool LoadSavedGame()
        {
            string pathToLoad = SaveFilePath;
            if (!File.Exists(pathToLoad) && File.Exists(BackupSaveFilePath))
                pathToLoad = BackupSaveFilePath;

            if (!File.Exists(pathToLoad))
                return false;

            try
            {
                string json = File.ReadAllText(pathToLoad);
                var data = JsonUtility.FromJson<SaveDataV1>(json);
                if (data == null) return false;

                playerLevel = Mathf.Max(1, data.playerLevel);
                vitality    = Mathf.Max(1, data.vitality);
                endurance   = Mathf.Max(1, data.endurance);
                strength    = Mathf.Max(1, data.strength);
                currentXP   = data.currentXP;
                ecos        = data.ecos;

                unlockedWoodenSword = data.unlockedWoodenSword;
                unlockedIronSword   = data.unlockedIronSword;
                unlockedBlackSword  = data.unlockedBlackSword;
                unlockedFragmentedVision = data.unlockedFragmentedVision;
                maxFlasks = Mathf.Max(3, data.maxFlasks);
                unstableFragments = data.unstableFragments;

                firstWolfRewardClaimed = data.firstWolfRewardClaimed;
                buggedNpcTalked = data.buggedNpcTalked;
                boss1Defeated = data.boss1Defeated;
                praderasCompleted = data.praderasCompleted;
                altarInspected = data.altarInspected || (data.version < 2 && firstWolfRewardClaimed);
                areaOneFragmentTaken = data.areaOneFragmentTaken || (data.version < 2 && unstableFragments > 0);
                campaign = data.version >= 4 && data.campaign != null ? data.campaign : new World.CampaignProgress();
                campaign.area = Mathf.Clamp(campaign.area, 1, 3);
                World.PraderasRoute.Instance?.Activate(this);
                foreach (var prop in FindObjectsByType<World.InteractableProp>(FindObjectsInactive.Include))
                    prop.RestoreProgress(this);
                foreach (var enemy in FindObjectsByType<AI.VoxelEnemyAI>(FindObjectsInactive.Include))
                {
                    if (enemy.GetComponentInParent<World.CampaignArea>(true) != null && !enemy.gameObject.activeInHierarchy) continue;
                    if (enemy.archetype == AI.EnemyArchetype.BossCentinela && boss1Defeated)
                        enemy.gameObject.SetActive(false);
                    else
                        enemy.RespawnEnemy();
                }
                BeyondTheSkyHUD.Instance?.SetActiveBoss(null);

                _lastCheckpointId = data.lastCheckpointId;
                _lastCheckpointPos = new Vector3(data.checkpointX, data.checkpointY, data.checkpointZ);

                Vector3 resume = data.version >= 3 ? data.resumePosition : _lastCheckpointPos;
                var route = World.PraderasRoute.Instance;
                if (data.version < 5 && route != null)
                {
                    // Coordinates in older saves belong to the smaller maps.
                    var zone = campaign.area == 2 ? route.forest : campaign.area == 3 ? route.city : null;
                    _lastCheckpointPos = zone != null ? zone.entry.position :
                        (praderasCompleted ? route.forestGate.position + Vector3.forward * 3f :
                            route.swordAltar.position + Vector3.right * 2f);
                    foreach (var prop in FindObjectsByType<World.InteractableProp>(FindObjectsInactive.Exclude))
                    {
                        if (prop.interactableType != World.InteractableType.CheckpointShrine ||
                            prop.name != _lastCheckpointId ||
                            prop.GetComponentInParent<World.CampaignArea>() != zone) continue;
                        _lastCheckpointPos = prop.transform.position + Vector3.left * 2.6f;
                        break;
                    }
                    var ground = zone != null ? zone.GetComponentInChildren<Terrain>() :
                        GameObject.Find("Nivel1")?.GetComponent<Terrain>();
                    if (ground != null)
                        _lastCheckpointPos.y = ground.SampleHeight(_lastCheckpointPos) + ground.transform.position.y;
                    resume = _lastCheckpointPos;
                }
                WarpTo(resume + Vector3.up * .15f, campaign.area == 1 ? 180f : 0f);

                currentHP = MaxHP;
                currentStamina = MaxStamina;
                currentFlasks = maxFlasks;
                isDead = false;
                CancelInvoke(nameof(RespawnAtLastCheckpoint));
                BeyondTheSkyHUD.Instance?.HideDeathScreen();

                EquipWeapon((WeaponType)data.equippedWeapon);
                SyncPixelationWithLevel();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BeyondTheSky] Error al cargar partida: " + e.Message);
                return false;
            }
        }
    }
}
