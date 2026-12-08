using BeyondTheSky.Core;
using BeyondTheSky.Combat;
using BeyondTheSky.UI;
using UnityEngine;

namespace BeyondTheSky.AI
{
    [RequireComponent(typeof(VoxelEnemyAI))]
    public class CampaignBoss : MonoBehaviour
    {
        public GameObject[] echoes;
        public GameObject warning;
        private VoxelEnemyAI _enemy;
        private Vector3 _home, _strike;
        private float _timer;
        private bool _casting;
        private bool IsFinal => _enemy.archetype == EnemyArchetype.Administrator;
        private bool Vision => SoulslikeCombatController.Instance != null && SoulslikeCombatController.Instance.isFragmentedVisionActive;

        private void Awake() { _enemy = GetComponent<VoxelEnemyAI>(); _home = transform.position; }
        private void OnDisable() { if (warning != null) warning.SetActive(false); _casting = false; _timer = 0f; }

        public bool AcceptHit()
        {
            if (IsFinal || _enemy.bossPhase != 2 || Vision) return true;
            BeyondTheSkyHUD.Instance?.ShowDialogue("Su silueta se deshace. Usa Visión Fragmentada para golpear el núcleo real.", true);
            return false;
        }

        private void Update()
        {
            var s = PlayerStatsAndSaveSystem.Instance;
            if (s == null || s.isDead || !_enemy.IsAlive || Time.timeScale == 0f) return;
            float hp = _enemy.currentHP / _enemy.maxHP;
            int phase = hp <= .33f ? 3 : hp <= .68f ? 2 : 1;
            if (phase != _enemy.bossPhase)
            {
                _enemy.bossPhase = phase;
                BeyondTheSkyAudio.Play(SfxType.BossAlert);
                BeyondTheSkyHUD.Instance?.ShowDiegeticBanner(_enemy.DisplayName,
                    IsFinal ? (phase == 3 ? "La arena se fragmenta. Sal de la marca antes del impacto." : "Salto de instancia detectado.")
                    : (phase == 3 ? "Núcleo expuesto." : "Copias activas. Revela la entidad real con Visión Fragmentada."), Color.magenta, 4f);
            }
            bool near = Vector3.Distance(s.transform.position, _home) < 25f;
            for (int i = 0; i < echoes.Length; i++)
            {
                bool visible = near && phase >= 2 && !Vision && (IsFinal || phase == 2);
                if (echoes[i].activeSelf != visible) echoes[i].SetActive(visible);
                if (visible)
                {
                    float a = Time.time * .8f + i * Mathf.PI;
                    echoes[i].transform.position = transform.position + new Vector3(Mathf.Cos(a)*3f, 0, Mathf.Sin(a)*3f);
                    echoes[i].transform.rotation = transform.rotation;
                }
            }
            if (!near) { _casting = false; warning.SetActive(false); _timer = 0f; return; }
            _timer += Time.deltaTime;
            if (!_casting && _timer >= (phase == 3 ? 4f : 6f))
            {
                _strike = _home + Vector3.ClampMagnitude(Vector3.ProjectOnPlane(s.transform.position - _home, Vector3.up), 12f);
                warning.transform.position = _strike + Vector3.up * .055f;
                warning.transform.localScale = Vector3.one * (phase == 3 ? 1.45f : 1f);
                warning.SetActive(true); _casting = true; _timer = 0;
            }
            else if (_casting && _timer >= 1.35f)
            {
                warning.SetActive(false); _casting = false; _timer = 0f;
                transform.position = _strike;
                if (Vector3.Distance(_strike,s.transform.position) < (phase == 3 ? 3.5f : 2.4f))
                    s.ReceivePlayerDamage(_enemy.attackDamage, _strike);
            }
        }

        public void Defeated(PlayerStatsAndSaveSystem s)
        {
            BeyondTheSkyAudio.Play(SfxType.LevelUpChord);
            if (IsFinal) s.campaign.administratorDefeated = true;
            else s.campaign.aberrationDefeated = true;
            BeyondTheSkyHUD.Instance.SetActiveBoss(null);
            s.SaveMilestone();
            if (IsFinal) BeyondTheSkyHUD.Instance.ShowDiegeticBanner("Torre central desbloqueada",
                "El Administrador ha caído. Activa la interfaz central para consultar tu registro.", Color.yellow, 6f);
            else BeyondTheSkyHUD.Instance.ShowDiegeticBanner("Bosque Fragmentado completado",
                "La Aberración ha caído. Cruza el portal de la ciudad.", Color.yellow, 6f);
        }
    }
}
