using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace StreetSkate.Editor
{
    /// <summary>
    /// 开发期专用的「只读」性能审计工具。
    ///
    /// 设计约束（与 Wave 1 审计任务一致）：
    /// - 本文件位于 Editor 目录，只编译进 Assembly-CSharp-Editor，不进入 WebGL / 任何正式构建。
    /// - 不使用 InitializeOnLoad、不注册 update 回调；只有菜单动作才会执行。
    /// - 不进 PlayMode、不调用 BuildPipeline、不导出、不导入资源、不写 Assets、
    ///   不修改任何 Prefab / 导入设置 / 生成器 / 运行时代码、不调用 AssetDatabase.Refresh。
    /// - 仅读取 Library/LastBuild.buildreport 与 Assets 下的序列化数据，
    ///   并把 CSV 快照写到工程根目录的 Docs/audit/（Assets 之外，不触发 Unity 导入）。
    ///
    /// 用途：Wave 2 每次 Bake / 优化后重跑，与 Wave 1 基线报告逐项 diff。
    /// 输出文件：
    ///   Docs/audit/perf-buildreport-snapshot.csv
    ///   Docs/audit/perf-stage-snapshot.csv
    ///   Docs/audit/perf-tilemap-snapshot.csv
    ///   Docs/audit/perf-animation-snapshot.csv
    ///   Docs/audit/perf-mesh-snapshot.csv
    /// </summary>
    internal static class PerfAssetAudit
    {
        private const string StagesFolder = "Assets/StreetSkate/Campaign/Stages";
        private const string HarborFolder = "Assets/StreetSkate/Harbor";
        private const string MeshFolder = "Assets/StreetSkate/Campaign/Track Geometry";
        private const string OutputFolder = "Docs/audit";
        private const string BuildReportPath = "Library/LastBuild.buildreport";

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private static bool Guard()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[PerfAssetAudit] 请先退出 Play Mode；本工具拒绝在播放态运行。");
                return false;
            }
            return true;
        }

        private static string[] StagePaths()
        {
            return AssetDatabase.FindAssets("t:Prefab", new[] { StagesFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => p, StringComparer.Ordinal)
                .ToArray();
        }

        private static string Output(string fileName)
        {
            string folder = Path.Combine(Directory.GetCurrentDirectory(), OutputFolder);
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, fileName);
        }

        private static void Save(string fileName, StringBuilder content)
        {
            string full = Output(fileName);
            File.WriteAllText(full, content.ToString(), new UTF8Encoding(false));
            Debug.Log("[PerfAssetAudit] 只读快照已写出：" + full);
        }

        private static string Csv(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            if (value.IndexOf(',') < 0 && value.IndexOf('"') < 0 && value.IndexOf('\n') < 0) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static string Md5Short(string text)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(text));
                return BitConverter.ToString(hash).Replace("-", "").Substring(0, 12);
            }
        }

        // ---------------------------------------------------------------------
        // 菜单
        // ---------------------------------------------------------------------

        [MenuItem("Tools/Street Skate/Perf Audit/Run All (read-only)")]
        private static void RunAll()
        {
            if (!Guard()) return;
            BuildReportSnapshot();
            StageSnapshot();
            TilemapSnapshot();
            AnimationSnapshot();
            MeshSnapshot();
            Debug.Log("[PerfAssetAudit] 全部只读快照完成（未构建、未修改任何资源）。");
        }

        [MenuItem("Tools/Street Skate/Perf Audit/1. BuildReport snapshot")]
        private static void MenuBuildReport() { if (Guard()) BuildReportSnapshot(); }

        [MenuItem("Tools/Street Skate/Perf Audit/2. Stage components snapshot")]
        private static void MenuStages() { if (Guard()) StageSnapshot(); }

        [MenuItem("Tools/Street Skate/Perf Audit/3. Tilemap fill snapshot")]
        private static void MenuTilemaps() { if (Guard()) TilemapSnapshot(); }

        [MenuItem("Tools/Street Skate/Perf Audit/4. Animation curves snapshot")]
        private static void MenuAnimation() { if (Guard()) AnimationSnapshot(); }

        [MenuItem("Tools/Street Skate/Perf Audit/5. Track mesh snapshot")]
        private static void MenuMesh() { if (Guard()) MeshSnapshot(); }

        // ---------------------------------------------------------------------
        // 1. BuildReport：逐条 PackedAssetInfo 归因（Other Assets 的来源）
        // ---------------------------------------------------------------------

        private static void BuildReportSnapshot()
        {
            if (!File.Exists(BuildReportPath))
            {
                Debug.LogError("[PerfAssetAudit] 找不到 " + BuildReportPath + "（需要先有一次成功构建）。");
                return;
            }

            UnityEngine.Object[] loaded =
                UnityEditorInternal.InternalEditorUtility.LoadSerializedFileAndForget(BuildReportPath);
            BuildReport report = loaded == null ? null : loaded.OfType<BuildReport>().FirstOrDefault();
            if (report == null)
            {
                Debug.LogError("[PerfAssetAudit] LastBuild.buildreport 中未找到 BuildReport 对象。");
                return;
            }

            var csv = new StringBuilder();
            csv.AppendLine("packedFile,sourceAssetPath,type,packedSizeBytes");
            var byType = new Dictionary<string, long>();
            var byPath = new Dictionary<string, long>();
            long grand = 0;

            foreach (PackedAssets pack in report.packedAssets)
            {
                foreach (PackedAssetInfo info in pack.contents)
                {
                    long size = (long)info.packedSize;
                    string type = info.type == null ? "(null)" : info.type.FullName;
                    string path = string.IsNullOrEmpty(info.sourceAssetPath) ? "(builtin/empty)" : info.sourceAssetPath;
                    csv.AppendLine(string.Join(",", new[] {
                        Csv(pack.shortPath), Csv(path), Csv(type), size.ToString(Invariant) }));
                    grand += size;
                    if (!byType.ContainsKey(type)) byType[type] = 0;
                    byType[type] += size;
                    if (!byPath.ContainsKey(path)) byPath[path] = 0;
                    byPath[path] += size;
                }
            }
            Save("perf-buildreport-snapshot.csv", csv);

            var summary = new StringBuilder();
            summary.AppendLine("== BuildReport snapshot ==");
            summary.AppendLine("platform=" + report.summary.platform + " result=" + report.summary.result +
                               " totalSize=" + report.summary.totalSize);
            summary.AppendLine("packedAssetFiles=" + report.packedAssets.Length + " grandPackedSize=" + grand);
            foreach (KeyValuePair<string, long> pair in byType.OrderByDescending(p => p.Value).Take(20))
                summary.AppendLine("  type " + pair.Key + " = " + (pair.Value / 1048576.0).ToString("F3", Invariant) + " MB");
            foreach (KeyValuePair<string, long> pair in byPath.OrderByDescending(p => p.Value).Take(20))
                summary.AppendLine("  path " + pair.Key + " = " + (pair.Value / 1048576.0).ToString("F3", Invariant) + " MB");
            Debug.Log(summary.ToString());
        }

        // ---------------------------------------------------------------------
        // 2. 20 关 Prefab：组件数量、Prefab 实例、Override
        // ---------------------------------------------------------------------

        private static void StageSnapshot()
        {
            var csv = new StringBuilder();
            csv.AppendLine("stage,GameObject,Transform,RectTransform,MonoBehaviour,Grid,Tilemap,TilemapRenderer," +
                           "SpriteRenderer,MeshFilter,MeshRenderer,Collider2D,LineRenderer,ParticleSystem," +
                           "CanvasRenderer,NestedPrefabRoots,PrefabOverrides,UniqueSprites,SpriteReferences,AnimatorControllers");

            foreach (string path in StagePaths())
            {
                GameObject stage = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Transform[] all = stage.GetComponentsInChildren<Transform>(true);
                    int go = all.Length, tr = 0, rt = 0, mono = 0, grid = 0, tm = 0, tmr = 0;
                    int sr = 0, mf = 0, mr = 0, col = 0, lr = 0, ps = 0, cr = 0;
                    int nested = 0, overrides = 0;
                    var sprites = new HashSet<Sprite>();
                    int spriteRefs = 0;
                    var controllers = new HashSet<string>();

                    foreach (Transform t in all)
                    {
                        if (t is RectTransform) rt++; else tr++;

                        foreach (Component c in t.GetComponents<Component>())
                        {
                            if (c == null) continue;
                            if (c is SpriteRenderer renderer)
                            {
                                sr++;
                                if (renderer.sprite != null) { sprites.Add(renderer.sprite); spriteRefs++; }
                            }
                            if (c is MeshFilter) mf++;
                            if (c is MeshRenderer) mr++;
                            if (c is Grid) grid++;
                            if (c is Tilemap) tm++;
                            if (c is TilemapRenderer) tmr++;
                            if (c is Collider2D) col++;
                            if (c is LineRenderer) lr++;
                            if (c is ParticleSystem) ps++;
                            if (c is CanvasRenderer) cr++;
                            if (c is MonoBehaviour) mono++;
                            Animator animator = c as Animator;
                            if (animator != null && animator.runtimeAnimatorController != null)
                                controllers.Add(animator.runtimeAnimatorController.name);
                        }

                        if (PrefabUtility.IsPartOfPrefabInstance(t.gameObject))
                        {
                            GameObject root = PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject);
                            if (root == t.gameObject)
                            {
                                nested++;
                                try
                                {
                                    overrides += PrefabUtility.GetObjectOverrides(root).Count;
                                    overrides += PrefabUtility.GetAddedComponents(root).Count;
                                    overrides += PrefabUtility.GetAddedGameObjects(root).Count;
                                    overrides += PrefabUtility.GetRemovedComponents(root).Count;
                                }
                                catch (Exception) { /* 只读统计，单机异常不影响整体 */ }
                            }
                        }
                    }

                    csv.AppendLine(string.Join(",", new object[] {
                        Csv(Path.GetFileNameWithoutExtension(path)), go, tr, rt, mono, grid, tm, tmr,
                        sr, mf, mr, col, lr, ps, cr, nested, overrides, sprites.Count, spriteRefs,
                        Csv(string.Join("/", controllers)) }));
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(stage);
                }
            }
            Save("perf-stage-snapshot.csv", csv);
        }

        // ---------------------------------------------------------------------
        // 3. Tilemap：真实格子数（GetTilesBlock），不依赖 GetUsedTilesCount
        // ---------------------------------------------------------------------

        private static void TilemapSnapshot()
        {
            var csv = new StringBuilder();
            csv.AppendLine("stage,tilemaps,boundsCells,nonNullTiles,emptyCells,fillRatePercent,zeroTilemaps");

            foreach (string path in StagePaths())
            {
                GameObject stage = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Tilemap[] maps = stage.GetComponentsInChildren<Tilemap>(true);
                    long cells = 0, nonNull = 0;
                    int zero = 0;
                    foreach (Tilemap map in maps)
                    {
                        TileBase[] block = map.GetTilesBlock(map.cellBounds);
                        cells += block.Length;
                        int count = block.Count(tile => tile != null);
                        nonNull += count;
                        if (count == 0) zero++;
                    }
                    double fill = cells > 0 ? 100.0 * nonNull / cells : 0.0;
                    csv.AppendLine(string.Join(",", new object[] {
                        Csv(Path.GetFileNameWithoutExtension(path)), maps.Length, cells, nonNull,
                        cells - nonNull, fill.ToString("F2", Invariant), zero }));
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(stage);
                }
            }
            Save("perf-tilemap-snapshot.csv", csv);
        }

        // ---------------------------------------------------------------------
        // 4. Animation：曲线签名实测（禁止凭文件大小判定重复）
        // ---------------------------------------------------------------------

        private static void AnimationSnapshot()
        {
            var csv = new StringBuilder();
            csv.AppendLine("clip,length,frameRate,curves,keys,constantCurves,duplicateAdjacentKeys," +
                           "rotationCurves,positionCurves,scaleCurves,events,wholeClipSignature");

            string[] paths = AssetDatabase.FindAssets("t:AnimationClip", new[] { HarborFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => p, StringComparer.Ordinal)
                .ToArray();

            foreach (string path in paths)
            {
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null) continue;

                EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(clip);
                int keys = 0, constant = 0, adjacent = 0, rot = 0, pos = 0, scale = 0;
                var signatures = new List<string>();

                foreach (EditorCurveBinding binding in bindings)
                {
                    AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
                    Keyframe[] frames = curve == null ? new Keyframe[0] : curve.keys;
                    keys += frames.Length;

                    if (frames.Length > 1)
                    {
                        bool isConstant = frames.All(f => Mathf.Approximately(f.value, frames[0].value));
                        if (isConstant) constant++;
                    }
                    for (int i = 1; i < frames.Length; i++)
                        if (Mathf.Approximately(frames[i].time, frames[i - 1].time)) adjacent++;

                    string property = binding.propertyName;
                    if (property.Contains("m_LocalRotation") || property.Contains("localEulerAngles")) rot++;
                    else if (property.Contains("m_LocalPosition")) pos++;
                    else if (property.Contains("m_LocalScale")) scale++;

                    var raw = new StringBuilder();
                    raw.Append(binding.path).Append('|').Append(property).Append('|')
                       .Append(binding.type == null ? "" : binding.type.FullName).Append('|');
                    foreach (Keyframe f in frames)
                        raw.Append(f.time.ToString("R", Invariant)).Append(':')
                           .Append(f.value.ToString("R", Invariant)).Append(':')
                           .Append(f.inTangent.ToString("R", Invariant)).Append(':')
                           .Append(f.outTangent.ToString("R", Invariant)).Append(':')
                           .Append(f.inWeight.ToString("R", Invariant)).Append(':')
                           .Append(f.outWeight.ToString("R", Invariant)).Append(';');
                    signatures.Add(Md5Short(raw.ToString()));
                }

                signatures.Sort(StringComparer.Ordinal);
                string whole = Md5Short(string.Join(";", signatures));
                int events = AnimationUtility.GetAnimationEvents(clip).Length;

                csv.AppendLine(string.Join(",", new object[] {
                    Csv(clip.name), clip.length.ToString("F3", Invariant), clip.frameRate.ToString("F1", Invariant),
                    bindings.Length, keys, constant, adjacent, rot, pos, scale, events, whole }));
            }
            Save("perf-animation-snapshot.csv", csv);

            // 控制器引用核对：列出被引用的 clip，防止误删实际使用的滑板动作。
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(
                HarborFolder + "/HarborSkater.controller");
            if (controller != null)
            {
                var used = new HashSet<string>();
                foreach (UnityEditor.Animations.AnimatorControllerLayer layer in controller.layers)
                    CollectClips(layer.stateMachine, used);
                Debug.Log("[PerfAssetAudit] HarborSkater.controller 引用 " + used.Count +
                          " 个 Clip：" + string.Join(" , ", used.OrderBy(x => x, StringComparer.Ordinal)) +
                          "（禁止删除实际使用的动作）");
            }
        }

        private static void CollectClips(UnityEditor.Animations.AnimatorStateMachine machine, HashSet<string> used)
        {
            foreach (UnityEditor.Animations.ChildAnimatorState state in machine.states)
            {
                Motion motion = state.state.motion;
                AnimationClip clip = motion as AnimationClip;
                if (clip != null) used.Add(clip.name);
                UnityEditor.Animations.BlendTree tree = motion as UnityEditor.Animations.BlendTree;
                if (tree != null)
                    foreach (UnityEditor.Animations.ChildMotion child in tree.children)
                    {
                        AnimationClip childClip = child.motion as AnimationClip;
                        if (childClip != null) used.Add(childClip.name);
                    }
            }
            foreach (UnityEditor.Animations.ChildAnimatorStateMachine sub in machine.stateMachines)
                CollectClips(sub.stateMachine, used);
        }

        // ---------------------------------------------------------------------
        // 5. Track Geometry Mesh：顶点属性 / 引用 / 是否可共享
        // ---------------------------------------------------------------------

        private static void MeshSnapshot()
        {
            var csv = new StringBuilder();
            csv.AppendLine("mesh,vertexCount,triangles,subMeshes,indexFormat,vertexAttributes");

            string[] paths = AssetDatabase.FindAssets("t:Mesh", new[] { MeshFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => p, StringComparer.Ordinal)
                .ToArray();

            foreach (string path in paths)
            {
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null) continue;
                long triangles = 0;
                for (int i = 0; i < mesh.subMeshCount; i++) triangles += mesh.GetIndexCount(i) / 3;
                string attributes = string.Join("+", mesh.GetVertexAttributes()
                    .Select(a => a.attribute + ":" + a.format + "x" + a.dimension + "@s" + a.stream));
                csv.AppendLine(string.Join(",", new object[] {
                    Csv(mesh.name), mesh.vertexCount, triangles, mesh.subMeshCount, mesh.indexFormat, Csv(attributes) }));
            }
            Save("perf-mesh-snapshot.csv", csv);
        }
    }
}
