using UnityEngine;

namespace BeyondTheSky.UI
{
    /// <summary>
    /// Ventana flotante 3D diegética que aparece frente al protagonista dentro del mundo
    /// (GDD Secciones 2, 5, 7 y 16: el protagonista ve las ventanas del sistema dentro del universo narrativo).
    /// </summary>
    public class DiegeticWindow3D : MonoBehaviour
    {
        public string title = "SISTEMA // REGISTRO ANÓMALO";
        public string body  = "Resistencia +1";
        public Color accentColor = BronzeUITheme.Gold;
        public float lifetime = 5.5f;

        private float _timer;
        private Vector3 _baseLocalPos;
        private Transform _camTransform;
        private Material _panelMat;
        private Material _borderMat;

        public static void SpawnInFrontOfPlayer(Transform player, string title, string message, Color accent, float duration = 5.5f)
        {
            if (player == null) return;

            var root = new GameObject("VentanaDiegetica3D_" + title);
            Vector3 forward = player.forward;
            if (Camera.main != null)
            {
                Vector3 camFwd = Camera.main.transform.forward;
                camFwd.y = 0f;
                if (camFwd.sqrMagnitude > 0.01f)
                    forward = camFwd.normalized;
            }

            root.transform.position = player.position + Vector3.up * 1.55f + forward * 1.45f;
            var comp = root.AddComponent<DiegeticWindow3D>();
            comp.title = title;
            comp.body = message;
            comp.accentColor = accent;
            comp.lifetime = duration;
            comp.BuildVisualPanel();

            // También notificar al HUD 2D para garantizar legibilidad perfecta en PC y Android (GDD Sección 16)
            if (BeyondTheSkyHUD.Instance != null)
            {
                BeyondTheSkyHUD.Instance.ShowDiegeticBanner(title, message, accent, duration);
            }
        }

        public void BuildVisualPanel()
        {
            _baseLocalPos = transform.position;
            _camTransform = Camera.main != null ? Camera.main.transform : null;

            Shader litShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (litShader == null) litShader = Shader.Find("Sprites/Default");

            _panelMat = new Material(litShader);
            _panelMat.color = BronzeUITheme.Panel;

            Color accent = BronzeUITheme.AlertAccent(accentColor);
            _borderMat = new Material(litShader);
            _borderMat.color = accent;

            // Marco de bronce con relieve frente al personaje.
            CreateQuadPart("PanelFondo", Vector3.zero, new Vector3(1.25f, 0.52f, 0.02f), _panelMat);
            CreateQuadPart("BordeSuperior", new Vector3(0f, 0.25f, -0.005f), new Vector3(1.28f, 0.035f, 0.02f), _borderMat);
            CreateQuadPart("BordeInferior", new Vector3(0f, -0.25f, -0.005f), new Vector3(1.28f, 0.025f, 0.02f), _borderMat);
            CreateQuadPart("BordeIzq", new Vector3(-0.625f, 0f, -0.005f), new Vector3(0.025f, 0.52f, 0.02f), _borderMat);
            CreateQuadPart("BordeDer", new Vector3(0.625f, 0f, -0.005f), new Vector3(0.025f, 0.52f, 0.02f), _borderMat);
            foreach (float x in new[] { -0.60f, 0.60f })
            {
                CreateQuadPart("RemateSuperior", new Vector3(x, 0.225f, -0.012f),
                    new Vector3(0.045f, 0.045f, 0.018f), _borderMat).localRotation = Quaternion.Euler(0f, 0f, 45f);
                CreateQuadPart("RemateInferior", new Vector3(x, -0.225f, -0.012f),
                    new Vector3(0.045f, 0.045f, 0.018f), _borderMat).localRotation = Quaternion.Euler(0f, 0f, 45f);
            }

            // Texto 3D nítido dentro del mundo
            var textGo = new GameObject("Texto3D_Sistema");
            textGo.transform.SetParent(transform, false);
            textGo.transform.localPosition = new Vector3(0f, 0.02f, -0.02f);
            textGo.transform.localScale = new Vector3(0.032f, 0.032f, 0.032f);

            var tm = textGo.AddComponent<TextMesh>();
            tm.text = $"{title}\n{body}";
            tm.characterSize = 1.0f;
            tm.fontSize = 36;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = BronzeUITheme.Ivory;

            // Luz diegética suave que ilumina el rostro del protagonista al aparecer la ventana
            var lightGo = new GameObject("LuzSistema");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0f, -0.2f);
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = accent;
            pt.intensity = 1.8f;
            pt.range = 2.8f;
            pt.shadows = LightShadows.None;
        }

        private Transform CreateQuadPart(string partName, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = partName;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        private void Update()
        {
            _timer += Time.deltaTime;

            // Flotación suave + efecto de apertura escalonada
            float popScale = Mathf.Clamp01(_timer * 5.0f);
            float fadeOut = Mathf.Clamp01((lifetime - _timer) * 2.5f);
            float scaleY = popScale * fadeOut;

            transform.localScale = new Vector3(popScale, Mathf.Max(0.01f, scaleY), 1f);
            transform.position = _baseLocalPos + Vector3.up * (Mathf.Sin(_timer * 2.8f) * 0.06f);

            if (_camTransform == null && Camera.main != null)
                _camTransform = Camera.main.transform;

            if (_camTransform != null)
            {
                Vector3 dir = transform.position - _camTransform.position;
                dir.y *= 0.35f;
                if (dir.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }

            if (_timer >= lifetime)
            {
                if (_panelMat != null) Destroy(_panelMat);
                if (_borderMat != null) Destroy(_borderMat);
                Destroy(gameObject);
            }
        }
    }
}
