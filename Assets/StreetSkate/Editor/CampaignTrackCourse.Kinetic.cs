using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private const float RollersLength = 5.4f;

        // Target positions follow the route's existing progression. Each strip snaps to a clear rooftop.
        private static readonly float[][] KineticProgress =
        {
            new[] { 0.19f, 0.61f, 0.86f },
            new[] { 0.14f, 0.28f, 0.41f, 0.55f, 0.71f, 0.88f },
            new[] { 0.45f, 0.87f },
            new[] { 0.31f, 0.65f },
            new[] { 0.27f, 0.57f },
            new[] { 0.36f, 0.78f },
            new[] { 0.18f, 0.67f },
            new[] { 0.22f, 0.62f, 0.81f },
            new[] { 0.15f, 0.49f, 0.74f },
            new[] { 0.23f, 0.47f, 0.84f },
            new[] { 0.17f, 0.56f, 0.77f },
            new[] { 0.21f, 0.42f, 0.73f, 0.87f },
            new[] { 0.14f, 0.38f, 0.64f, 0.83f },
            new[] { 0.18f, 0.45f, 0.72f, 0.89f },
            new[] { 0.16f, 0.38f, 0.61f, 0.81f }
        };

        internal float FinishRhythmLength => stageIndex < 6 ? 12f : 16f;

        private void BuildFinishRhythm()
        {
            float width = FinishRhythmLength;
            if (stageIndex % 3 == 0)
            {
                Roller(width, 0.62f);
                return;
            }

            float change = stageIndex % 3 == 1 ? -0.9f : 0.68f;
            ArcSlope(width * 0.65f, change);
            QuietFlat(width * 0.35f);
        }

        private void BuildKineticSections(float spawnX)
        {
            // 显式模块路线（02–15）已经把安全窗口排满；后处理再插入弹簧借风、
            // 黄栏或磨栏会落在机关保护区里，制造「刚出碗就要跳」这类无解组合。
            // 直接跳过，只保留 Build() 里必要的 FinishRhythm。
            if (explicitRoutePlan) return;

            float[] progression = KineticProgress[stageIndex];
            if (progression.Length == 0) return;

            if (stageIndex < 2)
            {
                foreach (RooftopStreetLineCrossing anchor in streetLines.Anchors)
                {
                    Vector2 exitStrip = anchor.Landing + Vector2.right * 22f;
                    PlaceKineticStrip(exitStrip);
                }
            }

            var blockers = KineticBlockers();
            var flatRoofs = new List<(Vector2 start, float end)>();
            foreach (Vector2[] path in mainDecks)
            {
                for (int i = 1; i < path.Length; i++)
                {
                    Vector2 start = path[i - 1];
                    while (i < path.Length && Mathf.Abs(path[i].y - start.y) < 0.001f) i++;

                    float end = path[i - 1].x;
                    if (end - start.x >= 14f) flatRoofs.Add((start, end));
                }
            }

            var chosen = new List<Vector2>();
            for (int i = 0; i < progression.Length; i++)
            {
                if (i % 2 == 1) continue;

                float target = Mathf.Lerp(spawnX, Finish.x, progression[i]);
                Vector2? site = FindKineticSite(flatRoofs, blockers, chosen, RollersLength, target, spawnX);
                if (!site.HasValue) continue;

                chosen.Add(site.Value);
                PlaceKineticStrip(site.Value);
                Vector2 exit = site.Value + Vector2.right * RollersLength;
                Tags.Add(exit + new Vector2(0.6f, 0.95f));
                Tags.Add(exit + new Vector2(2f, 1.38f));
                Tags.Add(exit + new Vector2(3.6f, 1.65f));
            }

            if (stageIndex is > 0 and < 15)
                BuildOptionalSpringDrafts(flatRoofs, blockers, chosen, spawnX);

            BreakUpLongRoofs(flatRoofs, chosen, spawnX);
        }

        private void BuildOptionalSpringDrafts(List<(Vector2 start, float end)> flatRoofs,
            Bounds[] blockers, List<Vector2> chosen, float spawnX)
        {
            // 宽平屋顶上留低线直通，弹簧借风飞行只用于拾取高处金标。
            int combos = 0;
            foreach (var roof in flatRoofs.OrderByDescending(roof => roof.end - roof.start.x))
            {
                if (roof.end - roof.start.x < 42f || combos >= 3) break;

                float target = (roof.start.x + roof.end) * 0.5f;
                Vector2? world = FindKineticSite(new[] { roof }, blockers, chosen, 33f, target, spawnX);
                if (!world.HasValue) continue;

                chosen.Add(world.Value);
                combos++;
                Vector2 point = world.Value - Vector2.right * AddedStreetLineLength;
                SpringPlate(point + Vector2.up * 0.32f, point + new Vector2(4.8f, 0.32f), new Vector2(16.4f, 11.8f));
                BuildUpdraft(point + new Vector2(13.8f, -0.45f), 7.5f, 21f, 0f, 0f, height: 8f);
                Tags.Add(world.Value + new Vector2(8f, 2.6f));
                Tags.Add(world.Value + new Vector2(14.8f, 3.5f));
                Tags.Add(world.Value + new Vector2(21f, 2.5f));
            }
        }

        private void BreakUpLongRoofs(List<(Vector2 start, float end)> roofs, List<Vector2> chosen, float spawnX)
        {
            Bounds[] blockers = KineticBlockers();
            Vector2 routeOffset = Vector2.right * AddedStreetLineLength;
            foreach (var roof in roofs)
            {
                float length = roof.end - roof.start.x;
                if (length < 40f) continue;

                // 屋檐前后留出落地和蓄力距离，已有机关的屋面不叠加障碍。
                var interior = (roof.start + Vector2.right * 9f, roof.end - 12f);
                float target = (interior.Item1.x + interior.Item2) * 0.5f;
                Vector2? site = FindKineticSite(new[] { interior }, blockers, chosen, 8f, target, spawnX);
                if (!site.HasValue) continue;

                Vector2 point = site.Value - routeOffset;
                if ((FlatFeatureAnchors.Count + stageIndex) % 2 == 0)
                {
                    RailSchoolBarrier("Low yellow hurdle", point + Vector2.right * 4f, 0.72f, 0.45f);
                    Tags.Add(site.Value + new Vector2(4f, 1.15f));
                }
                else
                {
                    int firstTag = Tags.Count;
                    Rail("Open rooftop grind rail", point + Vector2.up * 1.45f,
                        point + new Vector2(8f, 1.18f), point.y, applyStageLift: false);
                    for (int i = firstTag; i < Tags.Count; i++) Tags[i] += routeOffset;
                }

                chosen.Add(site.Value);
                flatFeatureAnchors.Add(site.Value);
            }
        }

        private Vector2? FindKineticSite(IEnumerable<(Vector2 start, float end)> roofs, Bounds[] blockers,
            List<Vector2> chosen, float width, float target, float spawnX)
        {
            Vector2? site = null;
            float bestDistance = float.PositiveInfinity;
            foreach (var roof in roofs)
            {
                float end = Mathf.Min(roof.end - width - 4.5f, Finish.x - width - 15f);
                for (float x = Mathf.Max(roof.start.x + 4f, spawnX + 22f); x <= end; x += 1f)
                {
                    float distance = Mathf.Abs(x + width * 0.5f - target);
                    if (distance >= bestDistance || chosen.Any(prior => Mathf.Abs(prior.x - x) < 35f)) continue;
                    if (stageIndex == 1 && x < 118f && x + width > 80f) continue;
                    if (Loops.Any(loop => loop.IsApproaching(new Vector2(x, roof.start.y)) ||
                        loop.IsApproaching(new Vector2(x + width, roof.start.y)) ||
                        (loop.Entry.x >= x && loop.Entry.x <= x + width + loop.Radius + 4f))) continue;

                    var clearance = new Bounds(new Vector3(x + width * 0.5f, roof.start.y + 3f),
                        new Vector3(width + 9f, 8f, 8f));
                    if (blockers.Any(blocker => blocker.Intersects(clearance))) continue;

                    site = new Vector2(x, roof.start.y);
                    bestDistance = distance;
                }
            }
            return site;
        }

        internal Bounds[] KineticBlockers()
        {
            Physics2D.SyncTransforms();
            var bounds = Barriers.Concat(Rails)
                .Concat(Lifts.SelectMany(lift => lift.GetComponentsInChildren<Collider2D>()))
                .Where(collider => collider.enabled)
                .Select(collider => collider.bounds)
                .ToList();
            foreach (RooftopMechanism mechanism in root.GetComponentsInChildren<RooftopMechanism>())
            {
                foreach (SpriteRenderer art in mechanism.GetComponentsInChildren<SpriteRenderer>())
                    bounds.Add(art.bounds);
            }
            Vector3 routeClearance = new Vector3(3f, 2f, 1f);
            foreach (Vector2 point in HazardEdges.Concat(Landings))
                bounds.Add(new Bounds(point, routeClearance));

            foreach (Vector2 checkpoint in Checkpoints)
            {
                // A short runway starts just after a hazard. Reserve clearance toward the jump.
                Vector2 point = shortRunCheckpoints.Contains(checkpoint) ? checkpoint + Vector2.right : checkpoint;
                bounds.Add(new Bounds(point, routeClearance));
            }

            return bounds.ToArray();
        }

        private void PlaceKineticStrip(Vector2 point)
        {
            var strip = new GameObject("Kinetic Rollers");
            strip.transform.SetParent(root, false);
            strip.transform.localPosition = point;
            var anchor = new GameObject("Kinetic arrow anchor").AddComponent<SpriteRenderer>();
            anchor.transform.SetParent(strip.transform, false);
            anchor.transform.localPosition = new Vector2(RollersLength * 0.5f, 0f);
            anchor.sortingOrder = 6;

            var data = new SerializedObject(strip.AddComponent<RooftopKineticStrip>());
            data.FindProperty("stripArt").objectReferenceValue = anchor;
            data.FindProperty("length").floatValue = RollersLength;
            data.FindProperty("speedGain").floatValue = stageIndex < 6 ? 1.4f : 1.9f;
            data.FindProperty("requiresCharge").boolValue = false;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
