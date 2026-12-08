using BeyondTheSky.World;
using UnityEditor;
using UnityEngine;

internal static class CampaignSceneViews
{
    [MenuItem("Beyond the Sky/Editar nivel/1 · Aldea")]
    static void Village() => Focus(1);

    [MenuItem("Beyond the Sky/Editar nivel/2 · Bosque Fragmentado")]
    static void Forest() => Focus(2);

    [MenuItem("Beyond the Sky/Editar nivel/3 · Ciudad Vacía")]
    static void City() => Focus(3);

    static void Focus(int number)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var route = Object.FindFirstObjectByType<PraderasRoute>(FindObjectsInactive.Include);
        if (!route || !route.forest || !route.city || !route.villager)
        {
            EditorUtility.DisplayDialog("Editar nivel", "Abre SampleScene para editar la campaña.", "Aceptar");
            return;
        }

        foreach (var area in new[] { route.forest, route.city })
        {
            var root = area.gameObject;
            bool visible = area.number == number;
            if (root.activeSelf == visible) continue;
            Undo.RecordObject(root, "Mostrar nivel");
            root.SetActive(visible);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        }

        var view = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
        view.in2DMode = false;
        var zone = number == 2 ? route.forest : route.city;
        var center = number == 1 ? route.villager.position + new Vector3(9, 2, 0)
                                 : zone.entry.position + new Vector3(0, 3, 85);
        Selection.activeGameObject = null;
        EditorGUIUtility.PingObject(number == 1 ? route.villager.gameObject : zone.gameObject);
        view.orthographic = false;
        view.LookAtDirect(center, Quaternion.Euler(number == 1 ? 17 : 48, number == 1 ? 180 : 0, 0),
            number == 1 ? 9f : 92f);
        view.Repaint();
    }
}
