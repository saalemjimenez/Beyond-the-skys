using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace BeyondTheSky.Visuals
{
    /// <summary>
    /// Controlador de Cielo Dinámico (Día -> Atardecer -> Anochecer -> Noche) y Nubes Voxel en Movimiento
    /// para Beyond the Sky. Funciona tanto en Play Mode como en Edit Mode.
    /// </summary>
    [ExecuteAlways]
    public class DynamicDayNightCycle : MonoBehaviour
    {
        [Header("Reloj del Día (0h - 24h)")]
        [Tooltip("Hora actual del día (6.75 = Amanecer, 9.5 = Mañana, 13 = Mediodía, 18.25 = Atardecer, 19.65 = Crepúsculo, 23 = Noche).")]
        [Range(0f, 24f)]
        public float timeOfDay = 10.0f;

        [Tooltip("Si está activo, el tiempo avanza automáticamente en Play Mode.")]
        public bool autoAdvance = true;

        [Tooltip("Duración en minutos reales de un ciclo completo de 24 horas (ej. 4.5 min).")]
        [Range(0.5f, 30f)]
        public float dayDurationInMinutes = 4.5f;

        [Tooltip("Si está activo, al llegar a la noche (22:30h) se detiene ahí en vez de reiniciar al amanecer.")]
        public bool stopAtNightfall = false;

        [Header("Movimiento y Estilo de Nubes Voxel")]
        [Tooltip("Velocidad a la que se desplazan las nubes con el viento.")]
        [Range(0f, 4f)]
        public float cloudWindSpeed = 0.35f;

        [Tooltip("Dirección del viento en grados.")]
        [Range(0f, 360f)]
        public float windDirectionDegrees = 25f;

        [Tooltip("Cobertura / cantidad de nubes en el cielo (0 = despejado, 1 = nublado).")]
        [Range(0f, 1f)]
        public float cloudCoverage = 0.52f;

        [Tooltip("Suavidad del borde de las nubes.")]
        [Range(0.02f, 0.35f)]
        public float cloudSoftness = 0.10f;

        [Tooltip("Escala del tamaño de las nubes.")]
        [Range(0.4f, 3.0f)]
        public float cloudScale = 1.25f;

        [Tooltip("Cuantización Pixel-Art de las nubes (240 = estilo Pixel/Voxel nítido, 0 = suave).")]
        [Range(0f, 512f)]
        public float cloudPixelSteps = 240f;

        [Tooltip("Animar el movimiento de las nubes también en la vista de Escena (Edit Mode).")]
        public bool animateCloudsInEditor = true;

        [Header("Referencias de Iluminación")]
        public Light directionalLight;
        public Material skyboxMaterial;

        [Tooltip("Ajustar automáticamente la niebla y luz ambiental del mapa según la hora del día.")]
        public bool syncAmbientAndFog = true;

        private Vector4 _cloudWindOffset;
        private double _lastEditorTime;

        // IDs de propiedades del shader
        private static readonly int ZenithColorId        = Shader.PropertyToID("_ZenithColor");
        private static readonly int MidSkyColorId        = Shader.PropertyToID("_MidSkyColor");
        private static readonly int HorizonColorId       = Shader.PropertyToID("_HorizonColor");
        private static readonly int GroundColorId        = Shader.PropertyToID("_GroundColor");
        private static readonly int SunsetGlowColorId    = Shader.PropertyToID("_SunsetGlowColor");
        private static readonly int SunsetGlowStrengthId = Shader.PropertyToID("_SunsetGlowStrength");
        private static readonly int SunDirId             = Shader.PropertyToID("_SunDir");
        private static readonly int SunColorId           = Shader.PropertyToID("_SunColor");
        private static readonly int SunSizeId            = Shader.PropertyToID("_SunSize");
        private static readonly int MoonDirId            = Shader.PropertyToID("_MoonDir");
        private static readonly int MoonColorId          = Shader.PropertyToID("_MoonColor");
        private static readonly int MoonSizeId           = Shader.PropertyToID("_MoonSize");
        private static readonly int StarIntensityId      = Shader.PropertyToID("_StarIntensity");
        private static readonly int CloudLitColorId      = Shader.PropertyToID("_CloudLitColor");
        private static readonly int CloudMidColorId      = Shader.PropertyToID("_CloudMidColor");
        private static readonly int CloudShadowColorId   = Shader.PropertyToID("_CloudShadowColor");
        private static readonly int CloudCoverageId      = Shader.PropertyToID("_CloudCoverage");
        private static readonly int CloudSoftnessId      = Shader.PropertyToID("_CloudSoftness");
        private static readonly int CloudScaleId         = Shader.PropertyToID("_CloudScale");
        private static readonly int CloudSpeedId         = Shader.PropertyToID("_CloudSpeed");
        private static readonly int CloudWindOffsetId    = Shader.PropertyToID("_CloudWindOffset");
        private static readonly int CloudPixelStepsId    = Shader.PropertyToID("_CloudPixelSteps");

        [Serializable]
        private struct SkyKeyframe
        {
            public float hour;
            public Color zenith;
            public Color midSky;
            public Color horizon;
            public Color ground;
            public Color sunsetGlow;
            public float sunsetStrength;
            public Color sunColor;
            public Color cloudLit;
            public Color cloudMid;
            public Color cloudShadow;
            public Color dirLightColor;
            public float dirLightIntensity;
            public Color ambientSky;
            public Color ambientEquator;
            public Color ambientGround;
            public Color fogColor;
            public float starIntensity;
        }

        // Paleta cromática original por fases del día (Praderas del Origen)
        private static readonly SkyKeyframe[] Keyframes =
        {
            // 00:00 - Noche Profunda Estrellada
            new SkyKeyframe
            {
                hour              = 0.0f,
                zenith            = new Color(0.03f, 0.06f, 0.16f),
                midSky            = new Color(0.06f, 0.12f, 0.26f),
                horizon           = new Color(0.11f, 0.20f, 0.36f),
                ground            = new Color(0.05f, 0.08f, 0.12f),
                sunsetGlow        = new Color(0.16f, 0.30f, 0.52f),
                sunsetStrength    = 0.12f,
                sunColor          = new Color(0.25f, 0.30f, 0.40f),
                cloudLit          = new Color(0.32f, 0.44f, 0.64f),
                cloudMid          = new Color(0.18f, 0.26f, 0.42f),
                cloudShadow       = new Color(0.09f, 0.13f, 0.24f),
                dirLightColor     = new Color(0.52f, 0.68f, 0.95f),
                dirLightIntensity = 0.38f,
                ambientSky        = new Color(0.16f, 0.24f, 0.40f),
                ambientEquator    = new Color(0.12f, 0.18f, 0.28f),
                ambientGround     = new Color(0.07f, 0.09f, 0.14f),
                fogColor          = new Color(0.09f, 0.15f, 0.27f),
                starIntensity     = 1.15f
            },
            // 05:15 - Pre-Amanecer (Alba Violeta)
            new SkyKeyframe
            {
                hour              = 5.25f,
                zenith            = new Color(0.09f, 0.13f, 0.34f),
                midSky            = new Color(0.26f, 0.24f, 0.48f),
                horizon           = new Color(0.76f, 0.46f, 0.48f),
                ground            = new Color(0.12f, 0.13f, 0.18f),
                sunsetGlow        = new Color(0.98f, 0.56f, 0.38f),
                sunsetStrength    = 0.75f,
                sunColor          = new Color(1.00f, 0.68f, 0.42f),
                cloudLit          = new Color(0.98f, 0.72f, 0.64f),
                cloudMid          = new Color(0.64f, 0.48f, 0.58f),
                cloudShadow       = new Color(0.28f, 0.24f, 0.40f),
                dirLightColor     = new Color(0.96f, 0.68f, 0.52f),
                dirLightIntensity = 0.72f,
                ambientSky        = new Color(0.34f, 0.32f, 0.48f),
                ambientEquator    = new Color(0.45f, 0.34f, 0.38f),
                ambientGround     = new Color(0.16f, 0.15f, 0.18f),
                fogColor          = new Color(0.52f, 0.42f, 0.48f),
                starIntensity     = 0.45f
            },
            // 06:45 - Amanecer Dorado (Sunrise)
            new SkyKeyframe
            {
                hour              = 6.75f,
                zenith            = new Color(0.18f, 0.40f, 0.74f),
                midSky            = new Color(0.46f, 0.64f, 0.86f),
                horizon           = new Color(0.98f, 0.78f, 0.56f),
                ground            = new Color(0.22f, 0.24f, 0.22f),
                sunsetGlow        = new Color(1.00f, 0.66f, 0.32f),
                sunsetStrength    = 0.85f,
                sunColor          = new Color(1.00f, 0.84f, 0.52f),
                cloudLit          = new Color(1.00f, 0.90f, 0.74f),
                cloudMid          = new Color(0.88f, 0.74f, 0.68f),
                cloudShadow       = new Color(0.52f, 0.50f, 0.64f),
                dirLightColor     = new Color(1.00f, 0.84f, 0.62f),
                dirLightIntensity = 1.18f,
                ambientSky        = new Color(0.48f, 0.58f, 0.74f),
                ambientEquator    = new Color(0.66f, 0.56f, 0.48f),
                ambientGround     = new Color(0.26f, 0.25f, 0.22f),
                fogColor          = new Color(0.76f, 0.72f, 0.66f),
                starIntensity     = 0.0f
            },
            // 09:30 - Mañana Radiante
            new SkyKeyframe
            {
                hour              = 9.5f,
                zenith            = new Color(0.14f, 0.44f, 0.84f),
                midSky            = new Color(0.36f, 0.66f, 0.94f),
                horizon           = new Color(0.74f, 0.88f, 0.98f),
                ground            = new Color(0.26f, 0.32f, 0.26f),
                sunsetGlow        = new Color(1.00f, 0.88f, 0.68f),
                sunsetStrength    = 0.20f,
                sunColor          = new Color(1.00f, 0.96f, 0.82f),
                cloudLit          = new Color(1.00f, 0.99f, 0.96f),
                cloudMid          = new Color(0.88f, 0.92f, 0.96f),
                cloudShadow       = new Color(0.60f, 0.69f, 0.80f),
                dirLightColor     = new Color(1.00f, 0.95f, 0.84f),
                dirLightIntensity = 1.48f,
                ambientSky        = new Color(0.54f, 0.68f, 0.84f),
                ambientEquator    = new Color(0.58f, 0.66f, 0.72f),
                ambientGround     = new Color(0.32f, 0.36f, 0.28f),
                fogColor          = new Color(0.62f, 0.76f, 0.88f),
                starIntensity     = 0.0f
            },
            // 13:00 - Mediodía (Cielo Azul Profundo de las Praderas)
            new SkyKeyframe
            {
                hour              = 13.0f,
                zenith            = new Color(0.11f, 0.38f, 0.82f),
                midSky            = new Color(0.30f, 0.62f, 0.94f),
                horizon           = new Color(0.68f, 0.85f, 0.98f),
                ground            = new Color(0.28f, 0.34f, 0.27f),
                sunsetGlow        = new Color(1.00f, 0.94f, 0.78f),
                sunsetStrength    = 0.14f,
                sunColor          = new Color(1.00f, 0.97f, 0.86f),
                cloudLit          = new Color(1.00f, 1.00f, 0.98f),
                cloudMid          = new Color(0.89f, 0.93f, 0.97f),
                cloudShadow       = new Color(0.58f, 0.67f, 0.79f),
                dirLightColor     = new Color(1.00f, 0.96f, 0.86f),
                dirLightIntensity = 1.58f,
                ambientSky        = new Color(0.56f, 0.70f, 0.86f),
                ambientEquator    = new Color(0.62f, 0.68f, 0.74f),
                ambientGround     = new Color(0.35f, 0.39f, 0.30f),
                fogColor          = new Color(0.58f, 0.73f, 0.86f),
                starIntensity     = 0.0f
            },
            // 16:30 - Tarde Templada (Pre-Golden Hour)
            new SkyKeyframe
            {
                hour              = 16.5f,
                zenith            = new Color(0.15f, 0.40f, 0.78f),
                midSky            = new Color(0.42f, 0.64f, 0.88f),
                horizon           = new Color(0.88f, 0.82f, 0.68f),
                ground            = new Color(0.26f, 0.29f, 0.24f),
                sunsetGlow        = new Color(1.00f, 0.74f, 0.38f),
                sunsetStrength    = 0.48f,
                sunColor          = new Color(1.00f, 0.88f, 0.62f),
                cloudLit          = new Color(1.00f, 0.95f, 0.84f),
                cloudMid          = new Color(0.88f, 0.82f, 0.78f),
                cloudShadow       = new Color(0.55f, 0.58f, 0.70f),
                dirLightColor     = new Color(1.00f, 0.89f, 0.68f),
                dirLightIntensity = 1.42f,
                ambientSky        = new Color(0.52f, 0.62f, 0.76f),
                ambientEquator    = new Color(0.64f, 0.58f, 0.50f),
                ambientGround     = new Color(0.30f, 0.31f, 0.24f),
                fogColor          = new Color(0.72f, 0.72f, 0.68f),
                starIntensity     = 0.0f
            },
            // 18:15 - Atardecer Dorado / Arrebol (Sunset)
            new SkyKeyframe
            {
                hour              = 18.25f,
                zenith            = new Color(0.16f, 0.22f, 0.52f),
                midSky            = new Color(0.52f, 0.36f, 0.56f),
                horizon           = new Color(0.98f, 0.52f, 0.26f),
                ground            = new Color(0.18f, 0.16f, 0.18f),
                sunsetGlow        = new Color(1.00f, 0.42f, 0.16f),
                sunsetStrength    = 1.15f,
                sunColor          = new Color(1.00f, 0.62f, 0.24f),
                cloudLit          = new Color(1.00f, 0.74f, 0.42f),
                cloudMid          = new Color(0.86f, 0.46f, 0.44f),
                cloudShadow       = new Color(0.34f, 0.24f, 0.42f),
                dirLightColor     = new Color(1.00f, 0.66f, 0.36f),
                dirLightIntensity = 1.12f,
                ambientSky        = new Color(0.42f, 0.34f, 0.52f),
                ambientEquator    = new Color(0.68f, 0.42f, 0.32f),
                ambientGround     = new Color(0.22f, 0.18f, 0.18f),
                fogColor          = new Color(0.74f, 0.46f, 0.38f),
                starIntensity     = 0.15f
            },
            // 19:40 - Crepúsculo / Anochecer (Dusk)
            new SkyKeyframe
            {
                hour              = 19.65f,
                zenith            = new Color(0.06f, 0.10f, 0.28f),
                midSky            = new Color(0.18f, 0.18f, 0.38f),
                horizon           = new Color(0.58f, 0.32f, 0.38f),
                ground            = new Color(0.08f, 0.10f, 0.14f),
                sunsetGlow        = new Color(0.92f, 0.36f, 0.28f),
                sunsetStrength    = 0.65f,
                sunColor          = new Color(0.90f, 0.42f, 0.28f),
                cloudLit          = new Color(0.72f, 0.48f, 0.56f),
                cloudMid          = new Color(0.34f, 0.28f, 0.46f),
                cloudShadow       = new Color(0.14f, 0.15f, 0.28f),
                dirLightColor     = new Color(0.64f, 0.58f, 0.82f),
                dirLightIntensity = 0.55f,
                ambientSky        = new Color(0.24f, 0.26f, 0.44f),
                ambientEquator    = new Color(0.32f, 0.24f, 0.32f),
                ambientGround     = new Color(0.10f, 0.11f, 0.16f),
                fogColor          = new Color(0.26f, 0.22f, 0.34f),
                starIntensity     = 0.78f
            },
            // 21:15 - Noche Cerrada
            new SkyKeyframe
            {
                hour              = 21.25f,
                zenith            = new Color(0.03f, 0.06f, 0.16f),
                midSky            = new Color(0.06f, 0.12f, 0.26f),
                horizon           = new Color(0.11f, 0.20f, 0.36f),
                ground            = new Color(0.05f, 0.08f, 0.12f),
                sunsetGlow        = new Color(0.16f, 0.30f, 0.52f),
                sunsetStrength    = 0.12f,
                sunColor          = new Color(0.25f, 0.30f, 0.40f),
                cloudLit          = new Color(0.32f, 0.44f, 0.64f),
                cloudMid          = new Color(0.18f, 0.26f, 0.42f),
                cloudShadow       = new Color(0.09f, 0.13f, 0.24f),
                dirLightColor     = new Color(0.52f, 0.68f, 0.95f),
                dirLightIntensity = 0.38f,
                ambientSky        = new Color(0.16f, 0.24f, 0.40f),
                ambientEquator    = new Color(0.12f, 0.18f, 0.28f),
                ambientGround     = new Color(0.07f, 0.09f, 0.14f),
                fogColor          = new Color(0.09f, 0.15f, 0.27f),
                starIntensity     = 1.15f
            }
        };

        private void OnEnable()
        {
            EnsureReferences();
#if UNITY_EDITOR
            _lastEditorTime = UnityEditor.EditorApplication.timeSinceStartup;
            UnityEditor.EditorApplication.update -= OnEditorUpdate;
            UnityEditor.EditorApplication.update += OnEditorUpdate;
#endif
            UpdateSkyAndLighting(0f);
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update -= OnEditorUpdate;
#endif
        }

#if UNITY_EDITOR
        private void OnEditorUpdate()
        {
            if (Application.isPlaying) return;
            if (!animateCloudsInEditor) return;

            double now = UnityEditor.EditorApplication.timeSinceStartup;
            float dt = Mathf.Clamp((float)(now - _lastEditorTime), 0f, 0.1f);
            _lastEditorTime = now;

            if (dt > 0.0001f)
            {
                StepWind(dt);
                ApplyWindToMaterial();
                UnityEditor.SceneView.RepaintAll();
            }
        }
#endif

        private void OnValidate()
        {
            EnsureReferences();
            UpdateSkyAndLighting(0f);
        }

        private void Update()
        {
            float dt = Application.isPlaying ? Time.deltaTime : 0f;

            if (Application.isPlaying && autoAdvance && dayDurationInMinutes > 0.05f)
            {
                float hoursPerSecond = 24f / (dayDurationInMinutes * 60f);
                timeOfDay += dt * hoursPerSecond;

                if (stopAtNightfall && timeOfDay >= 22.0f)
                {
                    timeOfDay = 22.0f;
                }
                else if (timeOfDay >= 24f)
                {
                    timeOfDay -= 24f;
                }
            }

            UpdateSkyAndLighting(dt);
        }

        private void EnsureReferences()
        {
            if (skyboxMaterial == null)
            {
                skyboxMaterial = RenderSettings.skybox;
            }

            if (directionalLight == null)
            {
                if (RenderSettings.sun != null)
                {
                    directionalLight = RenderSettings.sun;
                }
                else
                {
                    var dlObj = GameObject.Find("Directional Light");
                    if (dlObj != null)
                        directionalLight = dlObj.GetComponent<Light>();
                }
            }
        }

        private void StepWind(float dt)
        {
            float rad = windDirectionDegrees * Mathf.Deg2Rad;
            Vector2 dirMain = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            Vector2 dirCirrus = new Vector2(Mathf.Cos(rad + 0.35f), Mathf.Sin(rad + 0.35f));

            _cloudWindOffset.x = Mathf.Repeat(_cloudWindOffset.x + dirMain.x * dt * 0.028f * cloudWindSpeed, 100f);
            _cloudWindOffset.y = Mathf.Repeat(_cloudWindOffset.y + dirMain.y * dt * 0.028f * cloudWindSpeed, 100f);
            _cloudWindOffset.z = Mathf.Repeat(_cloudWindOffset.z + dirCirrus.x * dt * 0.015f * cloudWindSpeed, 100f);
            _cloudWindOffset.w = Mathf.Repeat(_cloudWindOffset.w + dirCirrus.y * dt * 0.015f * cloudWindSpeed, 100f);
        }

        private void ApplyWindToMaterial()
        {
            if (skyboxMaterial != null)
            {
                skyboxMaterial.SetVector(CloudWindOffsetId, _cloudWindOffset);
                skyboxMaterial.SetFloat(CloudSpeedId, cloudWindSpeed);
            }
        }

        public void UpdateSkyAndLighting(float dt)
        {
            if (dt > 0f)
            {
                StepWind(dt);
            }

            int area = Application.isPlaying ? (Core.PlayerStatsAndSaveSystem.Instance?.campaign.area ?? 1) : 1;
            float daylight = .5f - .5f * Mathf.Cos(timeOfDay * Mathf.PI / 12f);
            float hour = area == 2 ? Mathf.Lerp(20, 17, daylight) :
                area == 3 ? Mathf.Lerp(21, 18.6f, daylight) : timeOfDay;
            SkyKeyframe current = EvaluateKeyframe(hour);
            if (area > 1)
            {
                Color haze = area == 2 ? new Color(.21f,.43f,.46f) : new Color(.39f,.33f,.53f);
                current.fogColor = Color.Lerp(current.fogColor, haze, .76f);
                current.midSky = Color.Lerp(current.midSky, haze, .42f);
                current.horizon = Color.Lerp(current.horizon, current.fogColor, .76f);
                current.ambientSky = Color.Lerp(current.ambientSky, new Color(.48f,.54f,.65f), .52f);
                current.dirLightIntensity = Mathf.Max(.63f, current.dirLightIntensity);
            }

            // Calcular dirección del Sol y de la Luna según la hora (6:00 sale el sol, 13:00 cenit, 19:00 se oculta)
            float sunCycleAngle = ((hour - 6.0f) / 24.0f) * 360.0f;
            Quaternion sunRot = Quaternion.Euler(sunCycleAngle, 152f, 0f);
            Vector3 sunDir = -(sunRot * Vector3.forward);
            Vector3 moonDir = -sunDir;

            if (skyboxMaterial != null)
            {
                if (RenderSettings.skybox != skyboxMaterial)
                    RenderSettings.skybox = skyboxMaterial;

                skyboxMaterial.SetColor(ZenithColorId, current.zenith);
                skyboxMaterial.SetColor(MidSkyColorId, current.midSky);
                skyboxMaterial.SetColor(HorizonColorId, current.horizon);
                skyboxMaterial.SetColor(GroundColorId, current.ground);
                skyboxMaterial.SetColor(SunsetGlowColorId, current.sunsetGlow);
                skyboxMaterial.SetFloat(SunsetGlowStrengthId, current.sunsetStrength);

                skyboxMaterial.SetVector(SunDirId, new Vector4(sunDir.x, sunDir.y, sunDir.z, 0f));
                skyboxMaterial.SetColor(SunColorId, current.sunColor);
                skyboxMaterial.SetFloat(SunSizeId, 0.048f);

                skyboxMaterial.SetVector(MoonDirId, new Vector4(moonDir.x, moonDir.y, moonDir.z, 0f));
                skyboxMaterial.SetColor(MoonColorId, new Color(0.80f, 0.90f, 1.00f, 1f));
                skyboxMaterial.SetFloat(MoonSizeId, 0.038f);
                skyboxMaterial.SetFloat(StarIntensityId, current.starIntensity);

                skyboxMaterial.SetColor(CloudLitColorId, current.cloudLit);
                skyboxMaterial.SetColor(CloudMidColorId, current.cloudMid);
                skyboxMaterial.SetColor(CloudShadowColorId, current.cloudShadow);
                skyboxMaterial.SetFloat(CloudCoverageId, cloudCoverage);
                skyboxMaterial.SetFloat(CloudSoftnessId, cloudSoftness);
                skyboxMaterial.SetFloat(CloudScaleId, cloudScale);
                skyboxMaterial.SetFloat(CloudPixelStepsId, cloudPixelSteps);
                ApplyWindToMaterial();
            }

            if (directionalLight != null)
            {
                // Durante el día (05:45 a 19:15) la luz direccional sigue al Sol; de noche sigue a la Luna
                bool isDaylight = timeOfDay >= 5.75f && timeOfDay <= 19.25f;
                Vector3 activeLightDir = isDaylight ? sunDir : moonDir;

                // Evitar ángulos rasantes extremos bajo el horizonte para mantener sombras limpias
                if (activeLightDir.y < 0.12f)
                {
                    activeLightDir.y = 0.12f;
                    activeLightDir.Normalize();
                }

                directionalLight.transform.rotation = Quaternion.LookRotation(-activeLightDir, Vector3.up);
                directionalLight.color = current.dirLightColor;
                directionalLight.intensity = current.dirLightIntensity;
            }

            if (syncAmbientAndFog)
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = current.ambientSky;
                RenderSettings.ambientEquatorColor = current.ambientEquator;
                RenderSettings.ambientGroundColor = current.ambientGround;

                RenderSettings.fog = true;
                RenderSettings.fogColor = current.fogColor;
                if (Application.isPlaying)
                    RenderSettings.fogDensity = area == 2 ? .010f : area == 3 ? .0040f : .0014f;
            }
        }

        private static SkyKeyframe EvaluateKeyframe(float hour)
        {
            float h = Mathf.Repeat(hour, 24f);
            int count = Keyframes.Length;

            int idxA = count - 1;
            int idxB = 0;

            for (int i = 0; i < count; i++)
            {
                if (h >= Keyframes[i].hour)
                {
                    idxA = i;
                    idxB = (i + 1) % count;
                }
            }

            SkyKeyframe a = Keyframes[idxA];
            SkyKeyframe b = Keyframes[idxB];

            float span = b.hour - a.hour;
            if (span <= 0f) span += 24f;

            float elapsed = h - a.hour;
            if (elapsed < 0f) elapsed += 24f;

            float t = span > 0.0001f ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / span)) : 0f;

            return new SkyKeyframe
            {
                hour              = h,
                zenith            = Color.Lerp(a.zenith, b.zenith, t),
                midSky            = Color.Lerp(a.midSky, b.midSky, t),
                horizon           = Color.Lerp(a.horizon, b.horizon, t),
                ground            = Color.Lerp(a.ground, b.ground, t),
                sunsetGlow        = Color.Lerp(a.sunsetGlow, b.sunsetGlow, t),
                sunsetStrength    = Mathf.Lerp(a.sunsetStrength, b.sunsetStrength, t),
                sunColor          = Color.Lerp(a.sunColor, b.sunColor, t),
                cloudLit          = Color.Lerp(a.cloudLit, b.cloudLit, t),
                cloudMid          = Color.Lerp(a.cloudMid, b.cloudMid, t),
                cloudShadow       = Color.Lerp(a.cloudShadow, b.cloudShadow, t),
                dirLightColor     = Color.Lerp(a.dirLightColor, b.dirLightColor, t),
                dirLightIntensity = Mathf.Lerp(a.dirLightIntensity, b.dirLightIntensity, t),
                ambientSky        = Color.Lerp(a.ambientSky, b.ambientSky, t),
                ambientEquator    = Color.Lerp(a.ambientEquator, b.ambientEquator, t),
                ambientGround     = Color.Lerp(a.ambientGround, b.ambientGround, t),
                fogColor          = Color.Lerp(a.fogColor, b.fogColor, t),
                starIntensity     = Mathf.Lerp(a.starIntensity, b.starIntensity, t)
            };
        }
    }
}
