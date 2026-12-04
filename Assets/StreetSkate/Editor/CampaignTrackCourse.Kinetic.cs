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
        private const float TreadleLength = 7.2f;
        private const string KineticArtFolder = "Assets/StreetSkate/Art/";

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
            float[] progression = KineticProgress[stageIndex];
            if (progression.Length == 0) return;

            if (stageIndex < 2)
            {
                foreach (RooftopStreetLineCrossing anchor in streetLines.Anchors)
                {
                    Vector2 exitStrip = anchor.Landing + Vector2.right * 22f;
                    PlaceKineticStrip(exitStrip, false);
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
                bool charge = i % 2 == 1;
                float width = charge ? TreadleLength : RollersLength;
                float target = Mathf.Lerp(spawnX, Finish.x, progression[i]);
                Vector2? site = FindKineticSite(flatRoofs, blockers, chosen, width, target, spawnX);
                if (!site.HasValue)
                    throw new InvalidOperationException($"Stage {stageIndex + 1:00} has no clear roof for kinetic section {i + 1}.");

                chosen.Add(site.Value);
                PlaceKineticStrip(site.Value, charge);
                AddKineticExitTags(site.Value, width, charge);
            }

            // Spread a few optional transfers across the authored roofs as well as the extension.
            // The original deck remains underneath, and planting an assist never changes the seam.
            for (int i = 0; i < progression.Length; i++)
            {
                bool wind = i % 2 == stageIndex % 2;
                float target = Mathf.Lerp(spawnX, Finish.x, progression[i] - 0.045f);
                Vector2? world = FindKineticSite(flatRoofs, blockers, chosen, wind ? 12f : 20f, target, spawnX);
                if (!world.HasValue || Mathf.Abs(world.Value.x - target) > 115f) continue;

                chosen.Add(world.Value);
                Vector2 point = world.Value - Vector2.right * AddedStreetLineLength;
                if (wind)
                {
                    BuildUpdraft(point - Vector2.up * 0.35f, 8.4f, 11.5f, 0f, 0f);
                }
                else
                {
                    SpringRoof(point + Vector2.up * 0.33f, false, 0f);
                }
            }
        }

        private Vector2? FindKineticSite(List<(Vector2 start, float end)> roofs, Bounds[] blockers,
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

                    var clearance = new Bounds(new Vector3(x + width * 0.5f, roof.start.y + 0.7f),
                        new Vector3(width + 9f, 2.7f, 8f));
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
            foreach (Vector2 point in HazardEdges.Concat(Landings).Concat(Checkpoints))
                bounds.Add(new Bounds(point, new Vector3(3f, 2f, 1f)));

            return bounds.ToArray();
        }

        private void PlaceKineticStrip(Vector2 point, bool charge)
        {
            float width = charge ? TreadleLength : RollersLength;
            string name = charge ? "Charge Treadle" : "Kinetic Rollers";
            // 只有蓄能踏板需要贴图；滚轮加速带完全由运行时箭头组成，不再依赖任何图片资源。
            Sprite sprite = charge ? AssetDatabase.LoadAssetAtPath<Sprite>(KineticArtFolder + name + ".png") : null;
            if (charge && sprite == null) throw new InvalidOperationException("Missing kinetic rooftop art: " + name);

            var strip = new GameObject(name);
            strip.transform.SetParent(root, false);
            strip.transform.localPosition = point;
            float height = sprite != null ? width * sprite.rect.height / sprite.rect.width : 0.6f;
            SpriteRenderer art;
            if (charge)
            {
                FitArtwork(strip.transform, sprite, new Vector2(width, height), 6);
                art = strip.GetComponentInChildren<SpriteRenderer>();
                art.transform.localPosition = new Vector2(width * 0.5f, 0.05f - height * 0.5f);
            }
            else
            {
                // 加速带只保留运行时绘制的三个箭头。这里刻意不创建任何带贴图的渲染器：
                // 把 SpriteRenderer 的 sprite 置空、或只 enabled=false 都仍然会序列化贴图引用，
                // 资源会被打进包体。空 renderer 只作为 EffectAnchor 的锚点。
                var anchor = new GameObject("Kinetic arrow anchor").AddComponent<SpriteRenderer>();
                anchor.transform.SetParent(strip.transform, false);
                anchor.transform.localPosition = new Vector2(width * 0.5f, 0f);
                anchor.sortingOrder = 6;
                art = anchor;
            }

            var data = new SerializedObject(strip.AddComponent<RooftopKineticStrip>());
            data.FindProperty("stripArt").objectReferenceValue = art;
            data.FindProperty("length").floatValue = width;
            data.FindProperty("speedGain").floatValue = charge ? 2.65f : stageIndex < 6 ? 1.4f : 1.9f;
            data.FindProperty("requiresCharge").boolValue = charge;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private void AddKineticExitTags(Vector2 point, float width, bool charge)
        {
            Vector2 exit = point + Vector2.right * width;
            Tags.Add(exit + new Vector2(0.6f, 0.95f));
            Tags.Add(exit + new Vector2(2f, charge ? 1.9f : 1.38f));
            Tags.Add(exit + new Vector2(3.6f, charge ? 2.4f : 1.65f));
        }
    }
}
