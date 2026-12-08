using System.Collections.Generic;
using UnityEngine;
using BeyondTheSky.Core;
using BeyondTheSky.UI;

namespace BeyondTheSky.World
{
    public enum InteractableType
    {
        WoodenSwordAltar = 0,
        CheckpointShrine = 1,
        BuggedNPC        = 2,
        IronSwordChest   = 3,
        UnstableFragment = 4,
        VillageSmith = 5,
        SwordGrave = 6,
        ForestThreshold = 7,
        AreaStation, AreaExit, AreaReturn, AreaShard
    }

    /// <summary>
    /// Objetos interactuables con tecla E / botón contextual táctil (GDD Secciones 4, 5, 8, 11 y 18):
    /// Altar de Espada de Madera, Checkpoint, NPC Bugueado, Cofre de Espada de Hierro y Fragmento Oculto.
    /// </summary>
    public class InteractableProp : MonoBehaviour
    {
        public static readonly List<InteractableProp> AllInteractables = new List<InteractableProp>();

        public InteractableType interactableType = InteractableType.CheckpointShrine;
        public string promptLabel = "Descansar en Checkpoint";
        public string subtitleReward = "";
        public float interactionRadius = 2.8f;
        public int stationIndex;
        public bool oneTimeUse = false;
        public bool hasBeenUsed = false;

        public string GetSubtitle()
        {
            if (interactableType == InteractableType.ForestThreshold)
                return PlayerStatsAndSaveSystem.Instance?.CanLeavePraderas == true ? "Cruzar al lindero del bosque" : "Examinar el sello del umbral";
            if (!string.IsNullOrEmpty(subtitleReward)) return subtitleReward;
            switch (interactableType)
            {
                case InteractableType.WoodenSwordAltar: return "RECOMPENSA: ESPADA DE MADERA (LVL 1)";
                case InteractableType.IronSwordChest:   return "RECOMPENSA: ESPADA DE HIERRO (LVL 2)";
                case InteractableType.CheckpointShrine: return "SANTUARIO: DESCANSAR Y SUBIR NIVEL";
                case InteractableType.BuggedNPC:        return "ENTIDAD: ALDEANO DE PRADERA (BUGUEADO)";
                case InteractableType.UnstableFragment: return "OBJETO: FRAGMENTO INESTABLE (+50 XP)";
                default: return "INTERACCIÓN DISPONIBLE";
            }
        }

        // Estado del NPC Bugueado (GDD Sección 11 y 21: Idle -> Diálogo normal -> Repetición -> Error -> Reset)
        private int _npcDialogueStep = 0;

        private static readonly string[] BuggedNpcLines =
        {
            "Aldeano: «Bienvenido, viajero. El camino hacia el bosque está custodiado por El Centinela.»",
            "Aldeano: «Bienvenido, viajero. El camino hacia el... [REPETICIÓN DE RUTINA #409]... custodiado por El Centinela.»",
            "SYS_ERR [0x00F4]: «ALERTA: No perteneces a esta instancia. Tu identificador de usuario NO está registrado en el sistema.»",
            "SYS_ERR [0x00F9]: «El Administrador purgará toda anomalía no registrada. Ve al umbral antes de que el ciclo se reinicie...»"
        };

        private void OnEnable()
        {
            if (!AllInteractables.Contains(this))
                AllInteractables.Add(this);
        }

        private void OnDestroy()
        {
            AllInteractables.Remove(this);
        }

        public void RestoreProgress(PlayerStatsAndSaveSystem stats)
        {
            switch (interactableType)
            {
                case InteractableType.WoodenSwordAltar: hasBeenUsed = stats.altarInspected; break;
                case InteractableType.IronSwordChest: hasBeenUsed = stats.unlockedIronSword; break;
                case InteractableType.BuggedNPC: _npcDialogueStep = stats.buggedNpcTalked ? 3 : 0; break;
                case InteractableType.UnstableFragment:
                    hasBeenUsed = stats.areaOneFragmentTaken;
                    gameObject.SetActive(!hasBeenUsed);
                    break;
            }
        }

        public bool CanInteract(Vector3 playerPos)
        {
            if (oneTimeUse && hasBeenUsed) return false;
            return Vector3.Distance(transform.position, playerPos) <= interactionRadius;
        }

        public void Interact(PlayerStatsAndSaveSystem stats)
        {
            if (stats == null || !isActiveAndEnabled || (oneTimeUse && hasBeenUsed)) return;
            if (interactableType >= InteractableType.AreaStation)
            {
                GetComponentInParent<CampaignArea>().Use(this, stats);
                return;
            }

            switch (interactableType)
            {
                case InteractableType.WoodenSwordAltar:
                    hasBeenUsed = true;
                    stats.altarInspected = true;
                    stats.EquipWeapon(WeaponType.WoodenSword);
                    BeyondTheSkyAudio.Play(SfxType.InteractBell);
                    if (BeyondTheSkyHUD.Instance != null)
                    {
                        BeyondTheSkyHUD.Instance.ShowNotification("NOTIFICACIÓN", "Altar inspeccionado con éxito.");
                        BeyondTheSkyHUD.Instance.ShowNotification("OBJETO ADQUIRIDO", "Espada de Madera añadida al inventario.");
                        BeyondTheSkyHUD.Instance.ShowNotification("NOTIFICACIÓN", "Tutorial de combate activado.");
                    }
                    DiegeticWindow3D.SpawnInFrontOfPlayer(
                        stats.transform,
                        "OBJETO EQUIPADO",
                        "Espada de Madera (Daño Base: 15)\n[Clic Izq: Ataque Ligero | Clic Der: Ataque Pesado]",
                        new Color(0.95f, 0.78f, 0.32f, 0.95f),
                        5.0f);
                    break;

                case InteractableType.IronSwordChest:
                    hasBeenUsed = true;
                    stats.EquipWeapon(WeaponType.IronSword);
                    stats.SaveMilestone();
                    BeyondTheSkyAudio.Play(SfxType.LevelUpChord);
                    if (BeyondTheSkyHUD.Instance != null)
                        BeyondTheSkyHUD.Instance.ShowNotification("OBJETO ADQUIRIDO", "Espada de Hierro (Nivel 2) añadida al inventario.");
                    DiegeticWindow3D.SpawnInFrontOfPlayer(
                        stats.transform,
                        "ARMA DESCUBIERTA",
                        "Espada de Hierro equipada (Daño Base: 26)\nMayor alcance y ruptura de postura",
                        new Color(0.75f, 0.88f, 1.0f, 0.95f),
                        5.5f);
                    break;

                case InteractableType.CheckpointShrine:
                    stats.SaveAtCheckpoint(gameObject.name, stats.transform.position, true);
                    BeyondTheSkyAudio.Play(SfxType.HealChime);
                    if (BeyondTheSkyHUD.Instance != null)
                    {
                        BeyondTheSkyHUD.Instance.ShowNotification("CHECKPOINT", "Santuario sincronizado: Vitalidad y Frascos restaurados.");
                        BeyondTheSkyHUD.Instance.OpenCheckpointMenu();
                    }
                    DiegeticWindow3D.SpawnInFrontOfPlayer(
                        stats.transform,
                        "CHECKPOINT SINCRONIZADO",
                        "Vitalidad y Frascos restaurados — Partida guardada",
                        new Color(1.0f, 0.82f, 0.32f, 0.95f),
                        3.5f);
                    break;

                case InteractableType.BuggedNPC:
                    string line = BuggedNpcLines[_npcDialogueStep % BuggedNpcLines.Length];
                    bool isGlitchLine = (_npcDialogueStep % BuggedNpcLines.Length) >= 2;
                    _npcDialogueStep++;


                    if (isGlitchLine)
                    {
                        BeyondTheSkyAudio.Play(SfxType.GlitchBuzz);
                        if (!stats.buggedNpcTalked)
                        {
                            stats.buggedNpcTalked = true;
                            stats.SaveMilestone();
                        }
                        stats.currentObjective = "Derrota al Jefe I: El Centinela en la arena al final del sendero";
                        if (BeyondTheSkyHUD.Instance != null)
                            BeyondTheSkyHUD.Instance.ShowNotification("SYS_ALERTA", "Fallo de memoria detectado: «No perteneces a esta instancia»");
                        DiegeticWindow3D.SpawnInFrontOfPlayer(
                            stats.transform,
                            "ERROR DE RUTINA // NPC_04",
                            "«No perteneces a esta instancia»",
                            new Color(1.0f, 0.28f, 0.36f, 0.95f),
                            4.5f);
                    }

                    if (BeyondTheSkyHUD.Instance != null)
                        BeyondTheSkyHUD.Instance.ShowDialogue(line, isGlitchLine);
                    break;

                case InteractableType.VillageSmith:
                    BeyondTheSkyHUD.Instance?.ShowDialogue(stats.unlockedIronSword
                        ? "Herrera: Esa hoja de hierro rompe la guardia. Espera a que termine el barrido y golpea."
                        : "Herrera: Dejé una espada de hierro en el cofre junto al arco. El guardián vigila la entrada.", false);
                    break;
                case InteractableType.SwordGrave:
                    BeyondTheSkyHUD.Instance?.ShowDialogue(stats.areaOneFragmentTaken
                        ? "La inscripción responde al fragmento. Tres esquirlas reunidas despertarán la espada negra."
                        : "Una espada sin filo descansa aquí. En la raíz del gran árbol brilla la primera de tres esquirlas.", false);
                    break;
                case InteractableType.ForestThreshold:
                    if (!stats.CanLeavePraderas)
                    {
                        BeyondTheSkyHUD.Instance?.ShowDialogue("El sello sigue activo. " + stats.currentObjective, true);
                        break;
                    }
                    if (!stats.praderasCompleted)
                    {
                        stats.praderasCompleted = true;
                        stats.SaveAtCheckpoint("Lindero_del_Bosque", stats.transform.position, false);
                    }
                    BeyondTheSkyHUD.Instance?.ShowPraderasVictory();
                    break;
                case InteractableType.UnstableFragment:
                    hasBeenUsed = true;
                    stats.areaOneFragmentTaken = true;
                    stats.unstableFragments++;
                    stats.GrantXPAndEcos(50, 30, false);
                    BeyondTheSkyAudio.Play(SfxType.LevelUpChord);
                    if (BeyondTheSkyHUD.Instance != null)
                        BeyondTheSkyHUD.Instance.ShowNotification("RESONANCIA", $"Fragmento Inestable absorbido ({stats.unstableFragments}/3) +50 XP");
                    if (stats.unstableFragments >= 3)
                    {
                        stats.EquipWeapon(WeaponType.BlackSword);
                        DiegeticWindow3D.SpawnInFrontOfPlayer(
                            stats.transform,
                            "SECRETO DESBLOQUEADO // DUAL WIELD",
                            "3 Fragmentos Inestables reunidos -> Espada Negra activada",
                            new Color(0.68f, 0.32f, 1.0f, 0.95f),
                            6.0f);
                    }
                    else
                    {
                        DiegeticWindow3D.SpawnInFrontOfPlayer(
                            stats.transform,
                            "FRAGMENTO INESTABLE",
                            $"Fragmento oculto obtenido ({stats.unstableFragments}/3) +50 XP",
                            new Color(0.32f, 0.92f, 1.0f, 0.95f),
                            4.5f);
                    }
                    stats.SaveMilestone();
                    gameObject.SetActive(false);
                    break;
            }
        }
    }
}
