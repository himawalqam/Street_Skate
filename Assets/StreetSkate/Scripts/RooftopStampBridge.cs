using System.Collections.Generic;
using UnityEngine;
using static StreetSkate.RooftopMechanismEffects;
using static StreetSkate.RooftopStampTiming;

namespace StreetSkate
{
    public sealed class RooftopStampBridge : RooftopMechanism
    {
        [SerializeField] private Vector2 entry;
        [SerializeField] private Vector2 exit;
        [SerializeField] private Vector2 landing;
        [SerializeField] private float holdSeconds = 1.75f;
        [SerializeField] private bool needsExitJump;
        [SerializeField] private Sprite panelSkin;
        [SerializeField] private SpriteRenderer station;
        [SerializeField] private SpriteRenderer target;
        [SerializeField] private EdgeCollider2D deck;

        private const float FromLip = -2.2f;
        private const float PastLip = 2.7f;
        private const float MinSpeed = 2f;
        private static readonly Color Ink = new Color32(255, 79, 141, 255);
        private static readonly Color IdleTarget = new Color32(255, 255, 255, 208);
        private readonly SpriteRenderer[] panels = new SpriteRenderer[PanelCount];
        private readonly List<Vector2> points = new List<Vector2>(2);
        private RooftopStampTiming timing;
        private float age;
        private int first;
        private int opened;
        private bool stamped;
        private bool usedDeck;
        private bool cleared;

        protected override SpriteRenderer EffectAnchor => target;
        internal event System.Action<RooftopStampBridge> Cleared;
        internal Vector2 LandingPosition => transform.TransformPoint(landing);
        internal Vector2 StampPosition => target.transform.position;
        internal Vector2 TutorialTakeoff => transform.TransformPoint(entry);
        internal bool CanTeachStamp => Rider.CanAirStamp && InStampWindow(Rider.TrackPosition, Rider.HorizontalSpeed);

        public override void ResetCycle()
        {
            if (panels[0] == null) BuildPanels();

            stamped = false;
            usedDeck = false;
            cleared = false;
            age = 0f;
            first = 0;
            opened = 0;
            deck.enabled = false;
            station.color = Color.white;
            target.color = IdleTarget;
            foreach (SpriteRenderer panel in panels) panel.enabled = false;
        }

        internal bool TryStamp()
        {
            if (!Rider.CanAirStamp || !InStampWindow(Rider.TrackPosition, Rider.HorizontalSpeed)) return false;

            stamped = true;
            Rider.PressBoardForStamp();
            station.color = new Color32(255, 170, 216, 255);
            target.color = Ink;
            DrawPanels();
            return true;
        }

        private bool InStampWindow(Vector2 position, float speed)
        {
            if (stamped || speed < MinSpeed) return false;

            Vector2 board = transform.InverseTransformPoint(position);
            if (board.x < FromLip || board.x > PastLip || board.y > 4.5f) return false;

            float along = Mathf.InverseLerp(entry.x, exit.x, board.x);
            return board.y >= Mathf.Lerp(entry.y, exit.y, along) + 0.25f;
        }

        internal string Hint(Vector2 position)
        {
            Vector2 local = transform.InverseTransformPoint(position);
            if (local.x < -14f || local.x > landing.x - 0.25f || local.y < -5f || local.y > 5f || cleared)
                return null;

            if (stamped)
            {
                if (first == PanelCount) return null;

                if (local.x > exit.x - 3.8f && needsExitJump) return "板尾短跳 · 接右侧屋顶";
                return first > 0 ? "滑道正在卷起 · 向前推蹬" : "街贴滑道 · 落上粉色板面";
            }

            if (Rider.CanAirStamp && InStampWindow(position, Rider.HorizontalSpeed))
                return "现在再按跳跃键 · 盖印铺路";
            return local.x <= PastLip ? "短跳离地 · 脚印亮起再按跳跃" : null;
        }

        protected override void Step(float step)
        {
            if (!stamped)
            {
                if (Mathf.Abs(Rider.TrackPosition.x - transform.position.x) < 22f)
                    target.color = Rider.CanAirStamp && InStampWindow(Rider.TrackPosition, Rider.HorizontalSpeed)
                        ? Color.white : IdleTarget;
                return;
            }

            usedDeck |= Rider.SupportedDeck == deck;
            Vector2 position = Rider.TrackPosition;
            Vector2 end = LandingPosition;
            if (!cleared && usedDeck && Rider.IsOnDeck && position.x >= end.x - 0.22f &&
                position.x <= end.x + 14f && position.y >= end.y - 0.32f)
            {
                cleared = true;
                Cleared?.Invoke(this);
            }

            if (age >= holdSeconds + 0.75f) return;

            age += step;
            int nextFirst = timing.Start(age);
            int nextOpened = timing.Opened(age);
            if (nextFirst != first || nextOpened != opened)
            {
                first = nextFirst;
                opened = nextOpened;
                deck.enabled = first < opened;
                if (deck.enabled)
                {
                    points.Clear();
                    points.Add(Point(first));
                    points.Add(Point(opened));
                    deck.SetPoints(points);
                }
            }
            DrawPanels();
        }

        private Vector2 Point(int panel) => Vector2.Lerp(entry, exit, panel / (float)PanelCount);

        private void BuildPanels()
        {
            timing = new RooftopStampTiming(holdSeconds);
            for (int i = 0; i < panels.Length; i++)
            {
                var panel = new GameObject("Folding street sticker").AddComponent<SpriteRenderer>();
                panel.transform.SetParent(transform, false);
                panel.sprite = panelSkin;
                panel.sharedMaterial = station.sharedMaterial;
                panel.sortingOrder = 12;
                panels[i] = panel;
            }
        }

        private void DrawPanels()
        {
            for (int i = 0; i < panels.Length; i++)
            {
                float unfold = timing.Unfold(i, age);
                bool closing = i < first;
                float visible = closing ? 1f + unfold : unfold;
                SpriteRenderer panel = panels[i];
                panel.enabled = visible > 0.01f;
                if (!panel.enabled) continue;

                Vector2 hinge = Point(i);
                Vector2 span = Point(i + 1) - hinge;
                float angle = Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg - (1f - visible) * 71f;
                Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
                const float height = 0.31f;
                panel.transform.localRotation = rotation;
                panel.transform.localPosition = (Vector3)hinge + rotation *
                    new Vector3(span.magnitude * 0.5f, -height * 0.46f);
                panel.transform.localScale = new Vector3((span.magnitude + 0.025f) / panelSkin.bounds.size.x,
                    height / panelSkin.bounds.size.y, 1f);
                bool aboutToFold = i == first && age >= holdSeconds - 0.32f;
                Color tint = aboutToFold ? Color.Lerp(Color.white, Ink, Mathf.PingPong(age * 10f, 1f)) : Color.white;
                panel.color = Opacity(tint, closing ? visible : Mathf.Lerp(0.45f, 1f, visible));
            }
        }

        private protected override void DrawEffects(RooftopMechanismEffects layer)
        {
            if (!stamped)
            {
                bool ready = Rider.CanAirStamp && InStampWindow(Rider.TrackPosition, Rider.HorizontalSpeed);
                if (ready)
                {
                    float pulse = Mathf.Repeat(EffectTime * 4f, 1f);
                    layer.Ring(StampPosition, Vector2.one * (0.72f + pulse * 0.42f),
                        0.065f, Opacity(Mint, 1f - pulse));
                }
                for (int i = 0; i < PanelCount; i++)
                {
                    Vector2 mid = transform.TransformPoint((Point(i) + Point(i + 1)) * 0.5f);
                    layer.Stroke(mid - Vector2.right * 0.22f, mid + Vector2.right * 0.22f,
                        0.055f, Opacity(Ink, ready ? 0.86f : 0.40f));
                }
                return;
            }

            if (age < 0.29f)
            {
                float travel = Mathf.Clamp01(age / 0.29f);
                Vector2 front = transform.TransformPoint(Vector2.Lerp(entry, exit, travel));
                layer.Stroke(StampPosition, front, 0.16f, 0.06f, Opacity(Ink, 1f - travel), Mint);
                layer.Ring(front, Vector2.one * 0.26f, 0.09f, Pale);
            }
            if (first < opened && (age >= holdSeconds - 0.32f || needsExitJump))
            {
                Vector2 tip = transform.TransformPoint(Point(opened));
                layer.Chevron(tip + Vector2.up * 0.5f, needsExitJump ? new Vector2(0.72f, 0.69f) : Vector2.right,
                    0.36f, 0.1f, needsExitJump ? Mint : Ink);
            }
        }
    }
}
