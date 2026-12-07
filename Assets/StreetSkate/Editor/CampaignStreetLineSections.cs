using System;
using System.Collections.Generic;
using System.Linq;
using Cinemachine;
using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    public sealed class CampaignStreetLineSections
    {
        private const float Approach = 18f;
        private const float Island = 20f;
        private const float Exit = 14f;

        /// <summary>
        /// 计划里的 at 取该值时表示「不参与按绝对 X 找平屋面」：位置由路段结构
        /// 直接决定，只由 HookCrossing() 按顺序消费。取值必须远小于任何 cursor.x，
        /// 使 AddFlat 的区间判定永不成立。
        /// </summary>
        private const float SentinelSplice = -1.0e6f;
        private const string AnchorAsset = "Assets/StreetSkate/Resources/Rooftop District/Street Line Anchor.png";
        private static readonly Color32 Pink = new Color32(255, 118, 173, 255);
        private static readonly Color32 Mint = new Color32(145, 246, 203, 255);
        private static readonly Color32 Steel = new Color32(117, 138, 162, 255);

        private readonly struct Crossing
        {
            internal readonly Vector2 Span;
            internal readonly Vector2 Pivot;

            internal Crossing(float gap, float rise, float pivotX, float pivotY)
            {
                Span = new Vector2(gap, rise);
                Pivot = new Vector2(pivotX, pivotY);
            }
        }

        private static readonly Crossing Practice = new Crossing(20f, 0f, 9.6f, 7.35f);
        private static readonly Crossing Wide = new Crossing(24f, 0f, 10.5f, 8.3f);
        private static readonly Crossing Raised = new Crossing(25.5f, 0.5f, 11.5f, 9.3f);
        private static readonly Crossing Long = new Crossing(27f, -0.9f, 12.2f, 9.3f);
        private static readonly Crossing High = new Crossing(15.4f, 6.4f, 9.2f, 13f);
        private static readonly Crossing Taller = new Crossing(16.6f, 6.9f, 9.6f, 13.8f);
        private static readonly Crossing Tallest = new Crossing(18f, 7.3f, 10.4f, 14.5f);

        // 现有关卡均由路线顺序安排挂钩位置。
        private static readonly (float at, Crossing[] crossings)[][] Plans =
        {
            new[] { (SentinelSplice, new[] { Practice }) },
            Array.Empty<(float, Crossing[])>(), // 02 滑杆训练
            new[] { (SentinelSplice, new[] { Practice }) }, // 03 屋顶台阶
            new[] { (SentinelSplice, new[] { Practice }) }, // 04 清晨环线
            new[] { (SentinelSplice, new[] { Practice }) }, // 05 装卸码头
            new[] { (SentinelSplice, new[] { Practice }) }, // 06 起重机区
            new[] { (SentinelSplice, new[] { Practice }) }, // 07 脚手架
            new[] { (SentinelSplice, new[] { Practice }) }, // 08 交接班
            new[] { (SentinelSplice, new[] { Practice }) }, // 09 海滨
            new[] { (SentinelSplice, new[] { Practice }) }, // 10 防波堤
            new[] { (SentinelSplice, new[] { Practice }) }, // 11 集装箱顶
            new[] { (SentinelSplice, new[] { Practice }) }, // 12 海港环线
            new[] { (SentinelSplice, new[] { Practice }) }, // 13 琥珀线
            new[] { (SentinelSplice, new[] { Practice }) }, // 14 落日接力
            new[] { (SentinelSplice, new[] { Practice }) }  // 15 长影
        };

        private readonly List<RooftopStreetLineCrossing> anchors = new List<RooftopStreetLineCrossing>();
        private readonly List<Transform> checkpoints = new List<Transform>();
        private readonly (float at, Crossing[] crossings)[] plan;
        private readonly Transform course;
        private readonly PhysicsMaterial2D contact;
        private Transform group;
        private readonly bool practice;
        private int next;
        internal IReadOnlyList<RooftopStreetLineCrossing> Anchors => anchors;
        private float LandingRunway => practice ? 16f : Exit;
        internal float PlannedLength => plan.Length == 0 ? 0f : Approach + Practice.Span.x + LandingRunway;
        internal float NextSplice => next < plan.Length ? plan[next].at : float.PositiveInfinity;
        /// <summary>静态审计用：尚未被 HookCrossing / InsertAt 消费的计划数。</summary>
        internal int UnconsumedPlans => plan.Length - next;

        internal CampaignStreetLineSections(Transform course, PhysicsMaterial2D contact, int stage)
        {
            this.course = course;
            this.contact = contact;
            plan = stage < Plans.Length ? Plans[stage] : Array.Empty<(float, Crossing[])>();
            practice = stage < 2;
        }

        internal float InsertAt(Vector2 start, float lastDuctExitX, Action<Vector2> buildApproach = null)
        {
            return BuildCrossings(start, lastDuctExitX, plan[next++].crossings, Approach, Island, LandingRunway,
                true, buildApproach).x - start.x;
        }

        internal Vector2 BuildEndgameCrossing(Vector2 start, float lastDuctExitX, int variant, bool relay)
        {
            Crossing[] crossings = variant switch
            {
                0 => new[] { High, Long },
                1 => new[] { Raised, Taller },
                2 => new[] { Long, Wide },
                3 => new[] { Taller, Raised },
                _ => new[] { Tallest, Long }
            };
            if (!relay) crossings = new[] { crossings[0] };
            return BuildCrossings(start, lastDuctExitX, crossings, 15.5f, 16f + variant * 0.45f, 17f, false);
        }

        private Vector2 BuildCrossings(Vector2 start, float lastDuctExitX, Crossing[] crossings,
            float approach, float island, float exit, bool returnToOriginalHeight, Action<Vector2> buildApproach = null)
        {
            if (group == null) group = CreateMarker(course, "Street line crossings", Vector2.zero);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AnchorAsset);
            if (sprite == null) throw new InvalidOperationException("Missing the street line anchor sprite.");

            // A duct on the previous roof may extend over the seam. Respawn beyond its trigger.
            float checkpointX = Mathf.Max(start.x + 4f, lastDuctExitX + 3f);
            Vector2 lip = new Vector2(Mathf.Max(start.x + approach, checkpointX + 10f), start.y);
            AddDeck(group, new[] { start + Vector2.left * 0.04f, lip }, contact, oneWay: false);
            AddCheckpoint(new Vector2(checkpointX, start.y));
            buildApproach?.Invoke(lip);

            for (int i = 0; i < crossings.Length; i++)
            {
                Crossing crossing = crossings[i];
                bool last = i == crossings.Length - 1;
                Vector2 landing = lip + crossing.Span;
                Vector2 end = landing + Vector2.right * (last ? exit : island);
                anchors.Add(CreateAnchor(group, sprite, lip, landing, crossing, anchors.Count + 1, end.x - landing.x - 2f, practice));

                AddDeck(group, new[] { landing, end }, contact, oneWay: true);
                if (i == 1 && crossings.Length == 4) AddCheckpoint(landing + Vector2.right * 7.5f);
                lip = end;
            }

            if (!returnToOriginalHeight) return lip;

            // Rejoin the original roof at its authored height, with a rolling transition after the last landing.
            float rise = start.y - lip.y;
            if (Mathf.Abs(rise) < 0.001f) return lip;

            float width = Mathf.Max(6f, Mathf.Abs(rise) * 3.5f);
            int samples = Mathf.CeilToInt(width / 0.34f);
            var runout = new Vector2[samples + 1];
            for (int i = 0; i <= samples; i++)
            {
                float t = i / (float)samples;
                runout[i] = lip + new Vector2(width * t, rise * (0.5f - 0.5f * Mathf.Cos(t * Mathf.PI)));
            }
            runout[0] += Vector2.left * 0.045f;
            runout[samples] += Vector2.right * 0.045f;
            AddDeck(group, runout, contact, oneWay: false);
            return new Vector2(lip.x + width, start.y);
        }

        internal void Bind(RooftopRun run)
        {
            if (next != plan.Length)
                throw new InvalidOperationException($"{run.gameObject.scene.name} has no flat rooftop at {NextSplice:0.0} m.");

            var settings = new SerializedObject(run);
            SerializedProperty serializedLines = settings.FindProperty("streetLines");
            serializedLines.arraySize = anchors.Count;
            if (anchors.Count == 0)
            {
                settings.ApplyModifiedPropertiesWithoutUndo();
                return;
            }
            for (int i = 0; i < anchors.Count; i++)
                serializedLines.GetArrayElementAtIndex(i).objectReferenceValue = anchors[i];

            SerializedProperty serializedCheckpoints = settings.FindProperty("checkpoints");
            for (int i = 0; i < serializedCheckpoints.arraySize; i++)
                checkpoints.Add((Transform)serializedCheckpoints.GetArrayElementAtIndex(i).objectReferenceValue);
            checkpoints.Sort((a, b) => a.position.x.CompareTo(b.position.x));
            serializedCheckpoints.arraySize = checkpoints.Count;
            for (int i = 0; i < checkpoints.Count; i++)
                serializedCheckpoints.GetArrayElementAtIndex(i).objectReferenceValue = checkpoints[i];
            var fallHeight = settings.FindProperty("fallHeight");
            fallHeight.floatValue = Mathf.Min(fallHeight.floatValue, anchors.Min(a => Mathf.Min(a.Takeoff.y, a.Landing.y)) - 7f);
            settings.ApplyModifiedPropertiesWithoutUndo();

            BakeArt(group);
            ExpandCameraBounds(settings, anchors);
            ExpandBackdrop(settings, anchors);
        }

        internal static Vector2[] DeckProfile(EdgeCollider2D deck)
        {
            return deck.points.Select(point => (Vector2)deck.transform.TransformPoint(point + deck.offset)).ToArray();
        }

        internal static void BakeArt(Transform crossings)
        {
            var structure = new CampaignTrackMesh();
            var roofs = new CampaignTrackMesh();
            foreach (var deck in crossings.GetComponentsInChildren<EdgeCollider2D>())
            {
                Vector2[] profile = DeckProfile(deck);
                roofs.Ribbon(profile, 0.8f, 5.5f, Color.white, 0.018f, vertical: true, roof: true);
            }

            foreach (var anchor in crossings.GetComponentsInChildren<RooftopStreetLineCrossing>())
            {
                for (int arrow = 0; arrow < 3; arrow++)
                {
                    Vector2 point = anchor.Takeoff + new Vector2(-2.2f + 0.58f * arrow, 0.09f);
                    structure.Beam(point, point + new Vector2(0.36f, 0.15f), 0.105f, Pink, true);
                }
                DrawAnchorSupport(structure, anchor);
            }

            foreach (Transform child in crossings)
            {
                if (child.name == "Street line checkpoint")
                    DrawPost(structure, (Vector2)child.position - Vector2.up * 0.065f, Mint);
            }

            Mesh mesh = CampaignTrackBaker.SaveMesh(crossings.gameObject.scene.name + " Street Line", structure.Build(roofs));
            if (!crossings.TryGetComponent(out MeshFilter filter))
            {
                filter = crossings.gameObject.AddComponent<MeshFilter>();
                var renderer = crossings.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = crossings.parent.GetComponent<MeshRenderer>().sharedMaterials;
                renderer.sortingOrder = 2;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            filter.sharedMesh = mesh;
            AssetDatabase.SaveAssetIfDirty(mesh);
        }

        private static void DrawAnchorSupport(CampaignTrackMesh mesh, RooftopStreetLineCrossing anchor)
        {
            Vector2 mast = anchor.Takeoff + Vector2.left * 4.2f;
            Vector2 top = new Vector2(mast.x, anchor.Pivot.y + 0.95f);
            Vector2 tip = new Vector2(anchor.Pivot.x + 0.4f, top.y);
            Vector2 lower = top + Vector2.down * 0.78f;
            Vector2 foot = mast + Vector2.down * 0.55f;
            var frame = new Color32(70, 82, 105, 255);
            mesh.Beam(foot, top, 0.38f, frame);
            mesh.Beam(foot + Vector2.left * 0.7f, top + Vector2.left * 0.7f, 0.23f, Steel);
            mesh.Beam(mast + Vector2.left * 1.1f, mast + Vector2.right * 0.55f, 0.34f, frame);
            for (float y = foot.y + 0.5f; y < lower.y - 0.8f; y += 1.25f)
            {
                Vector2 brace = new Vector2(mast.x - 0.7f, y);
                mesh.Beam(brace, brace + new Vector2(0.7f, 0.85f), 0.14f, Steel);
            }

            mesh.Beam(top + Vector2.left * 0.82f, tip, 0.27f, frame);
            mesh.Beam(lower + Vector2.left * 0.82f, tip + Vector2.down * 0.78f, 0.19f, Steel);
            int bays = Mathf.CeilToInt((tip.x - top.x) / 1.8f);
            for (int i = 0; i < bays; i++)
            {
                Vector2 start = Vector2.Lerp(lower, tip + Vector2.down * 0.78f, i / (float)bays);
                Vector2 end = Vector2.Lerp(top, tip, (i + 1) / (float)bays);
                mesh.Beam(start, end, 0.13f, Steel);
            }
            mesh.Beam(new Vector2(anchor.Pivot.x, top.y), anchor.Pivot, 0.22f, frame);
        }

        private void AddCheckpoint(Vector2 position)
        {
            checkpoints.Add(CreateMarker(group, "Street line checkpoint", position + Vector2.up * 0.065f));
        }

        private static void ExpandCameraBounds(SerializedObject settings, IReadOnlyList<RooftopStreetLineCrossing> anchors)
        {
            var shot = (RooftopCamera)settings.FindProperty("shotCamera").objectReferenceValue;
            if (shot == null) return;

            var camera = (CinemachineVirtualCamera)new SerializedObject(shot)
                .FindProperty("virtualCamera").objectReferenceValue;
            var confiner = camera.GetComponent<CinemachineConfiner2D>();
            var shape = (PolygonCollider2D)confiner.m_BoundingShape2D;
            Bounds bounds = shape.bounds;

            // Leave room for the whole viewport at swing zoom, including the lead ahead of the rider.
            const float sideRoom = 36f;
            float left = Mathf.Min(bounds.min.x, anchors[0].Takeoff.x - Approach - sideRoom);
            float right = Mathf.Max(bounds.max.x, anchors[anchors.Count - 1].LandingEndX + 2f + sideRoom);
            float bottom = Mathf.Min(bounds.min.y, anchors.Min(anchor => Mathf.Min(anchor.Takeoff.y, anchor.Landing.y)) - 16f);
            float top = Mathf.Max(bounds.max.y, anchors.Max(anchor => anchor.transform.position.y) + 12f);

            var corners = new[] { new Vector2(left, bottom), new Vector2(right, bottom),
                new Vector2(right, top), new Vector2(left, top) };
            for (int i = 0; i < corners.Length; i++)
                corners[i] = (Vector2)shape.transform.InverseTransformPoint(corners[i]) - shape.offset;

            shape.SetPath(0, corners);
            confiner.InvalidateCache();
        }

        private static void ExpandBackdrop(SerializedObject settings, IReadOnlyList<RooftopStreetLineCrossing> anchors)
        {
            var sky = (SpriteRenderer)settings.FindProperty("skyline").objectReferenceValue;
            var city = (SpriteRenderer)settings.FindProperty("distanceLayer").objectReferenceValue;
            if (sky == null || city == null || city.sprite == null) return;

            float left = anchors[0].Takeoff.x - Approach - 42f;
            float right = anchors[anchors.Count - 1].LandingEndX + 42f;
            float bottom = anchors.Min(anchor => Mathf.Min(anchor.Takeoff.y, anchor.Landing.y)) - 16f;
            float top = anchors.Max(anchor => anchor.transform.position.y) + 12f;
            if (sky.sprite != null)
            {
                Bounds bounds = sky.bounds;
                Vector2 minimum = Vector2.Min(bounds.min, new Vector2(left, bottom));
                Vector2 maximum = Vector2.Max(bounds.max, new Vector2(right, top));
                Vector2 extent = maximum - minimum;
                Vector3 scale = sky.transform.localScale;
                sky.transform.localScale = new Vector3(scale.x * extent.x / bounds.size.x,
                    scale.y * extent.y / bounds.size.y, scale.z);
                sky.transform.position += (Vector3)((minimum + maximum) * 0.5f - (Vector2)sky.bounds.center);
            }

            if (city.drawMode != SpriteDrawMode.Tiled) return;
            float cityScale = Mathf.Abs(city.transform.lossyScale.x);
            float tileWidth = city.sprite.bounds.size.x * cityScale;
            float leftTiles = Mathf.Ceil(Mathf.Max(0f, city.bounds.min.x - left) / tileWidth);
            float rightTiles = Mathf.Ceil(Mathf.Max(0f, right - city.bounds.max.x) / tileWidth);
            city.size += Vector2.right * ((leftTiles + rightTiles) * city.sprite.bounds.size.x);
            city.transform.position += Vector3.right * ((rightTiles - leftTiles) * tileWidth * 0.5f);
        }

        private static RooftopStreetLineCrossing CreateAnchor(Transform group, Sprite sprite, Vector2 lip, Vector2 landing,
            Crossing crossing, int number, float usableLanding, bool practice)
        {
            Transform marker = CreateMarker(group, "Street line anchor " + number, lip + crossing.Pivot);
            var art = marker.gameObject.AddComponent<SpriteRenderer>();
            art.sprite = sprite;
            art.sortingOrder = 13;
            marker.localScale = Vector3.one * (1.45f / sprite.bounds.size.y);
            var anchor = marker.gameObject.AddComponent<RooftopStreetLineCrossing>();
            var fields = new SerializedObject(anchor);
            fields.FindProperty("takeoff").vector2Value = lip;
            fields.FindProperty("landing").vector2Value = landing;
            fields.FindProperty("usableLanding").floatValue = usableLanding;
            if (practice)
            {
                fields.FindProperty("catchBeforeLip").floatValue = 5.6f;
                fields.FindProperty("catchBelowLip").floatValue = 2.6f;
            }
            fields.ApplyModifiedPropertiesWithoutUndo();
            return anchor;
        }

        private static void AddDeck(Transform group, Vector2[] points, PhysicsMaterial2D contact, bool oneWay)
        {
            Transform roof = CreateMarker(group, "Rideable deck - Street line", Vector2.zero);
            var edge = roof.gameObject.AddComponent<EdgeCollider2D>();
            edge.points = points;
            edge.edgeRadius = 0.018f;
            edge.sharedMaterial = contact;
            if (oneWay)
            {
                edge.usedByEffector = true;
                var platform = roof.gameObject.AddComponent<PlatformEffector2D>();
                platform.useOneWay = true;
                platform.surfaceArc = 165f;
            }
        }

        private static void DrawPost(CampaignTrackMesh mesh, Vector2 point, Color32 color)
        {
            mesh.Beam(point, point + Vector2.up * 2.3f, 0.16f, Steel);
            for (int i = 0; i < 3; i++)
            {
                Vector2 flag = point + new Vector2(0.06f, 2.16f - i * 0.22f);
                mesh.Beam(flag, flag + Vector2.right * 0.56f, 0.115f, color, true);
            }
        }

        private static Transform CreateMarker(Transform parent, string name, Vector2 position)
        {
            Transform marker = new GameObject(name).transform;
            marker.SetParent(parent, false);
            marker.position = position;
            return marker;
        }
    }
}
