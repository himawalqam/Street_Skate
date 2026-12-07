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
            for (int stage = 0; stage < RooftopCampaign.PublishedStageCount; stage++)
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
                int mechanismCount = root.GetComponentsInChildren<RooftopMechanism>(true).Length;
                report.Summary.Append($"S{stage + 1:00} old={CampaignStageTuning.OriginalSpan(stage),8:0.00}m")
                    .Append($" new={span,8:0.00}m")
                    .Append($" authored={course.AuthoredEndX - 2.4f,7:0} synth={course.Finish.x - course.AuthoredEndX,7:0}")
                    .Append($" flat={MeasureFlat(course, out float longestRun, out int longRuns),2:0}%")
                    .Append($" longestFlat={longestRun,3:0}m longRuns={longRuns,2}")
                    .Append($" checkpoints={course.Checkpoints.Count,2} mechanisms={mechanismCount,3}")
                    .Append($" features={course.FlatFeatureAnchors.Count}");

                if (float.IsNaN(span) || float.IsInfinity(span) || span <= 60f)
                    report.Error($"invalid route length {span:0.00}");
                if (Mathf.Abs(span - CampaignTrackCourse.PlannedSpans[stage]) > 0.05f)
                    report.Error($"route length {span:0.00} differs from its original span");
                if (course.ModuleKinds.Count == 0)
                    report.Error("no explicit module plan");
                if (course.UnconsumedSplicePlans != 0)
                    report.Error($"{course.UnconsumedSplicePlans} unconsumed hook plans");

                int coverage = MeasureGameplay(course, out float longestGap, out float gapX);
                float budget = stage <= 3 ? 20f : stage <= 7 ? 18f : stage <= 11 ? 16f : 14f;
                report.Summary.Append($"\n    modules={course.ModuleKinds.Count,2}")
                    .Append($" distinctKinds={course.ModuleKinds.Distinct().Count(),2}")
                    .Append($" gameplay≈{coverage,2}% longestNoPlay={longestGap,3:0}m@{gapX,5:0}")
                    .Append($" hooksLeft={course.UnconsumedSplicePlans}")
                    .Append($"\n    seq={string.Join(">", course.ModuleKinds.Select(Abbrev))}\n");
                if (longestGap > budget)
                    report.Warn($"longest no-gameplay run {longestGap:0}m at x={gapX:0} exceeds the {budget:0}m design target");
                if (coverage < 70)
                    report.Warn($"gameplay coverage estimate {coverage}% is below the design target");
                CheckModuleCombination(course, report);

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

            // 挂钩单独生成地面，只有挂钩接回主路的接缝可豁免普通断口的落点检查。
            for (int i = 1; i < decks.Count; i++)
            {
                float previousEnd = decks[i - 1][decks[i - 1].Length - 1].x;
                float start = decks[i][0].x;
                float gap = start - previousEnd;
                if (gap > 3f && !course.IsStreetLineRejoin(start))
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

        /// <summary>
        /// 按显式模块记录的有效玩法区间估算覆盖率（重叠区间去重），并找出最长的无玩法路段与位置。
        /// 这是静态估算，不是实机通关验证；必要助跑 / 落地区已由模块记录排除。
        /// </summary>
        private static int MeasureGameplay(CampaignTrackCourse course, out float longestGap, out float gapX)
        {
            // 终点缓冲（FinishRhythm 12–16 m + runout 6 m + finishOffset 3.5 m）属于必要安全区，
            // 不计入「最长无挑战路段」，也不摊薄覆盖率。
            float playableEnd = Mathf.Max(2.4f, course.Finish.x - 26f);
            var windows = new List<(float from, float to)>();
            foreach (var window in course.GameplayWindows)
            {
                float from = Mathf.Max(window.from, 2.4f);
                float to = Mathf.Min(window.to, playableEnd);
                if (to > from) windows.Add((from, to));
            }
            windows.Sort((a, b) => a.from.CompareTo(b.from));
            var merged = new List<(float from, float to)>();
            foreach (var window in windows)
            {
                if (merged.Count > 0 && window.from <= merged[merged.Count - 1].to)
                {
                    var last = merged[merged.Count - 1];
                    merged[merged.Count - 1] = (last.from, Mathf.Max(last.to, window.to));
                }
                else merged.Add(window);
            }

            double covered = 0;
            foreach (var window in merged) covered += window.to - window.from;

            longestGap = 0f;
            gapX = 2.4f;
            float cursor = 2.4f;
            foreach (var window in merged)
            {
                if (window.from - cursor > longestGap)
                {
                    longestGap = window.from - cursor;
                    gapX = cursor;
                }
                cursor = Mathf.Max(cursor, window.to);
            }
            if (playableEnd - cursor > longestGap)
            {
                longestGap = playableEnd - cursor;
                gapX = cursor;
            }

            float total = playableEnd - 2.4f;
            return total <= 1f ? 0 : Mathf.Clamp(Mathf.RoundToInt((float)(covered / total * 100.0)), 0, 100);
        }

        private static string Abbrev(string kind) => kind switch
        {
            "ArcBuilding" => "A", "WindBuilding" => "W", "SpringTower" => "S", "SpringDraft" => "SD",
            "BoostLoopBowl" => "B", "GravityLoopDrop" => "G", "RailRelay" => "R", "RailPractice" => "F",
            "MovingSpan" => "M", "CrackedRun" => "C", "PatrolLane" => "P", "DuctLaunch" => "D",
            "BrakeBridgeLane" => "T", "WallKicker" => "K", "PracticeHook" => "H",
            "WindSpring" => "WS", "WindHook" => "WH", "SpringHook" => "SH",
            "WindRail" => "WR", "SpringRail" => "SR", "LiftRail" => "LR",
            "TutorialRoofs" => "TR", "DuctLift" => "DL", "CrackedWind" => "CW",
            "CrownedHookLoop" => "H", "PracticeInterlock" => "E", "SimpleJump" => "J", "QuickOpener" => "Q",
            _ => kind
        };

        /// <summary>不合理重复组合：相邻同型、单关同型出现超过两次。</summary>
        private static void CheckModuleCombination(CampaignTrackCourse course, Report report)
        {
            var kinds = course.ModuleKinds;
            for (int i = 1; i < kinds.Count; i++)
                if (kinds[i] == kinds[i - 1])
                    report.Warn($"adjacent duplicate module {kinds[i]} at #{i + 1}");
            foreach (var group in kinds.GroupBy(kind => kind).Where(group => group.Count() > 2))
                report.Warn($"module {group.Key} repeats {group.Count()} times in one stage");
        }

        /// <summary>烘焙后的资源检查：机关数量、缺失脚本、空引用、材质/精灵复用、实际预警攻击。</summary>
        private static string AuditPrefabs()
        {
            var log = new StringBuilder();
            var materials = new HashSet<Material>();
            var sprites = new HashSet<Sprite>();
            int materialRefs = 0;
            int spriteRefs = 0;

            foreach (string path in CampaignStageAssets.Paths())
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

                // 实际预警攻击类型与数量：以烘焙后 Prefab 里的 HazardTrigger 配置为准，
                // 不在攻击尚未生成时输出虚假的覆盖率。
                var attacks = new Dictionary<string, int>();
                foreach (HazardTrigger trigger in prefab.GetComponentsInChildren<HazardTrigger>(true))
                {
                    var triggerData = new SerializedObject(trigger);
                    SerializedProperty entries = triggerData.FindProperty("attacks");
                    for (int i = 0; i < entries.arraySize; i++)
                    {
                        var hazard = entries.GetArrayElementAtIndex(i).FindPropertyRelative("hazard").objectReferenceValue;
                        if (hazard == null) { nullRef++; continue; }
                        string type = hazard.GetType().Name;
                        attacks.TryGetValue(type, out int value);
                        attacks[type] = value + 1;
                    }
                }

                string top = string.Join(" ", counts.OrderByDescending(pair => pair.Value).Take(5)
                    .Select(pair => pair.Key.Replace("Rooftop", "") + "=" + pair.Value));
                log.Append("  ").Append(System.IO.Path.GetFileNameWithoutExtension(path).PadRight(20))
                    .Append(top);
                if (missing > 0) log.Append("  MISSING=").Append(missing);
                if (nullRef > 0) log.Append("  NULLREF=").Append(nullRef);
                log.Append("  attacks=").Append(attacks.Count == 0 ? "none" :
                    string.Join(",", attacks.OrderBy(pair => pair.Key).Select(pair => pair.Key.Replace("Hazard", "") + "x" + pair.Value)));
                log.Append('\n');
            }

            log.Append($"  sprite refs={spriteRefs} distinct={sprites.Count}")
                .Append($"  material refs={materialRefs} distinct={materials.Count}\n");
            if (materialRefs > 0 && materials.Count > materialRefs / 4)
                log.Append("  WARN: materials are not well shared\n");
            return log.ToString();
        }

    }
}
