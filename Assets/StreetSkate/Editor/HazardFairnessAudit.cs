using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StreetSkate.Editor
{
    /// <summary>
    /// 开发期专用的机关判定检查工具。本文件位于 Editor 目录，只编译进
    /// Assembly-CSharp-Editor，不会进入 WebGL 或任何正式构建。
    /// 所有输出都由菜单动作一次性产生，不在 Update / Scene GUI 里持续打日志。
    /// </summary>
    [InitializeOnLoad]
    internal static class HazardFairnessAudit
    {
        private const string StageFolder = "Assets/Scenes/Stages";
        private const string ReportPath = "Docs/HazardFairnessScan.md";
        private const string OverlayKey = "StreetSkate.HazardFairness.Overlay";

        // 与 RooftopSkater.TopSpeed 保持一致；仅用于静态估算，不是运行时速度修改。
        private const float CruiseSpeed = 14.66f;
        private const float StanceSwitchSeconds = 0.42f;
        private const float MaxJumpSpan = 11.2f;

        private enum Action { Crouch, Jump, Timing, Unknown }

        private struct Encounter
        {
            public string Stage;
            public string Wave;
            public Action Action;
            public string Hazard;
            public float X;
            public float Start;      // 必须执行躲避动作的执行窗口
            public float End;
            public float WarnStart;  // 预警开始位置（仅用于明细，不参与冲突判定）
            public float HitStart;   // 伤害核心估计位置
            public float HitEnd;
            public string Detail;
        }

        private struct Duct
        {
            public float Start;
            public float End;
            public float SafeHeight;
            public string Name;
        }

        private static bool OverlayEnabled => EditorPrefs.GetBool(OverlayKey, false);

        static HazardFairnessAudit()
        {
            SceneView.duringSceneGui -= OnSceneGui;
            if (OverlayEnabled) SceneView.duringSceneGui += OnSceneGui;
        }

        [MenuItem("Tools/Street Skate/Hazard Fairness/Toggle Debug Overlay")]
        private static void ToggleOverlay()
        {
            bool next = !OverlayEnabled;
            EditorPrefs.SetBool(OverlayKey, next);
            SceneView.duringSceneGui -= OnSceneGui;
            if (next) SceneView.duringSceneGui += OnSceneGui;
            SceneView.RepaintAll();
            Debug.Log($"[HazardFairness] Debug overlay {(next ? "ON" : "OFF")} (Editor only).");
        }

        [MenuItem("Tools/Street Skate/Hazard Fairness/Scan All Stages")]
        private static void ScanAllStages()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[HazardFairness] Please stop Play Mode before scanning.");
                return;
            }

            string[] paths = AssetDatabase.FindAssets("t:Scene", new[] { StageFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var report = new StringBuilder();
            report.AppendLine("# 《禁忌力学》机关判定静态扫描");
            report.AppendLine();
            report.AppendLine($"- 扫描时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            report.AppendLine($"- 正式关卡数：{paths.Length}");
            report.AppendLine($"- 估算巡航速度：{CruiseSpeed.ToString("F2", CultureInfo.InvariantCulture)} m/s（TopSpeed，未修改游戏速度）");
            report.AppendLine($"- 姿态切换估算：{StanceSwitchSeconds.ToString("F2", CultureInfo.InvariantCulture)} s ≈ {(CruiseSpeed * StanceSwitchSeconds).ToString("F1", CultureInfo.InvariantCulture)} m");
            report.AppendLine($"- 满蓄跳跃跨距上限：{MaxJumpSpan.ToString("F1", CultureInfo.InvariantCulture)} m");
            report.AppendLine("- 说明：encounterX = Wave 根物体 X + encounterOffset；动作窗口由预警时间、flightLead、持续时间与速度估算，属静态推断，不等于实际命中点。");
            report.AppendLine();
            report.AppendLine("| 关卡 | 波次 | 攻击 | 低空通道 | 断口 | 疑似冲突 |");
            report.AppendLine("|---|---:|---:|---:|---:|---:|");

            int totalIssues = 0;
            var allIssues = new List<string>();
            foreach (string path in paths)
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    var (row, issues, notes) = ScanStage(scene);
                    report.AppendLine(row);
                    totalIssues += issues.Count;
                    allIssues.AddRange(issues);
                    if (notes.Count > 0)
                    {
                        report.AppendLine();
                        report.AppendLine($"### {Path.GetFileNameWithoutExtension(path)} 明细");
                        foreach (string note in notes.Take(40)) report.AppendLine($"- {note}");
                        if (notes.Count > 40) report.AppendLine($"- …另有 {notes.Count - 40} 条，见 Console 摘要");
                    }
                }
                finally
                {
                    if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
                }
            }

            report.AppendLine();
            report.AppendLine($"## 疑似无解 / 需复核组合（{totalIssues} 条）");
            report.AppendLine();
            if (totalIssues == 0) report.AppendLine("- 静态检查未发现互斥动作重叠。仍需 Play Mode 复核。");
            foreach (string issue in allIssues) report.AppendLine($"- {issue}");

            string full = Path.Combine(Directory.GetCurrentDirectory(), ReportPath);
            Directory.CreateDirectory(Path.GetDirectoryName(full) ?? ".");
            File.WriteAllText(full, report.ToString(), new UTF8Encoding(false));
            Debug.Log($"[HazardFairness] Scanned {paths.Length} stages, {totalIssues} potential conflicts. Report: {ReportPath}");
            AssetDatabase.Refresh();
        }

        private static (string row, List<string> issues, List<string> notes) ScanStage(Scene scene)
        {
            string stage = scene.name;
            GameObject[] roots = scene.GetRootGameObjects();
            var all = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();

            var triggers = all.Select(t => t.GetComponent<HazardTrigger>()).Where(c => c != null).ToArray();
            var ducts = all.Select(t => t.GetComponent<RooftopCrouchDuct>()).Where(c => c != null).Distinct().ToArray();
            var encounters = new List<Encounter>();
            var ductRanges = new List<Duct>();
            var notes = new List<string>();

            foreach (RooftopCrouchDuct duct in ducts)
            {
                var data = new SerializedObject(duct);
                float length = data.FindProperty("length").floatValue;
                float x = duct.transform.position.x;
                float safe = duct.DebugSafeHeight;
                ductRanges.Add(new Duct { Start = x, End = x + length, SafeHeight = safe, Name = duct.name });
                notes.Add($"低空通道 {duct.name} x={x:F2}..{x + length:F2} 长={length:F2} 安全高度={safe:F2}");
            }

            int attackCount = 0;
            foreach (HazardTrigger trigger in triggers)
            {
                var data = new SerializedObject(trigger);
                SerializedProperty steps = data.FindProperty("attacks");
                if (steps == null) continue;
                for (int i = 0; i < steps.arraySize; i++)
                {
                    SerializedProperty step = steps.GetArrayElementAtIndex(i);
                    HazardBase hazard = step.FindPropertyRelative("hazard").objectReferenceValue as HazardBase;
                    if (hazard == null) continue;
                    attackCount++;

                    float offset = step.FindPropertyRelative("encounterOffset").floatValue;
                    float lead = step.FindPropertyRelative("flightLead").floatValue;
                    float x = trigger.transform.position.x + offset;
                    Action action = Classify(hazard, out string detail);
                    float warning = hazard.DebugWarningTime;
                    float active = hazard.DebugActiveTime;
                    // 预警期间玩家仍有反应余量，不能把整段预警算成"必须执行动作"的区间。
                    float warnStart = x - CruiseSpeed * (warning + lead);
                    float start = x - CruiseSpeed * 0.30f - 2f;
                    float end = x + CruiseSpeed * Mathf.Min(active, 0.5f) + 2.5f;
                    float hitStart = x - 3.5f;
                    float hitEnd = x + 3.5f;
                    var encounter = new Encounter
                    {
                        Stage = stage, Wave = trigger.name, Action = action,
                        Hazard = hazard.GetType().Name, X = x, Start = start, End = end,
                        WarnStart = warnStart, HitStart = hitStart, HitEnd = hitEnd, Detail = detail
                    };
                    encounters.Add(encounter);
                    notes.Add($"攻击 {trigger.name}#{i + 1} {hazard.GetType().Name} x={x:F2} 动作={action} 执行窗口={start:F2}..{end:F2} 预警起点={warnStart:F2} 预警={warning:F2}s 持续={active:F2}s lead={lead:F2} {detail}");
                }
            }

            // 装饰物上的意外碰撞体：Cable terminal / Crane boom / Steam manifold 等只应是 SpriteRenderer。
            foreach (Transform t in all)
            {
                if (!t.name.Contains("terminal") && !t.name.Contains("boom") && !t.name.Contains("manifold")) continue;
                foreach (Collider2D collider in t.GetComponents<Collider2D>())
                    notes.Add($"额外碰撞体：{t.name} @ x={t.position.x:F2} 含 {collider.GetType().Name} isTrigger={collider.isTrigger} enabled={collider.enabled}");
            }

            // 波次根物体位置 ≠ 实际命中位置：把 encounterOffset、预警起点与通道区间并列输出。
            foreach (Duct duct in ductRanges)
            {
                foreach (HazardTrigger trigger in triggers)
                {
                    float arm = trigger.transform.position.x;
                    if (arm < duct.Start - 45f || arm > duct.End + 3f) continue;
                    var data = new SerializedObject(trigger);
                    SerializedProperty steps = data.FindProperty("attacks");
                    if (steps == null) continue;
                    var parts = new List<string>();
                    for (int i = 0; i < steps.arraySize; i++)
                    {
                        SerializedProperty step = steps.GetArrayElementAtIndex(i);
                        HazardBase hazard = step.FindPropertyRelative("hazard").objectReferenceValue as HazardBase;
                        if (hazard == null) continue;
                        float offset = step.FindPropertyRelative("encounterOffset").floatValue;
                        float lead = step.FindPropertyRelative("flightLead").floatValue;
                        float x = arm + offset;
                        float warn = x - CruiseSpeed * (hazard.DebugWarningTime + lead);
                        parts.Add($"#{i + 1} +{offset:F1}→x={x:F2} 预警@{warn:F2}");
                    }
                    notes.Add($"通道 x={duct.Start:F2}..{duct.End:F2} 邻近波次 {trigger.name} ArmX={arm:F2} ⇒ {string.Join("；", parts)}");
                }
            }

            // 收集能改变跳跃包络或提供衔接的机制，避免把"有桥/弹射板/磨栏"的间隔当成裸断口。
            var connectors = new List<(float x, string name)>();
            foreach (Transform t in all)
            {
                foreach (MonoBehaviour behaviour in t.GetComponents<MonoBehaviour>())
                {
                    if (behaviour == null) continue;
                    string type = behaviour.GetType().Name;
                    if (type.Contains("Spring") || type.Contains("Bridge") || type.Contains("Grind") ||
                        type.Contains("Relay") || type.Contains("Updraft") || type.Contains("Counterweight") ||
                        type.Contains("Lift") || type.Contains("WallTrack") || type.Contains("LoopTrack") ||
                        type.Contains("Gate") || type.Contains("Trolley") || type.Contains("LandingSwitch"))
                        connectors.Add((t.position.x, type));
                }
            }

            List<(float start, float end)> gaps = FindGaps(all, notes);
            foreach (var gap in gaps)
            {
                var bridges = connectors.Where(c => c.x >= gap.start - 9f && c.x <= gap.end + 4f)
                    .Select(c => c.name).Distinct().ToArray();
                float width = gap.end - gap.start;
                if (bridges.Length > 0)
                    notes.Add($"断口 x={gap.start:F2}..{gap.end:F2} 宽={width:F2}m 由 {string.Join("/", bridges)} 衔接（不按裸跳跃跨度判定）");
                else if (width > MaxJumpSpan)
                    notes.Add($"异常断口 x={gap.start:F2}..{gap.end:F2} 宽={width:F2}m 超过满蓄跨距 {MaxJumpSpan:F1}m 且未发现衔接机制，需复核");
                else if (width >= 4f)
                    notes.Add($"需起跳断口 x={gap.start:F2}..{gap.end:F2} 宽={width:F2}m");
                else
                    notes.Add($"小间隔 x={gap.start:F2}..{gap.end:F2} 宽={width:F2}m（高速可直接滑过，不要求起跳）");
            }

            var issues = new List<string>();
            var movements = encounters.OrderBy(e => e.X).ToList();

            // 断口落点是否落在某个攻击的动作窗口内（落地即被命中的风险）。
            foreach (var gap in gaps)
            {
                if (connectors.Any(c => c.x >= gap.start - 9f && c.x <= gap.end + 4f)) continue;
                float landing = gap.end;
                foreach (Encounter e in movements)
                {
                    // 只有落在伤害核心估计区、且要求互斥动作的攻击才算高风险。
                    if (e.Action != Action.Jump && e.Action != Action.Crouch) continue;
                    if (landing < e.HitStart || landing > e.HitEnd) continue;
                    issues.Add($"{stage}: 断口 x={gap.start:F2}..{gap.end:F2} 的落点 x={landing:F2} 落在 {e.Wave}/{e.Hazard} 伤害核心估计区 {e.HitStart:F2}..{e.HitEnd:F2}（{e.Action}），可能落地即命中");
                }
            }

            for (int i = 0; i < movements.Count - 1; i++)
            {
                float spacing = movements[i + 1].X - movements[i].X;
                if (spacing < CruiseSpeed * 0.45f)
                    notes.Add($"攻击间距偏小 x={movements[i].X:F2}→{movements[i + 1].X:F2} 仅 {spacing:F2}m");
            }

            foreach (Duct duct in ductRanges)
            {
                foreach (Encounter e in movements)
                {
                    if (e.Action != Action.Jump) continue;
                    if (e.Start > duct.End + 1.5f || e.End < duct.Start - 1.5f) continue;
                    issues.Add($"{stage}: 必须下蹲的低空通道 x={duct.Start:F2}..{duct.End:F2}（安全高度 {duct.SafeHeight:F2}）与必须跳跃的 {e.Hazard} @ {e.Wave} x={e.X:F2} 动作窗口 {e.Start:F2}..{e.End:F2} 重叠");
                }

                foreach (var gap in gaps)
                {
                    float distance = gap.start - duct.End;
                    if (distance < 0f || distance > CruiseSpeed * 0.6f) continue;
                    if (connectors.Any(c => c.x >= gap.start - 9f && c.x <= gap.end + 4f)) continue;
                    // 小于 4m 的间隔高速下可直接滑过，不构成"必须起跳的断口"。
                    if (gap.end - gap.start < 4f) continue;
                    issues.Add($"{stage}: 低空通道末端 x={duct.End:F2} 距需起跳断口起点 x={gap.start:F2} 仅 {distance:F2}m（断口宽 {gap.end - gap.start:F2}m），来不及起跳（需 ≥{(CruiseSpeed * 0.6f):F1}m）");
                }

            }

            // 相邻互斥动作：下蹲 ↔ 跳跃之间的可用距离不足以完成姿态切换 + 落地恢复。
            for (int i = 0; i < movements.Count - 1; i++)
            {
                Encounter a = movements[i], b = movements[i + 1];
                if (a.Action != Action.Crouch && a.Action != Action.Jump) continue;
                if (b.Action != Action.Crouch && b.Action != Action.Jump) continue;
                if (a.Action == b.Action) continue;
                float room = b.X - a.X;
                float required = CruiseSpeed * (StanceSwitchSeconds + 0.25f);
                if (room < required)
                    issues.Add($"{stage}: {a.Action}→{b.Action} 互斥动作间距仅 {room:F2}m（x={a.X:F2}→{b.X:F2}），低于姿态切换需求 {required:F1}m");
            }

            // 高密度预警重叠：局部 8m 内出现 3 组以上且动作互斥的攻击。
            for (int i = 0; i < movements.Count; i++)
            {
                if (i > 0 && movements[i].X - movements[i - 1].X < 8f) continue;
                var group = movements.Where(e => Mathf.Abs(e.X - movements[i].X) < 8f &&
                    (e.Action == Action.Crouch || e.Action == Action.Jump)).ToList();
                if (group.Count < 3) continue;
                if (group.Select(e => e.Action).Distinct().Count() < 2) continue;
                issues.Add($"{stage}: x≈{movements[i].X:F2} 附近 8m 内 {group.Count} 组攻击且动作互斥（{string.Join("/", group.Select(g => g.Action))}）");
            }

            string row = $"| {stage} | {triggers.Length} | {attackCount} | {ductRanges.Count} | {gaps.Count} | {issues.Count} |";
            return (row, issues, notes);
        }

        private static Action Classify(HazardBase hazard, out string detail)
        {
            var data = new SerializedObject(hazard);
            SerializedProperty startsHigh = data.FindProperty("startsHigh");
            bool high = startsHigh != null && startsHigh.boolValue;
            switch (hazard.GetType().Name)
            {
                case "SkateboardHazard":
                    detail = $"startsHigh={high}";
                    return high ? Action.Crouch : Action.Jump;
                case "ElectricArcHazard":
                    float low = data.FindProperty("lowHeight")?.floatValue ?? 0f;
                    float hi = data.FindProperty("highHeight")?.floatValue ?? 0f;
                    detail = $"startsHigh={high} low={low:F2} high={hi:F2} damageCore={hazard.DebugDamageArea.size.ToString("F2")}";
                    return high ? Action.Crouch : Action.Jump;
                case "FallingObjectHazard":
                    detail = "落地坠物";
                    return Action.Timing;
                case "CraneHazard":
                    detail = "横扫吊载";
                    return Action.Timing;
                case "SteamHazard":
                    detail = "竖向蒸汽";
                    return Action.Timing;
                default:
                    detail = "未分类";
                    return Action.Unknown;
            }
        }

        private static List<(float start, float end)> FindGaps(Transform[] all, List<string> notes)
        {
            // 按高度分桶，避免把上下层屋顶 / 桥 / 坡道混成同一个平面而产生假断口。
            var buckets = new Dictionary<int, List<(float start, float end)>>();
            foreach (Transform t in all)
            {
                string name = t.name.ToLowerInvariant();
                if (!name.Contains("deck") && !name.Contains("roof")) continue;
                if (name.Contains("bridge") || name.Contains("ramp") || name.Contains("grind") ||
                    name.Contains("rail") || name.Contains("spring") || name.Contains("timed") ||
                    name.Contains("wall") || name.Contains("loop")) continue;
                var edge = t.GetComponent<EdgeCollider2D>();
                if (edge == null || edge.points.Length < 2) continue;

                float min = float.PositiveInfinity, max = float.NegativeInfinity, sumY = 0f;
                foreach (Vector2 point in edge.points)
                {
                    Vector3 world = t.TransformPoint(point);
                    min = Mathf.Min(min, world.x);
                    max = Mathf.Max(max, world.x);
                    sumY += world.y;
                }
                if (max - min <= 2f) continue;
                int bucket = Mathf.RoundToInt(sumY / edge.points.Length / 1.5f);
                if (!buckets.TryGetValue(bucket, out var spans))
                {
                    spans = new List<(float start, float end)>();
                    buckets[bucket] = spans;
                }
                spans.Add((min, max));
            }

            var gaps = new List<(float start, float end)>();
            foreach (var spans in buckets.Values)
            {
                spans.Sort((a, b) => a.start.CompareTo(b.start));
                var merged = new List<(float start, float end)>();
                foreach (var span in spans)
                {
                    if (merged.Count > 0 && span.start <= merged[merged.Count - 1].end + 0.35f)
                    {
                        var last = merged[merged.Count - 1];
                        merged[merged.Count - 1] = (last.start, Mathf.Max(last.end, span.end));
                    }
                    else merged.Add(span);
                }
                for (int i = 0; i < merged.Count - 1; i++)
                {
                    float width = merged[i + 1].start - merged[i].end;
                    if (width > 0.8f && width < 60f) gaps.Add((merged[i].end, merged[i + 1].start));
                }
            }
            return gaps;
        }

        private const float DuctLift = 0.52f;        // 通道下沿 0.87 → 1.39，配合容差得安全高度 1.45
        private const float RunwayShorten = 8f;     // 出口跑道 1.55 → 9.55m
        private const float RequiredRunway = 8.8f;
        private const float FairHighArc = 1.85f;

        [MenuItem("Tools/Street Skate/Hazard Fairness/Apply Stage Fixes")]
        private static void ApplyStageFixes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[HazardFairness] Please stop Play Mode before applying fixes.");
                return;
            }

            string currentPath = SceneManager.GetActiveScene().path;
            string[] paths = AssetDatabase.FindAssets("t:Scene", new[] { StageFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var log = new StringBuilder();
            log.AppendLine("# 《禁忌力学》关卡定点修复日志");
            log.AppendLine();
            log.AppendLine($"- 执行时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            log.AppendLine($"- 通道天花板抬升 +{DuctLift:F2}m（安全高度 0.93 → ≈1.45m，站立 2.04 撞、下蹲 1.22 通过）");
            log.AppendLine($"- 出口跑道不足的通道缩短 {RunwayShorten:F1}m（视觉 sprite 同步缩放）");
            log.AppendLine($"- 高位电弧 highHeight 2.44 → {FairHighArc:F2}（站立命中、下蹲可过）");
            log.AppendLine();

            int lifted = 0, shortened = 0, arcs = 0, stages = 0;
            foreach (string path in paths)
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var all = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                var gaps = FindGaps(all, new List<string>());
                var connectors = new List<(float x, string name)>();
                foreach (Transform t in all)
                {
                    foreach (MonoBehaviour behaviour in t.GetComponents<MonoBehaviour>())
                    {
                        if (behaviour == null) continue;
                        string type = behaviour.GetType().Name;
                        if (type.Contains("Spring") || type.Contains("Bridge") || type.Contains("Grind") ||
                            type.Contains("Relay") || type.Contains("Updraft") || type.Contains("Counterweight") ||
                            type.Contains("Lift") || type.Contains("WallTrack") || type.Contains("LoopTrack"))
                            connectors.Add((t.position.x, type));
                    }
                }

                bool dirty = false;
                foreach (RooftopCrouchDuct duct in all.Select(t => t.GetComponent<RooftopCrouchDuct>())
                    .Where(c => c != null).Distinct())
                {
                    var data = new SerializedObject(duct);
                    float length = data.FindProperty("length").floatValue;
                    SpriteRenderer sprite = duct.GetComponentsInChildren<SpriteRenderer>(true)
                        .FirstOrDefault(s => s.name == "Crouch duct");
                    float x = duct.transform.position.x;

                    if (sprite != null && duct.DebugSafeHeight < 1.30f)
                    {
                        Transform t = sprite.transform;
                        t.localPosition = new Vector3(t.localPosition.x, t.localPosition.y + DuctLift, t.localPosition.z);
                        dirty = true;
                        lifted++;
                        log.AppendLine($"- {scene.name}: {duct.name} x={x:F2} 天花板 +{DuctLift:F2}m → 安全高度 {duct.DebugSafeHeight:F2}m");
                    }

                    float nearestGap = float.PositiveInfinity;
                    foreach (var gap in gaps)
                    {
                        float distance = gap.start - (x + length);
                        if (distance < 0f || distance >= RequiredRunway || gap.end - gap.start < 4f) continue;
                        if (connectors.Any(c => c.x >= gap.start - 9f && c.x <= gap.end + 4f)) continue;
                        nearestGap = Mathf.Min(nearestGap, distance);
                    }
                    if (float.IsPositiveInfinity(nearestGap) || length <= 0.5f || sprite == null) continue;

                    // 按实际缺口计算，而不是固定缩短量；重复执行时缺口已消失，天然幂等。
                    float need = RequiredRunway + 0.3f - nearestGap;
                    float nextLength = Mathf.Max(3f, length - need);
                    float gained = length - nextLength;
                    // 通道太短时单纯缩短无法凑够跑道，再整体前移补齐（入口仍保留 ≥7m 平地）。
                    float shift = Mathf.Max(0f, need - gained);
                    float ratio = nextLength / length;
                    data.FindProperty("length").floatValue = nextLength;
                    data.ApplyModifiedPropertiesWithoutUndo();
                    Transform art = sprite.transform;
                    if (sprite.drawMode == SpriteDrawMode.Simple)
                        art.localScale = new Vector3(art.localScale.x * ratio, art.localScale.y, art.localScale.z);
                    else
                        sprite.size = new Vector2(sprite.size.x * ratio, sprite.size.y);
                    art.localPosition = new Vector3(nextLength * 0.5f, art.localPosition.y, art.localPosition.z);
                    if (shift > 0f) duct.transform.position += Vector3.left * shift;
                    dirty = true;
                    shortened++;
                    log.AppendLine($"- {scene.name}: {duct.name} x={x:F2} 出口紧邻需起跳断口，length {length:F2}→{nextLength:F2}m，前移 {shift:F2}m（跑道 {nearestGap:F2}→{(nearestGap + gained + shift):F2}m）");
                }

                foreach (ElectricArcHazard arc in all.Select(t => t.GetComponent<ElectricArcHazard>())
                    .Where(c => c != null).Distinct())
                {
                    var data = new SerializedObject(arc);
                    SerializedProperty high = data.FindProperty("highHeight");
                    if (high == null || high.floatValue <= 2.1f) continue;
                    float before = high.floatValue;
                    high.floatValue = FairHighArc;
                    data.ApplyModifiedPropertiesWithoutUndo();
                    dirty = true;
                    arcs++;
                    log.AppendLine($"- {scene.name}: {arc.name} x={arc.transform.position.x:F2} highHeight {before:F2}→{FairHighArc:F2}");
                }

                if (dirty)
                {
                    EditorSceneManager.SaveScene(scene);
                    stages++;
                }
            }

            if (!string.IsNullOrEmpty(currentPath)) EditorSceneManager.OpenScene(currentPath, OpenSceneMode.Single);
            log.Insert(log.ToString().IndexOf('\n') + 1,
                $"- 修改关卡数：{stages}；天花板抬升 {lifted}；通道缩短 {shortened}；电弧高度调整 {arcs}\n");
            string full = Path.Combine(Directory.GetCurrentDirectory(), "Docs/HazardFairnessFixLog.md");
            File.WriteAllText(full, log.ToString(), new UTF8Encoding(false));
            AssetDatabase.Refresh();
            Debug.Log($"[HazardFairness] Fixed {stages} stages: {lifted} ducts lifted, {shortened} shortened, {arcs} arcs adjusted. See Docs/HazardFairnessFixLog.md");
        }

        [MenuItem("Tools/Street Skate/Hazard Fairness/Run Hitbox Regression")]
        private static void RunHitboxRegression()
        {
            const string playerPath = "Assets/StreetSkate/Campaign/Shared/Player.prefab";
            const string arcPath = "Assets/StreetSkate/Campaign/Hazards/Electric Arc Hazard.prefab";
            const string boardPath = "Assets/StreetSkate/Campaign/Hazards/Skateboard Hazard.prefab";
            GameObject player = AssetDatabase.LoadAssetAtPath<GameObject>(playerPath);
            GameObject arcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(arcPath);
            GameObject boardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(boardPath);
            if (player == null || arcPrefab == null || boardPrefab == null)
            {
                Debug.LogError("[HazardFairness] Missing prefabs for regression.");
                return;
            }

            var rider = new SerializedObject(player.GetComponent<RooftopSkater>());
            float standing = rider.FindProperty("standingHurtHeight").floatValue;
            float crouch = standing * rider.FindProperty("crouchHurtHeightRatio").floatValue;
            float charge = standing * rider.FindProperty("chargeHurtHeightRatio").floatValue;
            float tuck = standing * rider.FindProperty("tuckHurtHeightRatio").floatValue;
            float air = standing * rider.FindProperty("airHurtHeightRatio").floatValue;
            float width = new SerializedObject(player.GetComponent<BoxCollider2D>())
                .FindProperty("m_Size").vector2Value.x * rider.FindProperty("hurtboxWidthRatio").floatValue;

            var arc = new SerializedObject(arcPrefab.GetComponent<ElectricArcHazard>());
            float arcThickness = arc.FindProperty("thickness").floatValue * 1.5f *
                arc.FindProperty("hitThicknessRatio").floatValue;
            float arcHighBottom = FairHighArc - arcThickness * 0.5f;
            float arcLowTop = 0.58f + arcThickness * 0.5f;

            var board = new SerializedObject(boardPrefab.GetComponent<SkateboardHazard>());
            float diameter = board.FindProperty("diameter").floatValue;
            float boardHitHeight = diameter * 0.34f * 1.5f * 0.8f;
            float boardHighBottom = 1.78f - boardHitHeight * 0.5f;
            float boardLowTop = 0.58f + boardHitHeight * 0.5f;

            const float ductCeiling = 1.45f;   // 场景修复后的安全高度
            const float jumpBottom = 1.35f;    // 正确跳跃时角色底部离板面的保守高度
            static bool Overlaps(float bottom, float height, float min, float max) =>
                bottom < max && bottom + height > min;

            var lines = new List<(string name, bool pass, string detail)>
            {
                ("高位电击 · 站立命中", Overlaps(0f, standing, arcHighBottom, FairHighArc + arcThickness * 0.5f),
                    $"站立顶部 {standing:F3} vs 核心下沿 {arcHighBottom:F3}"),
                ("高位电击 · 下蹲安全", !Overlaps(0f, crouch, arcHighBottom, FairHighArc + arcThickness * 0.5f),
                    $"下蹲顶部 {crouch:F3} vs 核心下沿 {arcHighBottom:F3}"),
                ("低位电击 · 滑行命中", Overlaps(0f, standing, 0.58f - arcThickness * 0.5f, arcLowTop),
                    $"核心上沿 {arcLowTop:F3}"),
                ("低位电击 · 跳跃安全", !Overlaps(jumpBottom, air, 0.58f - arcThickness * 0.5f, arcLowTop),
                    $"跳跃底部 {jumpBottom:F3} vs 核心上沿 {arcLowTop:F3}"),
                ("高位滑板 · 站立命中", Overlaps(0f, standing, boardHighBottom, 1.78f + boardHitHeight * 0.5f),
                    $"核心下沿 {boardHighBottom:F3}"),
                ("高位滑板 · 下蹲安全", !Overlaps(0f, crouch, boardHighBottom, 1.78f + boardHitHeight * 0.5f),
                    $"下蹲顶部 {crouch:F3}"),
                ("低位滑板 · 滑行命中", Overlaps(0f, standing, 0.58f - boardHitHeight * 0.5f, boardLowTop),
                    $"核心上沿 {boardLowTop:F3}"),
                ("低位滑板 · 跳跃安全", !Overlaps(jumpBottom, air, 0.58f - boardHitHeight * 0.5f, boardLowTop),
                    $"跳跃底部 {jumpBottom:F3}"),
                ("低空通道 · 站立碰撞", standing > ductCeiling, $"站立 {standing:F3} > 净空 {ductCeiling:F3}"),
                ("低空通道 · 下蹲通过", crouch < ductCeiling, $"下蹲 {crouch:F3} < 净空 {ductCeiling:F3}"),
                ("低空通道 · 蓄力下蹲通过", charge < ductCeiling, $"蓄力 {charge:F3} < 净空 {ductCeiling:F3}"),
                ("低空通道 · 高速压低仍碰撞", tuck > ductCeiling, $"压低 {tuck:F3} > 净空 {ductCeiling:F3}"),
            };

            var report = new StringBuilder();
            report.AppendLine("# 《禁忌力学》受击范围几何回归自检");
            report.AppendLine();
            report.AppendLine($"- 执行时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            report.AppendLine($"- 参数来源：{playerPath} / {arcPath} / {boardPath} 的序列化字段；电弧 high/low 取场景修复后 1.85 / 0.58，滑板高/低取源码常量 1.78 / 0.58。");
            report.AppendLine($"- 站立 Hurtbox {standing:F3}×{width:F3}，下蹲 {crouch:F3}，蓄力 {charge:F3}，压低 {tuck:F3}，空中 {air:F3}（高度，以脚底为基准）");
            report.AppendLine("- 说明：这是基于真实序列化参数的**几何自检**，不是 Play Mode 实机输入测试。");
            report.AppendLine();
            report.AppendLine("| 检查项 | 结果 | 数值依据 |");
            report.AppendLine("|---|---|---|");
            foreach (var line in lines)
                report.AppendLine($"| {line.name} | {(line.pass ? "PASS" : "FAIL")} | {line.detail} |");
            int failures = lines.Count(l => !l.pass);
            report.AppendLine();
            report.AppendLine($"合计 {lines.Count} 项，失败 {failures} 项。");

            string full = Path.Combine(Directory.GetCurrentDirectory(), "Docs/HazardFairnessRegression.md");
            File.WriteAllText(full, report.ToString(), new UTF8Encoding(false));
            AssetDatabase.Refresh();
            if (failures > 0) Debug.LogError($"[HazardFairness] Hitbox regression: {failures} FAILED. See Docs/HazardFairnessRegression.md");
            else Debug.Log($"[HazardFairness] Hitbox regression: all {lines.Count} checks PASS. See Docs/HazardFairnessRegression.md");
        }

        private static void OnSceneGui(SceneView view)
        {
            if (!OverlayEnabled) return;
            var skaters = UnityEngine.Object.FindObjectsByType<RooftopSkater>(FindObjectsSortMode.None);
            var hazards = UnityEngine.Object.FindObjectsByType<HazardBase>(FindObjectsSortMode.None);
            var ducts = UnityEngine.Object.FindObjectsByType<RooftopCrouchDuct>(FindObjectsSortMode.None);
            var triggers = UnityEngine.Object.FindObjectsByType<HazardTrigger>(FindObjectsSortMode.None);

            foreach (HazardBase hazard in hazards)
            {
                if (hazard == null) continue;
                Rect warning = hazard.DebugWarningArea;
                Rect damage = hazard.DebugDamageArea;
                DrawRect(warning, new Color(1f, 0.62f, 0.12f, 0.16f), new Color(1f, 0.62f, 0.12f, 0.9f));
                DrawRect(damage, new Color(1f, 0.16f, 0.24f, 0.28f), new Color(1f, 0.16f, 0.24f, 1f));
                Handles.Label(new Vector3(damage.xMin, damage.yMax + 0.16f, 0f),
                    $"{hazard.GetType().Name} 伤害 {damage.width:F2}×{damage.height:F2}", EditorStyles.miniLabel);
            }

            foreach (RooftopCrouchDuct duct in ducts)
            {
                float x = duct.transform.position.x;
                float y = duct.transform.position.y + duct.DebugSafeHeight;
                Handles.color = new Color(0.2f, 0.9f, 0.55f, 1f);
                Handles.DrawLine(new Vector3(x, y, 0f), new Vector3(x + duct.DebugLength, y, 0f));
                Handles.Label(new Vector3(x, y + 0.18f, 0f), $"通道安全高度 {duct.DebugSafeHeight:F2}", EditorStyles.miniLabel);
            }

            foreach (HazardTrigger trigger in triggers)
            {
                Handles.color = new Color(1f, 0.9f, 0.25f, 0.9f);
                Handles.DrawSolidDisc(trigger.transform.position, Vector3.forward, 0.22f);
            }

            foreach (RooftopSkater skater in skaters)
            {
                Rect box = skater.DebugHurtbox;
                DrawRect(box, new Color(0.1f, 0.8f, 1f, 0.22f), new Color(0.1f, 0.8f, 1f, 1f));
                Handles.Label(new Vector3(box.xMin, box.yMax + 0.34f, 0f),
                    $"Hurtbox {skater.DebugHurtPose} h={box.height:F2} 低姿态={skater.DebugLowPose}", EditorStyles.miniLabel);
            }
        }

        private static void DrawRect(Rect rect, Color fill, Color outline)
        {
            Vector3 a = new Vector3(rect.xMin, rect.yMin, 0f);
            Vector3 b = new Vector3(rect.xMax, rect.yMin, 0f);
            Vector3 c = new Vector3(rect.xMax, rect.yMax, 0f);
            Vector3 d = new Vector3(rect.xMin, rect.yMax, 0f);
            Handles.DrawSolidRectangleWithOutline(new[] { a, b, c, d }, fill, outline);
        }
    }
}
