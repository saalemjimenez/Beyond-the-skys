using BeyondTheSky.Core;
using UnityEngine;

namespace BeyondTheSky.World
{
    public class PraderasRoute : MonoBehaviour
    {
        public static PraderasRoute Instance { get; private set; }
        public Transform swordAltar, wolf, villager, sentinel, forestGate;
        public GameObject seal;
        public CampaignArea forest, city;
        private Transform _destination;

        private void OnEnable() => Instance = this;
        private void OnDisable() { if (Instance == this) Instance = null; }

        public void Activate(PlayerStatsAndSaveSystem stats)
        {
            var progress = stats.campaign;
            foreach (var zone in new[] { forest, city })
            {
                if (zone == null) continue;
                bool active = progress.area == zone.number;
                if (active) zone.Restore(progress);
                zone.gameObject.SetActive(active);
            }
            BeyondTheSky.UI.BeyondTheSkyHUD.Instance?.SetActiveBoss(null);
        }

        public void Travel(PlayerStatsAndSaveSystem stats, int number, bool returning = false)
        {
            if (number == 2 && !stats.praderasCompleted || number == 3 && !stats.campaign.aberrationDefeated) return;
            var zone = number == 2 ? forest : city;
            Vector3 point = number == 1 ? forestGate.position + Vector3.forward * 3f :
                (returning ? zone.exit.position - Vector3.forward * 4f : zone.entry.position);
            stats.campaign.area = number;
            if (number >= 2) stats.unlockedFragmentedVision = true;
            Activate(stats);
            stats.WarpTo(point + Vector3.up * .15f, returning ? 180f : 0f);
            string name = number == 1 ? "Praderas del Origen" : zone.Title;
            stats.SaveAtCheckpoint(name, point, true);
            BeyondTheSky.UI.BeyondTheSkyHUD.Instance?.ShowDiegeticBanner(name,
                number == 2 ? "Las piedras recuerdan: Raíz, Luna y Sol. Activa Visión Fragmentada." :
                number == 3 ? "Interroga las tres terminales y llega a la torre central." : "El camino hacia el bosque sigue abierto.", Color.yellow, 5f);
        }

        private void LateUpdate()
        {
            var stats = PlayerStatsAndSaveSystem.Instance;
            if (stats == null) return;
            if (stats.campaign.area > 1)
            {
                var zone = stats.campaign.area == 2 ? forest : city;
                _destination = zone.Objective(stats);
                return;
            }
            if (seal != null && seal.activeSelf == stats.CanLeavePraderas)
                seal.SetActive(!stats.CanLeavePraderas);

            if (stats.praderasCompleted)
                Guide(stats, forestGate, "Cruza el umbral para viajar al Bosque Fragmentado");
            else if (!stats.altarInspected && !stats.firstWolfRewardClaimed)
                Guide(stats, swordAltar, "Recoge la espada de madera del altar");
            else if (!stats.firstWolfRewardClaimed)
                Guide(stats, wolf, "Derrota a un lobo del sendero");
            else if (!stats.buggedNpcTalked)
                Guide(stats, villager, "Habla con el aldeano hasta descubrir la anomalía");
            else if (!stats.boss1Defeated)
                Guide(stats, sentinel, "Atraviesa las ruinas y derrota al Centinela");
            else
                Guide(stats, forestGate, "Cruza el umbral del Bosque Fragmentado");
        }

        private void Guide(PlayerStatsAndSaveSystem stats, Transform destination, string objective)
        {
            _destination = destination;
            stats.currentObjective = objective;
        }

        public string Bearing(Transform player)
        {
            if (_destination == null) return "";
            var toTarget = Vector3.ProjectOnPlane(_destination.position - player.position, Vector3.up);
            var camera = Camera.main;
            Vector3 forward = camera != null ? camera.transform.forward : player.forward;
            float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(forward, Vector3.up), toTarget, Vector3.up);
            string direction = Mathf.Abs(angle) < 35 ? "frente" : Mathf.Abs(angle) > 145 ? "detrás" : angle < 0 ? "izquierda" : "derecha";
            return $"   ·   {Mathf.RoundToInt(toTarget.magnitude)} m {direction}";
        }
    }
}
