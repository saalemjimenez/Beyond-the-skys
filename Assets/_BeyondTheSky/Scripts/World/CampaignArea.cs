using System;
using UnityEngine;
using BeyondTheSky.AI;
using BeyondTheSky.Core;
using BeyondTheSky.Combat;
using BeyondTheSky.UI;

namespace BeyondTheSky.World
{
    [Serializable]
    public class CampaignProgress
    {
        public int area = 1;
        public int runes, terminals;
        public bool aberrationDefeated, administratorDefeated;
        public bool forestShard, cityShard;
        public bool finalRecordRead;
    }

    public class CampaignArea : MonoBehaviour
    {
        public int number;
        public Transform entry, exit;
        public Transform[] stations;
        public GameObject passage, shard;
        public GameObject[] glyphs;
        public VoxelEnemyAI boss;

        public bool IsForest => number == 2;
        public string Title => IsForest ? "Bosque Fragmentado" : "Ciudad Vacía";
        public bool Open(CampaignProgress p) => IsForest ? p.runes >= 3 : (p.terminals & 7) == 7;
        public bool Defeated(CampaignProgress p) => IsForest ? p.aberrationDefeated : p.administratorDefeated;

        public void Restore(CampaignProgress p)
        {
            passage.SetActive(IsForest ? Open(p) : !Open(p));
            boss.gameObject.SetActive(Open(p) && !Defeated(p));
            shard.SetActive(!(IsForest ? p.forestShard : p.cityShard));
        }

        private void LateUpdate()
        {
            var s = PlayerStatsAndSaveSystem.Instance;
            if (s == null || s.campaign.area != number) return;
            if (s.transform.position.y < entry.position.y - 7f && !s.isDead)
            {
                s.RespawnAtLastCheckpoint();
                BeyondTheSkyHUD.Instance?.ShowNotification("SANTUARIO", "El santuario ha reconstruido tu cuerpo.");
            }
            if (!IsForest) return;
            bool reveal = SoulslikeCombatController.Instance != null && SoulslikeCombatController.Instance.isFragmentedVisionActive;
            if (glyphs != null)
            {
                foreach (var glyph in glyphs)
                    if (glyph != null && glyph.activeSelf != reveal) glyph.SetActive(reveal);
            }
        }

        public Transform Objective(PlayerStatsAndSaveSystem s)
        {
            var p = s.campaign;
            if (!Open(p))
            {
                if (IsForest)
                {
                    s.currentObjective = "Revela los sellos con Visión · Raíz, Luna, Sol (" + p.runes + "/3)";
                    return stations != null && stations.Length > 0 ? stations[Mathf.Clamp(p.runes, 0, stations.Length - 1)] : exit;
                }
                int nearest = -1;
                int read = 0;
                if (stations != null)
                {
                    for (int i = 0; i < stations.Length; i++)
                    {
                        if (stations[i] == null) continue;
                        if ((p.terminals & (1 << i)) != 0) { read++; continue; }
                        if (nearest < 0 || (stations[i].position - s.transform.position).sqrMagnitude <
                            (stations[nearest].position - s.transform.position).sqrMagnitude) nearest = i;
                    }
                }
                s.currentObjective = $"Investiga las terminales de la ciudad ({read}/3)";
                return nearest >= 0 ? stations[nearest] : exit;
            }
            if (!Defeated(p))
            {
                s.currentObjective = IsForest ? "Cruza el puente y revela a La Aberración" : "Entra en la torre y derrota al Administrador";
                return boss.transform;
            }
            s.currentObjective = IsForest ? "Cruza el portal de la Ciudad Vacía" :
                p.finalRecordRead ? "Campaña completada · Explora la ciudad" : "Activa la interfaz central de la torre";
            return exit;
        }

        public void Use(InteractableProp prop, PlayerStatsAndSaveSystem s)
        {
            var p = s.campaign;
            var hud = BeyondTheSkyHUD.Instance;
            if (p.area != number) return;
            switch (prop.interactableType)
            {
                case InteractableType.AreaStation:
                    int i = prop.stationIndex;
                    if (IsForest)
                    {
                        if (p.runes >= 3) { hud.ShowDialogue("El puente está restaurado.", false); return; }
                        if (!SoulslikeCombatController.Instance.isFragmentedVisionActive)
                        { hud.ShowDialogue("La piedra parece vacía. Activa Visión Fragmentada para leerla.", false); return; }
                        if (p.runes != i)
                        { hud.ShowDialogue("El eco no responde. Recuerda el orden: Raíz, Luna, Sol.", true); return; }
                        p.runes++;
                        BeyondTheSkyAudio.Play(SfxType.InteractBell);
                        hud.ShowNotification("SELLO", p.runes == 3 ? "El puente ha recuperado su forma." : "Símbolo enlazado.");
                    }
                    else
                    {
                        string[] records = { "Censo: 14 208 identidades archivadas. Usuarios activos: 1.",
                            "Vigilancia: los Cazadores pierden el rastro cuando rompes la línea de visión.",
                            "Torre: el Administrador ha solicitado la eliminación del usuario sin registro." };
                        hud.ShowDialogue(records[Mathf.Clamp(i, 0, records.Length - 1)], false);
                        BeyondTheSkyAudio.Play(SfxType.InteractBell);
                        if ((p.terminals & (1 << i)) != 0) return;
                        p.terminals |= 1 << i;
                        if (Open(p)) hud.ShowNotification("ACCESO", "La puerta de la torre está abierta.");
                    }
                    Restore(p);
                    s.SaveMilestone();
                    break;
                case InteractableType.AreaShard:
                    if (IsForest ? p.forestShard : p.cityShard) return;
                    if (IsForest) p.forestShard = true; else p.cityShard = true;
                    s.unstableFragments++;
                    s.GrantXPAndEcos(50, 30, false);
                    if (s.unstableFragments >= 3) s.EquipWeapon(WeaponType.BlackSword);
                    hud.ShowNotification("RESONANCIA", s.unstableFragments >= 3 ? "Espada negra desbloqueada." : $"Fragmentos reunidos: {s.unstableFragments}/3");
                    Restore(p);
                    s.SaveMilestone();
                    break;
                case InteractableType.AreaReturn:
                    PraderasRoute.Instance.Travel(s, number - 1, true);
                    break;
                case InteractableType.AreaExit:
                    if (!Defeated(p)) { hud.ShowDialogue("El guardián de esta zona aún conserva el sello.", true); return; }
                    if (IsForest) PraderasRoute.Instance.Travel(s, 3);
                    else
                    {
                        if (!p.finalRecordRead)
                        {
                            p.finalRecordRead = true;
                            s.SaveMilestone();
                        }
                        hud.ShowPraderasVictory();
                    }
                    break;
            }
        }
    }
}
