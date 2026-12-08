using UnityEngine;

namespace BeyondTheSky.Visuals
{
    /// <summary>
    /// Controla la pixelación progresiva 3D del protagonista según el nivel acumulado (GDD Secciones 7 y 22).
    /// Nivel 1: Apariencia realista (Etapa 0)
    /// Nivel 2-4: Etapa 1 de pixelación
    /// Nivel 5-7: Etapa 2 de pixelación
    /// Nivel 8+: Etapa 3 de pixelación + corrupción visual de instancia
    /// </summary>
    [ExecuteAlways]
    public class ProgressivePixelationController : MonoBehaviour
    {
        [Header("Progresión de Nivel (GDD Sección 7)")]
        [Range(1, 12)]
        [Tooltip("Nivel acumulado del protagonista. Umbrales GDD: Nivel 1 (Realista), 2 (Etapa 1), 5 (Etapa 2), 8 (Etapa 3).")]
        public int playerLevel = 1;

        [Header("Umbrales de Etapa Visual")]
        public int stage1Threshold = 2;
        public int stage2Threshold = 5;
        public int stage3Threshold = 8;

        [Header("Estado Actual (Solo lectura)")]
        [SerializeField] private int currentPixelStage = 0;

        [Header("Referencias")]
        public Renderer[] targetRenderers;

        private static readonly int PixelStageProp = Shader.PropertyToID("_PixelStage");
        private static readonly int GlitchIntensityProp = Shader.PropertyToID("_GlitchIntensity");

        private MaterialPropertyBlock _propBlock;

        private void OnEnable()
        {
            AutoCollectRenderers();
            ApplyPixelationStage();
        }

        private void OnValidate()
        {
            AutoCollectRenderers();
            ApplyPixelationStage();
        }

        public void AutoCollectRenderers()
        {
            if (targetRenderers == null || targetRenderers.Length == 0)
            {
                targetRenderers = GetComponentsInChildren<Renderer>(true);
            }
        }

        public int CalculateStageForLevel(int level)
        {
            if (level >= stage3Threshold) return 3;
            if (level >= stage2Threshold) return 2;
            if (level >= stage1Threshold) return 1;
            return 0;
        }

        public void SetPlayerLevel(int newLevel)
        {
            playerLevel = Mathf.Max(1, newLevel);
            ApplyPixelationStage();
        }

        public void ApplyPixelationStage()
        {
            currentPixelStage = CalculateStageForLevel(playerLevel);
            if (_propBlock == null)
                _propBlock = new MaterialPropertyBlock();

            if (targetRenderers == null) return;

            float glitch = currentPixelStage == 3 ? 0.25f : (currentPixelStage == 2 ? 0.06f : 0.0f);

            foreach (var r in targetRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_propBlock);
                _propBlock.SetInt(PixelStageProp, currentPixelStage);
                _propBlock.SetFloat(GlitchIntensityProp, glitch);
                r.SetPropertyBlock(_propBlock);

                // También sincronizar en sharedMaterial si usa nuestro shader
                if (r.sharedMaterial != null && r.sharedMaterial.HasProperty(PixelStageProp))
                {
                    r.sharedMaterial.SetInt(PixelStageProp, currentPixelStage);
                    r.sharedMaterial.SetFloat(GlitchIntensityProp, glitch);
                }
            }
        }

        [ContextMenu("Probar Nivel 1 (Etapa 0 - Realista)")]
        public void TestStage0() => SetPlayerLevel(1);

        [ContextMenu("Probar Nivel 2 (Etapa 1 - Pixelación Ligera)")]
        public void TestStage1() => SetPlayerLevel(2);

        [ContextMenu("Probar Nivel 5 (Etapa 2 - Pixelación Media)")]
        public void TestStage2() => SetPlayerLevel(5);

        [ContextMenu("Probar Nivel 8 (Etapa 3 - Pixelación + Glitch)")]
        public void TestStage3() => SetPlayerLevel(8);
    }
}
