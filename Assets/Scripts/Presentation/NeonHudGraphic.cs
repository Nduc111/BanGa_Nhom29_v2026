using UnityEngine;
using UnityEngine.UI;

namespace CI.Presentation
{
    internal enum NeonHudShape { Panel, Choice, Victory, Defeat, PrimaryButton, SecondaryButton, Tab, LoadingBar }

    internal sealed class NeonHudGraphic : MaskableGraphic
    {
        private readonly Vector2[] _corners = new Vector2[6];
        private NeonHudShape _shape;
        private Color _face, _accent;
        private bool _selected, _playIcon;
        private float _brightness = 1f;
        private bool _focused, _disabled;
        private Vector2 _origin;
        private float _progress;

        internal void Configure(NeonHudShape shape, Color face, Color accent, bool selected = false, bool playIcon = false)
        {
            _shape = shape;
            _face = face;
            _accent = accent;
            _selected = selected;
            _playIcon = playIcon;
            SetVerticesDirty();
        }

        internal void SetButtonState(float brightness, bool focused, bool disabled)
        {
            _brightness = brightness;
            _focused = focused;
            _disabled = disabled;
            SetVerticesDirty();
        }

        internal void SetProgress(float progress)
        {
            _progress = Mathf.Clamp01(progress);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float width = rect.width, height = rect.height;
            if (width <= 0 || height <= 0) return;
            _origin = new Vector2(rect.xMin, rect.yMax);

            Color accent = _disabled ? Opacity(_accent, .34f) : _accent;
            Color fill = _brightness >= 1f
                ? Color.Lerp(_face, accent, (_brightness - 1f) * .65f)
                : Color.Lerp(ArcadeCanvas.HudFace, _face, _brightness);
            if (_disabled) fill = Color.Lerp(ArcadeCanvas.HudFace, _face, .33f);
            int count = SetCorners(width, height);
            Vector2 center = new Vector2(width * .5f, height * .5f);
            bool loading = _shape == NeonHudShape.LoadingBar;
            Color border = Opacity(accent, _focused ? .95f : _selected || loading ? .75f : .51f);
            for (int i = 0; i < count; i++)
            {
                Vector2 first = _corners[i], last = _corners[(i + 1) % count];
                Triangle(mesh, center, first, last, fill);
            }
            for (int i = 0; i < count; i++)
                Stroke(mesh, _corners[i], _corners[(i + 1) % count], _focused || loading ? 2.5f : 1.5f, border);

            if (loading) DrawLoadingBar(mesh, width, height, accent);
            else if (_shape >= NeonHudShape.PrimaryButton) DrawButton(mesh, width, height, accent);
            else DrawPanel(mesh, width, height, accent);
        }

        private int SetCorners(float width, float height)
        {
            float right = width - 2, bottom = height - 2;
            if (_shape == NeonHudShape.LoadingBar)
            {
                float inset = Mathf.Min(height * .37f, width * .25f);
                _corners[0] = new Vector2(inset, 2);
                _corners[1] = new Vector2(width - inset, 2);
                _corners[2] = new Vector2(right, height * .5f);
                _corners[3] = new Vector2(width - inset, bottom);
                _corners[4] = new Vector2(inset, bottom);
                _corners[5] = new Vector2(2, height * .5f);
                return 6;
            }
            float cut = Mathf.Min(height * .32f,
                _shape == NeonHudShape.Defeat ? 64 : _shape == NeonHudShape.PrimaryButton ? 36 : 26);
            _corners[0] = new Vector2(2, 2);
            _corners[1] = new Vector2(right, 2);
            _corners[2] = new Vector2(right, bottom);
            _corners[3] = new Vector2(2, bottom);
            if (_shape == NeonHudShape.Tab) return 4;
            if (_shape == NeonHudShape.PrimaryButton)
            {
                _corners[2].x -= cut;
                return 4;
            }
            if (_shape == NeonHudShape.Panel || _shape == NeonHudShape.Victory)
            {
                _corners[0].x += cut;
                _corners[4] = new Vector2(2, cut + 2);
                return 5;
            }
            _corners[1].x -= cut;
            _corners[4] = _corners[3];
            _corners[3] = _corners[2];
            _corners[2] = new Vector2(right, cut + 2);
            return 5;
        }

        private void DrawLoadingBar(VertexHelper mesh, float width, float height, Color accent)
        {
            if (_progress <= 0) return;
            float start = height * .26f, fillHeight = height * .55f;
            float top = (height - fillHeight) * .5f;
            float end = Mathf.Lerp(start, width - start, _progress);
            Block(mesh, start, top - 3, end - start, fillHeight + 6, Opacity(accent, .21f));
            Color baseColor = Color.Lerp(ArcadeCanvas.HudSurface, accent, .63f);
            int first = mesh.currentVertCount;
            Vertex(mesh, new Vector2(start, top), baseColor);
            Vertex(mesh, new Vector2(end, top), accent);
            Vertex(mesh, new Vector2(end, top + fillHeight), accent);
            Vertex(mesh, new Vector2(start, top + fillHeight), baseColor);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
            float tip = Mathf.Min(height * .12f, end - start);
            LightStrip(mesh, end - tip, top - 4, tip, fillHeight + 8, Color.Lerp(accent, Color.white, .74f));
        }

        private void DrawButton(VertexHelper mesh, float width, float height, Color accent)
        {
            if (_shape == NeonHudShape.Tab && _selected)
                LightStrip(mesh, 4, height - 8, width - 8, 5, accent);

            bool primary = _shape == NeonHudShape.PrimaryButton;
            float rail = _focused ? 12 : primary ? 10 : 4;
            if (primary || _focused)
                LightStrip(mesh, 4, 5, rail, height - 10, _focused ? Color.white : accent);
            else if (_shape != NeonHudShape.Tab)
                Block(mesh, 4, 7, rail, height - 14, Opacity(accent, .55f));

            if (_focused)
            {
                Block(mesh, 22, 5, Mathf.Min(48, width * .23f), 2, accent);
                Block(mesh, 22, height - 7, Mathf.Min(48, width * .23f), 2, accent);
            }
            if (_playIcon)
            {
                float x = width * .5f - 123, mid = height * .5f;
                Triangle(mesh, new Vector2(x, mid - 11), new Vector2(x + 19, mid), new Vector2(x, mid + 11), accent);
            }
        }

        private void DrawPanel(VertexHelper mesh, float width, float height, Color accent)
        {
            switch (_shape)
            {
                case NeonHudShape.Choice:
                    Color rail = _selected ? accent : ArcadeCanvas.HudViolet;
                    LightStrip(mesh, 3, 6, _selected ? 9 : 4, height - 12, Opacity(rail, _selected ? 1 : .53f));
                    break;
                case NeonHudShape.Victory:
                    LightStrip(mesh, 42, 4, width - 54, 7, accent);
                    Block(mesh, 45, 225, width - 90, 1, Opacity(accent, .48f));
                    break;
                case NeonHudShape.Defeat:
                    Block(mesh, 12, 35, width - 78, 118, Color.Lerp(_face, accent, .19f));
                    LightStrip(mesh, width - 14, 77, 9, height - 93, accent);
                    Block(mesh, 45, 225, width - 90, 1, Opacity(accent, .42f));
                    break;
                default:
                    float cap = Mathf.Min(180, width * .29f);
                    LightStrip(mesh, width - cap - 6, 4, cap, 4, accent);
                    Block(mesh, 5, height - 6, Mathf.Min(50, width * .12f), 2, Opacity(accent, .55f));
                    break;
            }
        }

        private void LightStrip(VertexHelper mesh, float x, float y, float w, float h, Color tint)
        {
            Block(mesh, x - 2, y - 2, w + 4, h + 4, Opacity(tint, .17f));
            Block(mesh, x, y, w, h, tint);
        }

        private void Block(VertexHelper mesh, float x, float y, float w, float h, Color tint)
        {
            Quad(mesh, new Vector2(x, y), new Vector2(x + w, y),
                new Vector2(x + w, y + h), new Vector2(x, y + h), tint);
        }

        private void Stroke(VertexHelper mesh, Vector2 start, Vector2 end, float width, Color tint)
        {
            Vector2 delta = end - start;
            Vector2 offset = new Vector2(-delta.y, delta.x).normalized * (width * .5f);
            Quad(mesh, start + offset, end + offset, end - offset, start - offset, tint);
        }

        private void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color tint)
        {
            int first = mesh.currentVertCount;
            Vertex(mesh, a, tint);
            Vertex(mesh, b, tint);
            Vertex(mesh, c, tint);
            mesh.AddTriangle(first, first + 1, first + 2);
        }

        private void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int first = mesh.currentVertCount;
            Vertex(mesh, a, tint);
            Vertex(mesh, b, tint);
            Vertex(mesh, c, tint);
            Vertex(mesh, d, tint);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        private void Vertex(VertexHelper mesh, Vector2 point, Color tint) =>
            mesh.AddVert(new Vector3(_origin.x + point.x, _origin.y - point.y), tint, Vector2.zero);

        internal static Color Opacity(Color tint, float alpha) => new Color(tint.r, tint.g, tint.b, tint.a * alpha);
    }

    internal sealed class NeonHudButton : Button
    {
        private NeonHudGraphic _surface;
        private Text _label;
        private Color _labelColor;

        internal void Configure(NeonHudGraphic surface, Text label, Color labelColor)
        {
            _surface = surface;
            _label = label;
            _labelColor = labelColor;
            transition = Transition.None;
            targetGraphic = surface;
            DoStateTransition(currentSelectionState, true);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (_surface == null) return;
            float brightness = state == SelectionState.Highlighted ? 1.2f : state == SelectionState.Pressed ? .75f : 1f;
            bool disabled = state == SelectionState.Disabled;
            _surface.SetButtonState(brightness, state == SelectionState.Selected, disabled);
            _label.color = disabled ? ArcadeCanvas.HudMuted : _labelColor;
        }
    }
}
