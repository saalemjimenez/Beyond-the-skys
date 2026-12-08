using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using BeyondTheSky.Visuals;

namespace BeyondTheSky.EditorTools
{
    public static class DynamicSkySetup
    {
        private const string MatPath = "Assets/_BeyondTheSky/Materials/M_DynamicDayNightSky.mat";

        [MenuItem("Beyond the Sky/5. Configurar Cielo Dinámico y Nubes en Movimiento")]
        public static void SetupDynamicSkyInScene()
        {
            Shader skyShader = Shader.Find("BeyondTheSky/DynamicCloudSky");
            if (skyShader == null)
            {
                AssetDatabase.ImportAsset("Assets/_BeyondTheSky/Shaders/BTS_DynamicCloudSky.shader", ImportAssetOptions.ForceUpdate);
                skyShader = Shader.Find("BeyondTheSky/DynamicCloudSky");
            }

            if (skyShader == null)
            {
                Debug.LogError("[DynamicSkySetup] No se encontró el shader BeyondTheSky/DynamicCloudSky.");
                return;
            }

            if (!AssetDatabase.IsValidFolder("Assets/_BeyondTheSky/Materials"))
            {
                AssetDatabase.CreateFolder("Assets/_BeyondTheSky", "Materials");
            }

            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (skyMat == null)
            {
                skyMat = new Material(skyShader);
                skyMat.name = "M_DynamicDayNightSky";
                AssetDatabase.CreateAsset(skyMat, MatPath);
            }
            else
            {
                skyMat.shader = skyShader;
            }

            EditorUtility.SetDirty(skyMat);
            RenderSettings.skybox = skyMat;

            Light dirLight = RenderSettings.sun;
            if (dirLight == null)
            {
                GameObject dlObj = GameObject.Find("Directional Light");
                if (dlObj != null)
                    dirLight = dlObj.GetComponent<Light>();
            }

            if (dirLight != null)
            {
                RenderSettings.sun = dirLight;
            }

            DynamicDayNightCycle controller = Object.FindAnyObjectByType<DynamicDayNightCycle>();
            if (controller == null)
            {
                GameObject skyGo = GameObject.Find("CieloDinamico_CicloDiaNoche");
                if (skyGo == null)
                {
                    skyGo = new GameObject("CieloDinamico_CicloDiaNoche");
                }
                controller = skyGo.GetComponent<DynamicDayNightCycle>();
                if (controller == null)
                {
                    controller = skyGo.AddComponent<DynamicDayNightCycle>();
                }
            }

            controller.skyboxMaterial = skyMat;
            controller.directionalLight = dirLight;
            controller.cloudWindSpeed = 0.35f;
            controller.cloudPixelSteps = 240f;
            controller.cloudScale = 1.25f;
            controller.cloudCoverage = 0.52f;
            controller.cloudSoftness = 0.10f;
            controller.UpdateSkyAndLighting(0f);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            SceneView.RepaintAll();

            Selection.activeGameObject = controller.gameObject;
            Debug.Log("[Beyond the Sky] Cielo Dinámico restaurado a la primera versión estilo Voxel / Pixel-Art.");
        }
    }

    [CustomEditor(typeof(DynamicDayNightCycle))]
    public class DynamicDayNightCycleEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DynamicDayNightCycle cycle = (DynamicDayNightCycle)target;

            // Caja destacada arriba del todo para controlar la velocidad fácilmente
            EditorGUILayout.BeginVertical("helpBox");
            EditorGUILayout.LabelField("CONTROL DE VELOCIDAD (NUBES Y CICLO DEL DÍA)", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            float newWindSpeed = EditorGUILayout.Slider("Velocidad de Nubes", cycle.cloudWindSpeed, 0f, 3f);
            float newDayMinutes = EditorGUILayout.Slider("Duración Día (Minutos)", cycle.dayDurationInMinutes, 0.5f, 30f);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(cycle, "Ajustar Velocidad de Cielo y Nubes");
                cycle.cloudWindSpeed = newWindSpeed;
                cycle.dayDurationInMinutes = newDayMinutes;
                cycle.UpdateSkyAndLighting(0f);
                EditorUtility.SetDirty(cycle);
                SceneView.RepaintAll();
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Quietas (0)"))
                SetCloudSpeed(cycle, 0f);
            if (GUILayout.Button("Lento (0.15)"))
                SetCloudSpeed(cycle, 0.15f);
            if (GUILayout.Button("Normal (0.35)"))
                SetCloudSpeed(cycle, 0.35f);
            if (GUILayout.Button("Rápido (1.0)"))
                SetCloudSpeed(cycle, 1.0f);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(6);

            // Botones rápidos de hora del día
            EditorGUILayout.BeginVertical("helpBox");
            EditorGUILayout.LabelField("Vista Previa Rápida (Hora del Día)", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Amanecer (6:45)"))
                SetHour(cycle, 6.75f);
            if (GUILayout.Button("Mañana (9:30)"))
                SetHour(cycle, 9.5f);
            if (GUILayout.Button("Mediodía (13:00)"))
                SetHour(cycle, 13.0f);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Atardecer (18:15)"))
                SetHour(cycle, 18.25f);
            if (GUILayout.Button("Crepúsculo (19:40)"))
                SetHour(cycle, 19.65f);
            if (GUILayout.Button("Noche (23:00)"))
                SetHour(cycle, 23.0f);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(6);
            DrawDefaultInspector();
        }

        private static void SetCloudSpeed(DynamicDayNightCycle cycle, float speed)
        {
            Undo.RecordObject(cycle, "Cambiar Velocidad de Nubes");
            cycle.cloudWindSpeed = speed;
            cycle.UpdateSkyAndLighting(0f);
            EditorUtility.SetDirty(cycle);
            SceneView.RepaintAll();
        }

        private static void SetHour(DynamicDayNightCycle cycle, float hour)
        {
            Undo.RecordObject(cycle, "Cambiar Hora del Cielo Dinámico");
            cycle.timeOfDay = hour;
            cycle.UpdateSkyAndLighting(0f);
            EditorUtility.SetDirty(cycle);
            SceneView.RepaintAll();
        }
    }
}
