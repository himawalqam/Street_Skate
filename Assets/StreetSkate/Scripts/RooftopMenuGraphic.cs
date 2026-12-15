using UnityEngine;
using UnityEngine.UI;

namespace StreetSkate
{
    // 共用按钮的白色贴图绘制斜切边、图标和投影，无需额外图集。
    [RequireComponent(typeof(Image))]
    public sealed class RooftopMenuGraphic : BaseMeshEffect
    {
        private enum Symbol { Play, Levels, Board, Settings, Guide }

        internal void UseGuideSymbol()
        {
            symbol = Symbol.Guide;
            graphic.SetVerticesDirty();
        }

        [SerializeField] private Symbol symbol;

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;

            mesh.Clear();
            Rect rect = graphic.rectTransform.rect;
            bool primary = symbol == Symbol.Play;
            Color32 ink = new Color32(5, 20, 41, 255);
            Color32 mint = new Color32(78, 223, 213, 255);
            Color32 accent = primary ? ink : mint;
            float slant = rect.height * 0.16f;
            Vector2 bottom = new Vector2(rect.xMin, rect.yMin);
            Vector2 top = bottom + new Vector2(slant, rect.height);
            Vector2 span = Vector2.right * (rect.width - slant);
            Vector2 shadow = new Vector2(5f, -7f);
            Color32 rim = primary ? new Color32(168, 51, 24, 255) : new Color32(9, 44, 64, 255);
            Quad(mesh, bottom + shadow, top + shadow, top + span + shadow, bottom + span + shadow, rim);
            Quad(mesh, bottom, top, top + span, bottom + span, graphic.color);

            Vector2 icon = new Vector2(rect.xMin + 74f, rect.center.y);
            if (primary)
            {
                Vector2 tip = icon + Vector2.right * 26f;
                Quad(mesh, icon + new Vector2(-14f, -27f), icon + new Vector2(-14f, 27f), tip, tip, ink);
                Vector2 badge = new Vector2(rect.xMax - 103f, rect.center.y);
                Stroke(mesh, badge - Vector2.right * 70f, badge + Vector2.right * 70f, 58f, ink);
                return;
            }

            DrawSymbol(mesh, icon, accent);
            Vector2 arrow = new Vector2(rect.xMax - 50f, rect.center.y);
            Stroke(mesh, arrow + new Vector2(-12f, 13f), arrow, 6f, accent);
            Stroke(mesh, arrow, arrow + new Vector2(-12f, -13f), 6f, accent);
        }

        private void DrawSymbol(VertexHelper mesh, Vector2 center, Color32 color)
        {
            switch (symbol)
            {
                case Symbol.Levels:
                    for (int i = 0; i < 4; i++)
                    {
                        Vector2 tile = center + new Vector2(i % 2 == 0 ? -12f : 12f, i < 2 ? -12f : 12f);
                        Stroke(mesh, tile - Vector2.right * 9f, tile + Vector2.right * 9f, 18f, color);
                    }
                    break;
                case Symbol.Board:
                    Vector2 along = new Vector2(23f, 10f);
                    Stroke(mesh, center - along, center + along, 8f, color);
                    Stroke(mesh, center - along, center + new Vector2(-29f, -6f), 8f, color);
                    Stroke(mesh, center + along, center + new Vector2(25f, 17f), 8f, color);
                    Stroke(mesh, center + new Vector2(-15f, -17f), center + new Vector2(-6f, -13f), 10f, color);
                    Stroke(mesh, center + new Vector2(14f, -4f), center + new Vector2(23f, 0f), 10f, color);
                    break;
                case Symbol.Guide:
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector2 spine = center + Vector2.right * (side * 2);
                        Vector2 edge = center + new Vector2(side * 23, 6);
                        Vector2 height = Vector2.up * 16;
                        Quad(mesh, spine - height, spine + height, edge + height, edge - height, color);
                    }
                    break;
                case Symbol.Settings:
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector2 line = center + Vector2.up * (i * 16f);
                        Vector2 knob = line + Vector2.right * (i == 0 ? 10f : -10f);
                        Stroke(mesh, line - Vector2.right * 23f, line + Vector2.right * 23f, 5f, color);
                        Stroke(mesh, knob - Vector2.right * 6f, knob + Vector2.right * 6f, 12f, color);
                    }
                    break;
            }
        }

        private static void Stroke(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color32 color)
        {
            Vector2 offset = Vector2.Perpendicular((b - a).normalized) * (width * 0.5f);
            Quad(mesh, a - offset, a + offset, b + offset, b - offset, color);
        }

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero);
            mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero);
            mesh.AddVert(d, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
