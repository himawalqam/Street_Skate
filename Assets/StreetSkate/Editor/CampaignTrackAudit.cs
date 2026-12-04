using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    /// <summary>
    /// 关卡静态质量检查（**只用于 Editor，不进入运行时**）。
    ///
    /// 现有关卡烘焙校验只看长度、空引用、缺失脚本和检查点顺序，看不出「碰撞体连续但建筑断口」、
    /// 「金标悬空」、「机关重复 20 次」、「60 m 无地形滑行」这类问题。这里补上。
    ///
    /// 两类检查：
    ///  - 几何检查：在内存里重新构建一关（不落资源、不进 PlayMode），读 deck / 断口 / 落点数据判断。
    ///  - 资源检查：读烘焙后的 stage prefab，统计机关数量、缺失脚本、空引用、材质与精灵复用。
    ///
    /// 使用：菜单 `Street Skate/Audit Campaign Routes (static)`，结果输出到 Console。
    /// </summary>
    internal static class CampaignTrackAudit
    {
        private const string StageFolder = "Assets/StreetSkate/Campaign/Stages/";
        private const string HazardSprite = "Assets/StreetSkate/Art/Track Tiles/Detail_Hazard.png";
        private const string ContactMaterial = "Assets/StreetSkate/Art/SkateContact.physicsMaterial2D";

        /// <summary>平路判定：单段斜率低于该值视为水平。</summary>
        private const float FlatGrade = 0.012f;
        /// <summary>可疑的无意义滑行阈值。</summary>
        private const float LongFlat = 40f;
        /// <summary>普通跳跃包络（满蓄 @14.66 m/s）。超过它必须有机关承担。</summary>
        private const float PlainEnvelope = 15.28f;

        private sealed class Report
        {
            internal readonly List<string> Errors = new List<string>();
            internal readonly List<string> Warnings = new List<string>();
            internal readonly StringBuilder Summary = new StringBuilder();

            internal void Error(string text) => Errors.Add(text);
            internal void Warn(string text) => Warnings.Add(text);
        }

        [MenuItem("Street Skate/Audit Campaign Routes (static)")]
        public static void AuditAll()
        {
            var contact = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(ContactMaterial);
            var hazard = AssetDatabase.LoadAssetAtPath<Sprite>(HazardSprite);
            if (contact == null || hazard == null)
            {
                Debug.LogError("CampaignTrackAudit: missing contact material or hazard sprite.");
                return;
            }

            int errors = 0;
            int warnings = 0;
            var log = new StringBuilder("=== Campaign static audit ===\n");
            for (int stage = 0; stage < 15; stage++)
            {
                Report report = AuditStage(stage, contact, hazard);
                errors += report.Errors.Count;
                warnings += report.Warnings.Count;
                log.Append(report.Summary).Append('\n');
                foreach (string error in report.Errors) log.Append("  [ERROR] ").Append(error).Append('\n');
                foreach (string warning in report.Warnings) log.Append("  [WARN ] ").Append(warning).Append('\n');
            }

            log.Append("=== prefabs ===\n").Append(AuditPrefabs());
            log.Append($"=== done: {errors} errors, {warnings} warnings ===");
            Debug.Log(log.ToString());
        }

        private static Report AuditStage(int stage, PhysicsMaterial2D contact, Sprite hazard)
        {
            var report = new Report();
            var root = new GameObject("__audit_" + stage);
            try
            {
                var course = new CampaignTrackCourse(root.transform, contact, stage, hazard);
                course.Build(2.4f);

                float span = course.Finish.x - 2.4f;
                float target = CampaignStageTuning.ChaosTargetSpan(stage);
                report.Summary.Append($"S{stage + 1:00} {span,8:0.00} m")
                    .Append($" authored={course.AuthoredEndX - 2.4f,7:0} synth={course.Finish.x - course.AuthoredEndX,7:0}")
                    .Append($" flat={MeasureFlat(course, out float longestRun, out int longRuns),2:0}%")
                    .Append($" longest={longestRun,3:0}m longRuns={longRuns,2}")
                    .Append($" hooks={course.Checkpoints.Count,2} features={course.FlatFeatureAnchors.Count}");

                if (Mathf.Abs(span - target) > 0.06f)
                    report.Error($"length {span:0.00} != target {target:0.00}");

                CheckGeometry(course, report);
                CheckCrossings(course, report);
                return report;
            }
            catch (Exception exception)
            {
                report.Error("build failed: " + exception.Message);
                return report;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>连续轨道 / 真实断口 / 落点可达性。</summary>
        private static void CheckGeometry(CampaignTrackCourse course, Report report)
        {
            var decks = course.MainDecks;
            for (int i = 0; i < decks.Count; i++)
            {
                Vector2[] deck = decks[i];
                if (deck.Length < 2)
                {
                    report.Warn($"deck {i} has {deck.Length} point(s)");
                    continue;
                }

                for (int k = 1; k < deck.Length; k++)
                {
                    if (float.IsNaN(deck[k].x) || float.IsNaN(deck[k].y))
                        report.Error($"deck {i} point {k} is NaN");
                    if (deck[k].x < deck[k - 1].x - 0.05f)
                        report.Error($"deck {i} point {k} goes backwards by {deck[k - 1].x - deck[k].x:0.00} m");
                }

                // 台阶式垂直落差：同一段 deck 内 y 跳变而 x 几乎不前进，玩家会撞墙。
                for (int k = 1; k < deck.Length; k++)
                {
                    float dx = deck[k].x - deck[k - 1].x;
                    float dy = Mathf.Abs(deck[k].y - deck[k - 1].y);
                    if (dy > 2.2f && dx < 0.6f)
                        report.Warn($"deck {i} has a vertical step of {dy:0.0} m at x={deck[k].x:0.0}");
                }
            }

            // 悬空 deck：只检查「像一次跳跃」的间距（3–22 m）。更大的间距是挂钩跨楼插入后
            // 的街道级偏移或钢结构桥，不属于跳跃断口，不能按跳跃规则判断。
            for (int i = 1; i < decks.Count; i++)
            {
                float previousEnd = decks[i - 1][decks[i - 1].Length - 1].x;
                float start = decks[i][0].x;
                float gap = start - previousEnd;
                if (gap > 3f && gap < 22f)
                {
                    bool recorded = course.Landings.Any(point => Mathf.Abs(point.x - start) < 2.5f);
                    if (!recorded)
                        report.Error($"deck {i} starts {gap:0.0} m after the previous deck " +
                            $"at x={start:0.0} with no recorded landing - unreachable");
                }
            }
        }

        /// <summary>断口：真实断口必须有落点；连续轨道不能还留着跳跃标记。</summary>
        private static void CheckCrossings(CampaignTrackCourse course, Report report)
        {
            int stale = 0;
            foreach (Vector2 lip in course.MainJumpEdges)
            {
                float nearest = float.MaxValue;
                float landingY = 0f;
                foreach (Vector2[] deck in course.MainDecks)
                {
                    foreach (Vector2 point in deck)
                    {
                        if (point.x <= lip.x + 0.35f) continue;
                        if (point.x - lip.x < nearest)
                        {
                            nearest = point.x - lip.x;
                            landingY = point.y;
                        }
                    }
                }

                // 唇口正后方 1.2 m 内还有同一高度的屋面 = 这里根本不是断口，跳跃金标是失效的。
                if (nearest < 1.2f && Mathf.Abs(landingY - lip.y) < 0.9f)
                {
                    stale++;
                    if (stale <= 4)
                        report.Error($"stale jump marker at x={lip.x:0.0}: roof is continuous, " +
                            "but HazardEdge / gold tag / landing are still registered");
                }
            }

            if (stale > 4) report.Error($"... and {stale - 4} more stale jump markers");

            foreach (Vector2 landing in course.Landings)
            {
                if (landing.x > course.Finish.x + 0.5f || landing.x < 0f)
                    report.Error($"landing x={landing.x:0.0} is outside the route");
            }
        }

        private static int MeasureFlat(CampaignTrackCourse course, out float longestRun, out int longRuns)
        {
            double flat = 0;
            double total = 0;
            longestRun = 0f;
            longRuns = 0;
            foreach (Vector2[] deck in course.MainDecks)
            {
                float run = 0f;
                for (int k = 1; k < deck.Length; k++)
                {
                    float dx = Mathf.Abs(deck[k].x - deck[k - 1].x);
                    if (dx < 1e-5f) continue;
                    float grade = Mathf.Abs(deck[k].y - deck[k - 1].y) / dx;
                    total += dx;
                    if (grade < FlatGrade)
                    {
                        flat += dx;
                        run += dx;
                        if (run > longestRun) longestRun = run;
                    }
                    else
                    {
                        if (run >= LongFlat) longRuns++;
                        run = 0f;
                    }
                }

                if (run >= LongFlat) longRuns++;
            }

            return total <= 1.0 ? 0 : Mathf.RoundToInt((float)(flat / total * 100.0));
        }

        /// <summary>烘焙后的资源检查：机关数量、缺失脚本、空引用、材质/精灵复用。</summary>
        private static string AuditPrefabs()
        {
            var log = new StringBuilder();
            var materials = new HashSet<Material>();
            var sprites = new HashSet<Sprite>();
            int materialRefs = 0;
            int spriteRefs = 0;

            foreach (string path in StagePrefabPaths())
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    log.Append("  missing prefab ").Append(path).Append('\n');
                    continue;
                }

                int missing = 0;
                int nullRef = 0;
                var counts = new Dictionary<string, int>();
                foreach (Component component in prefab.GetComponentsInChildren<Component>(true))
                {
                    if (component == null)
                    {
                        missing++;
                        continue;
                    }

                    string name = component.GetType().Name;
                    if (name.StartsWith("Rooftop", StringComparison.Ordinal) && name != "RooftopRun")
                    {
                        counts.TryGetValue(name, out int value);
                        counts[name] = value + 1;
                    }

                    if (component is RooftopLoopTrack loop)
                    {
                        var data = new SerializedObject(loop);
                        if (data.FindProperty("risingArc").objectReferenceValue == null ||
                            data.FindProperty("returnArc").objectReferenceValue == null) nullRef++;
                    }
                    else if (component is RooftopBrakeBridge bridge)
                    {
                        var data = new SerializedObject(bridge);
                        if (data.FindProperty("bridge").objectReferenceValue == null) nullRef++;
                    }
                    else if (component is RooftopBreakawayDeck deck)
                    {
                        var data = new SerializedObject(deck);
                        if (data.FindProperty("floor").objectReferenceValue == null) nullRef++;
                    }
                    else if (component is RooftopMaintenanceTrolley trolley)
                    {
                        var data = new SerializedObject(trolley);
                        if (data.FindProperty("vehicle").objectReferenceValue == null) nullRef++;
                    }
                }

                foreach (SpriteRenderer renderer in prefab.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (renderer.sprite != null)
                    {
                        sprites.Add(renderer.sprite);
                        spriteRefs++;
                    }

                    if (renderer.sharedMaterial != null)
                    {
                        materials.Add(renderer.sharedMaterial);
                        materialRefs++;
                    }
                }

                string top = string.Join(" ", counts.OrderByDescending(pair => pair.Value).Take(5)
                    .Select(pair => pair.Key.Replace("Rooftop", "") + "=" + pair.Value));
                log.Append("  ").Append(System.IO.Path.GetFileNameWithoutExtension(path).PadRight(20))
                    .Append(top);
                if (missing > 0) log.Append("  MISSING=").Append(missing);
                if (nullRef > 0) log.Append("  NULLREF=").Append(nullRef);
                log.Append('\n');
            }

            log.Append($"  sprite refs={spriteRefs} distinct={sprites.Count}")
                .Append($"  material refs={materialRefs} distinct={materials.Count}\n");
            if (materialRefs > 0 && materials.Count > materialRefs / 4)
                log.Append("  WARN: materials are not well shared\n");
            return log.ToString();
        }

        private static IEnumerable<string> StagePrefabPaths()
        {
            yield return StageFolder + "01_FIRSTPUSH.prefab";
            yield return StageFolder + "02_RAILSCHOOL.prefab";
            yield return StageFolder + "03_ROOFTOPSTEPS.prefab";
            yield return StageFolder + "04_MORNINGCIRCUIT.prefab";
            yield return StageFolder + "05_LOADINGDOCKS.prefab";
            yield return StageFolder + "06_CRANEYARD.prefab";
            yield return StageFolder + "07_SCAFFOLDLINE.prefab";
            yield return StageFolder + "08_SHIFTCHANGE.prefab";
            yield return StageFolder + "09_WATERFRONT.prefab";
            yield return StageFolder + "10_BREAKWATER.prefab";
            yield return StageFolder + "11_CONTAINERROOFS.prefab";
            yield return StageFolder + "12_HARBORCIRCUIT.prefab";
            yield return StageFolder + "13_AMBERLINE.prefab";
            yield return StageFolder + "14_SUNSETRELAY.prefab";
            yield return StageFolder + "15_LONGSHADOWS.prefab";
        }
    }
}
