using UnityEngine;

namespace BeyondTheSky.UI
{
    internal static class BronzeUITheme
    {
        // Paleta de PantallaInicio_BeyondTheSky.
        internal static readonly Color Panel = new Color32(18, 16, 17, 249);
        internal static readonly Color Inset = new Color32(24, 19, 18, 247);
        internal static readonly Color DarkBronze = new Color32(84, 59, 37, 255);
        internal static readonly Color Bronze = new Color32(157, 118, 72, 255);
        internal static readonly Color Gold = new Color32(216, 181, 116, 255);
        internal static readonly Color Ivory = new Color32(241, 226, 195, 255);
        internal static readonly Color Muted = new Color32(194, 170, 141, 255);
        internal static readonly Color Warning = new Color32(230, 116, 104, 255);
        internal static readonly Color Veil = new Color32(11, 10, 17, 101);

        internal static Color AlertAccent(Color original)
        {
            // El rojo sigue identificando peligro y el verde, mejoras o restauración.
            if (original.r > original.g * 1.35f && original.r > original.b * 1.2f)
                return Warning;
            if (original.g > original.r * 1.25f && original.g > original.b * 1.2f)
                return new Color32(183, 198, 141, 255);
            return Gold;
        }

        internal static void DrawRect(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        internal static void DrawBorderRect(Rect rect, Color color, float thickness)
        {
            DrawRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
            DrawRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            DrawRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
            DrawRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        internal static void DrawPanel(Rect rect, Color accent, bool compact = false)
        {
            float inset = compact ? 5f : 9f;
            float ornament = compact ? 4f : 7f;
            var inner = new Rect(rect.x + inset, rect.y + inset, rect.width - 2 * inset, rect.height - 2 * inset);

            DrawRect(new Rect(rect.x + 3f, rect.y + 5f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.45f));
            DrawRect(rect, Panel);
            DrawBorderRect(rect, DarkBronze, 2f);
            DrawRect(new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, 1f), Bronze);
            DrawBorderRect(inner, DarkBronze, 1f);

            DrawDiamond(new Vector2(inner.xMin, inner.yMin), ornament, accent, Panel);
            DrawDiamond(new Vector2(inner.xMax, inner.yMin), ornament, accent, Panel);
            DrawDiamond(new Vector2(inner.xMin, inner.yMax), ornament, accent, Panel);
            DrawDiamond(new Vector2(inner.xMax, inner.yMax), ornament, accent, Panel);
        }

        internal static void DrawDivider(Rect line, Color accent)
        {
            DrawRect(line, DarkBronze);
            DrawDiamond(line.center, 5f, accent, Panel);
        }

        private static void DrawDiamond(Vector2 center, float size, Color border, Color fill)
        {
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = previous * Matrix4x4.Translate(center) *
                Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 45f)) * Matrix4x4.Translate(-center);
            DrawRect(new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size), border);
            float inner = size - 2f;
            DrawRect(new Rect(center.x - inner * 0.5f, center.y - inner * 0.5f, inner, inner), fill);
            GUI.matrix = previous;
        }
    }
}
