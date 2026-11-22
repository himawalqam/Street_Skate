using System;
using System.Collections.Generic;
using System.Linq;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StreetSkate.Editor
{
    public static class CampaignStreetLineSections
    {
        private const string GroupName = "Street line crossings";
        private const string AnchorAsset = "Assets/StreetSkate/Resources/Rooftop District/Street Line Anchor.png";
        private const float Approach = 21f;
        private const float Island = 20f;
        private const float Exit = 25f;
        private const string ApproachCheckpoint = "Street line approach checkpoint";
        private const string LandingCheckpoint = "Street line landing checkpoint";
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

        private static readonly Crossing Wide = new Crossing(24f, 0f, 10.5f, 8.3f);
        private static readonly Crossing Raised = new Crossing(25.5f, 0.5f, 11.5f, 9.3f);
        private static readonly Crossing Long = new Crossing(27f, -0.9f, 12.2f, 9.3f);
        private static readonly Crossing High = new Crossing(15.4f, 6.4f, 9.2f, 13f);
        private static readonly Crossing Taller = new Crossing(16.6f, 6.9f, 9.6f, 13.8f);
        private static readonly Crossing Tallest = new Crossing(18f, 7.3f, 10.4f, 14.5f);

        private static readonly (bool atStart, Crossing[] crossings)[] Plans =
        {
            (true, new[] { Wide }),
            (true, new[] { Raised, High }),
            (false, new[] { High }),
            (false, new[] { Wide, Raised }),
            (false, new[] { Long, High }),
            (false, new[] { Taller }),
            (true, new[] { Wide, High }),
            (false, new[] { Raised, Long }),
            (false, new[] { High, Long, Wide }),
            (false, new[] { Long, Raised }),
            (false, new[] { High, Wide, Taller }),
            (true, new[] { Raised, High, Wide }),
            (false, new[] { High, Long }),
            (false, new[] { Long, Taller, Raised }),
            (false, new[] { Wide, High, Long, Taller }),
            (false, new[] { High }),
            (true, new[] { Wide, High, Long, Raised }),
            (false, new[] { High, Long, Taller }),
            (false, new[] { Wide, Taller, Long }),
            (false, new[] { Long, High, Raised, Tallest })
        };

        [MenuItem("Street Skate/Install Street Line Crossings")]
        public static void InstallCampaign()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save open scenes in Edit Mode before installing the crossings.");

            string[] paths = CampaignReviewOnce.StagePaths();
            if (paths.Length != Plans.Length)
                throw new InvalidOperationException("Could not resolve all campaign stages.");

            int updated = 0;
            for (int index = 0; index < paths.Length; index++)
            {
                string path = paths[index];
                Scene loaded = SceneManager.GetSceneByPath(path);
                if (loaded.isLoaded)
                {
                    if (InstallInScene(loaded, index)) updated++;
                    continue;
                }

                int stage = index;
                CampaignReviewOnce.WithPreviewLighting(() =>
                {
                    Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    try
                    {
                        if (InstallInScene(scene, stage)) updated++;
                    }
                    finally
                    {
                        EditorSceneManager.CloseScene(scene, true);
                    }
                });
            }
            Debug.Log($"Installed required street line crossings in {updated} campaign stages.");
        }

        private static bool InstallInScene(Scene scene, int index)
        {
            RooftopRun run = scene.GetRootGameObjects().Select(root => root.GetComponent<RooftopRun>())
                .Single(component => component != null);
            if (!AddToBakedRoute(run, index)) return false;

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save " + scene.path);
            return true;
        }

        internal static bool AddToBakedRoute(RooftopRun run, int index)
        {
            var settings = new SerializedObject(run);
            SerializedProperty streetLines = settings.FindProperty("streetLines");
            if (streetLines.arraySize > 0 && streetLines.GetArrayElementAtIndex(0).objectReferenceValue != null)
                return false;

            var oldSpawn = (Transform)settings.FindProperty("spawn").objectReferenceValue;
            var oldFinish = (Transform)settings.FindProperty("finish").objectReferenceValue;
            if (oldSpawn == null || oldFinish == null || oldSpawn.parent != oldFinish.parent)
                throw new InvalidOperationException("The route needs baked start and finish markers.");

            Transform course = oldSpawn.parent;
            if (course.Find(GroupName) != null) return false;

            var plan = Plans[index];
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AnchorAsset);
            if (sprite == null) throw new InvalidOperationException("Missing the street line anchor sprite.");

            Material[] materials = course.GetComponent<MeshRenderer>().sharedMaterials;
            EdgeCollider2D baseEdge = FindBoundary(course, plan.atStart, out Vector2 boundary);
            var marks = new List<Transform>();
            SerializedProperty checkpoints = settings.FindProperty("checkpoints");
            for (int i = 0; i < checkpoints.arraySize; i++)
                marks.Add((Transform)checkpoints.GetArrayElementAtIndex(i).objectReferenceValue);

            var group = new GameObject(GroupName).transform;
            group.SetParent(course, false);
            group.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            float minimum = boundary.y;
            Vector2 start = boundary;
            if (plan.atStart)
            {
                foreach (Crossing crossing in plan.crossings) start -= crossing.Span;
                start.x -= Approach + Island * (plan.crossings.Length - 1) + Exit;
            }
            else
            {
                marks.Add(CreateMarker(group, ApproachCheckpoint, (Vector2)oldFinish.position + Vector2.up * 0.065f));
            }

            Vector2 lip = start + Vector2.right * Approach;
            if (plan.atStart)
            {
                AddDeck(group, start, lip, baseEdge.sharedMaterial, oneWay: false);
                settings.FindProperty("spawn").objectReferenceValue =
                    CreateMarker(course, "Street line start", start + new Vector2(3.7f, 0.07f));
            }
            else
            {
                Vector2[] points = baseEdge.points;
                Array.Resize(ref points, points.Length + 1);
                points[points.Length - 1] = (Vector2)baseEdge.transform.InverseTransformPoint(lip) - baseEdge.offset;
                baseEdge.points = points;
                oldFinish.name = "Street line approach marker";
            }
            minimum = Mathf.Min(minimum, lip.y);

            var anchors = new List<RooftopStreetLineCrossing>(plan.crossings.Length);
            for (int i = 0; i < plan.crossings.Length; i++)
            {
                Crossing crossing = plan.crossings[i];
                bool last = i == plan.crossings.Length - 1;
                Vector2 landing = last && plan.atStart ? boundary - Vector2.right * Exit : lip + crossing.Span;
                Vector2 nextLip = landing + Vector2.right * (last ? Exit : Island);
                anchors.Add(CreateAnchor(group, sprite, lip, landing, crossing, i + 1, nextLip.x - landing.x - 2f));

                Vector2 end = last && plan.atStart ? nextLip + Vector2.right * 0.05f : nextLip;
                AddDeck(group, landing, end, baseEdge.sharedMaterial, oneWay: true);

                if ((i == 1 && plan.crossings.Length == 4) || (last && plan.atStart))
                {
                    Vector2 checkpoint = landing + new Vector2(last ? 4.5f : 7.5f, 0f);
                    marks.Add(CreateMarker(group, LandingCheckpoint, checkpoint + Vector2.up * 0.065f));
                }

                minimum = Mathf.Min(minimum, landing.y);
                lip = nextLip;
            }

            if (!plan.atStart)
            {
                Vector2 goal = lip - Vector2.right * 6.5f;
                settings.FindProperty("finish").objectReferenceValue = CreateMarker(course, "Finish", goal);
            }

            marks.Sort((a, b) => a.position.x.CompareTo(b.position.x));
            checkpoints.arraySize = marks.Count;
            for (int i = 0; i < marks.Count; i++)
                checkpoints.GetArrayElementAtIndex(i).objectReferenceValue = marks[i];
            streetLines.arraySize = anchors.Count;
            for (int i = 0; i < anchors.Count; i++)
                streetLines.GetArrayElementAtIndex(i).objectReferenceValue = anchors[i];
            SerializedProperty fallHeight = settings.FindProperty("fallHeight");
            fallHeight.floatValue = Mathf.Min(fallHeight.floatValue, minimum - 7f);
            settings.ApplyModifiedPropertiesWithoutUndo();

            ExpandCameraBounds(settings, anchors);
            ExpandBackdrop(settings, anchors);
            Mesh mesh = BakeArtwork(settings, group, anchors, plan.atStart);
            group.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = group.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.sortingOrder = 2;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return true;
        }

        private static Mesh BakeArtwork(SerializedObject settings, Transform group, IReadOnlyList<RooftopStreetLineCrossing> anchors,
            bool atStart)
        {
            var structure = new CampaignTrackMesh();
            var roofs = new CampaignTrackMesh();
            Vector2 lip = anchors[0].Takeoff;
            DrawRoof(roofs, structure, lip - Vector2.right * Approach, lip, false);

            for (int i = 0; i < anchors.Count; i++)
            {
                RooftopStreetLineCrossing anchor = anchors[i];
                lip = anchor.Takeoff;
                for (int arrow = 0; arrow < 3; arrow++)
                {
                    Vector2 point = lip + new Vector2(-2.2f + 0.58f * arrow, 0.09f);
                    structure.Beam(point, point + new Vector2(0.36f, 0.15f), 0.105f, Pink, true);
                }

                float endX = anchor.LandingEndX + (atStart && i == anchors.Count - 1 ? 2.05f : 2f);
                bool elevated = anchor.Landing.y - lip.y > 2f;
                DrawRoof(roofs, structure, anchor.Landing, new Vector2(endX, anchor.Landing.y), elevated);
            }

            foreach (Transform marker in group)
            {
                if (marker.name == ApproachCheckpoint || marker.name == LandingCheckpoint)
                    DrawPost(structure, (Vector2)marker.position - Vector2.up * 0.065f, Mint);
            }
            if (!atStart)
            {
                var finish = (Transform)settings.FindProperty("finish").objectReferenceValue;
                DrawPost(structure, finish.position, new Color32(255, 203, 87, 255));
            }

            Mesh mesh = CampaignTrackBaker.SaveMesh(group.gameObject.scene.name + " Street Line", structure.Build(roofs));
            AssetDatabase.SaveAssetIfDirty(mesh);
            return mesh;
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
            if (sky == null || city == null || sky.sprite == null || city.sprite == null) return;

            float left = anchors[0].Takeoff.x - Approach - 42f;
            float right = anchors[anchors.Count - 1].LandingEndX + 42f;
            float bottom = anchors.Min(anchor => Mathf.Min(anchor.Takeoff.y, anchor.Landing.y)) - 16f;
            float top = anchors.Max(anchor => anchor.transform.position.y) + 12f;
            Bounds bounds = sky.bounds;
            Vector2 minimum = Vector2.Min(bounds.min, new Vector2(left, bottom));
            Vector2 maximum = Vector2.Max(bounds.max, new Vector2(right, top));
            Vector2 extent = maximum - minimum;
            Vector3 scale = sky.transform.localScale;
            sky.transform.localScale = new Vector3(scale.x * extent.x / bounds.size.x, scale.y * extent.y / bounds.size.y, scale.z);
            sky.transform.position += (Vector3)((minimum + maximum) * 0.5f - (Vector2)sky.bounds.center);

            if (city.drawMode != SpriteDrawMode.Tiled) return;
            float cityScale = Mathf.Abs(city.transform.lossyScale.x);
            float tileWidth = city.sprite.bounds.size.x * cityScale;
            float leftTiles = Mathf.Ceil(Mathf.Max(0f, city.bounds.min.x - left) / tileWidth);
            float rightTiles = Mathf.Ceil(Mathf.Max(0f, right - city.bounds.max.x) / tileWidth);
            city.size += Vector2.right * ((leftTiles + rightTiles) * city.sprite.bounds.size.x);
            city.transform.position += Vector3.right * ((rightTiles - leftTiles) * tileWidth * 0.5f);
        }

        private static EdgeCollider2D FindBoundary(Transform course, bool first, out Vector2 result)
        {
            EdgeCollider2D best = null;
            result = default;
            foreach (Transform child in course)
            {
                if (!child.name.StartsWith("Rideable deck", StringComparison.Ordinal) &&
                    !child.name.StartsWith("Wallride run-in and lip", StringComparison.Ordinal)) continue;
                if (!child.TryGetComponent(out EdgeCollider2D edge) || edge.usedByEffector || edge.pointCount < 2) continue;

                Vector2[] points = edge.points;
                Vector2 end = child.TransformPoint(points[first ? 0 : points.Length - 1] + edge.offset);
                if (best != null && (first ? end.x >= result.x : end.x <= result.x)) continue;

                best = edge;
                result = end;
            }
            return best != null ? best : throw new InvalidOperationException("The route has no boundary roof.");
        }

        private static RooftopStreetLineCrossing CreateAnchor(Transform group, Sprite sprite, Vector2 lip, Vector2 landing,
            Crossing crossing, int number, float usableLanding)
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
            fields.ApplyModifiedPropertiesWithoutUndo();
            return anchor;
        }

        private static void AddDeck(Transform group, Vector2 start, Vector2 end, PhysicsMaterial2D contact, bool oneWay)
        {
            Transform roof = CreateMarker(group, "Rideable deck - Street line", Vector2.zero);
            var edge = roof.gameObject.AddComponent<EdgeCollider2D>();
            edge.points = new[] { start, end };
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

        private static void DrawRoof(CampaignTrackMesh roofs, CampaignTrackMesh structure, Vector2 start, Vector2 end, bool elevated)
        {
            roofs.Ribbon(new[] { start, end }, elevated ? 0.25f : 0.8f, 5.5f, Color.white, 0.018f, vertical: true, roof: true);
            if (!elevated)
            {
                roofs.Ribbon(new[] { start + Vector2.down * 0.8f, end + Vector2.down * 0.8f },
                    8.4f, 5.5f, new Color32(160, 157, 180, 255), vertical: true, roof: true);
                return;
            }

            const float girderDepth = 0.58f;
            structure.Beam(start + Vector2.down * girderDepth, end + Vector2.down * girderDepth, 0.12f, Steel);
            int braces = Mathf.CeilToInt((end.x - start.x) / 2.3f);
            for (int i = 0; i < braces; i++)
            {
                Vector2 a = Vector2.Lerp(start, end, (float)i / braces);
                Vector2 b = Vector2.Lerp(start, end, (float)(i + 1) / braces);
                Vector2 middle = (a + b) * 0.5f + Vector2.down * girderDepth;
                structure.Beam(a + Vector2.down * 0.22f, middle, 0.085f, Steel);
                structure.Beam(middle, b + Vector2.down * 0.22f, 0.085f, Steel);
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
