using System;
using System.Collections.Generic;
using UnityEngine;

namespace StreetSkate.Editor
{
    /// <summary>
    /// 手工路由段的「长平路改造」。
    ///
    /// 背景：15 关版本的手工路由用绝对坐标写死（`Flat(403f - cursor.x)`、`new Vector2(347.9f, -5.63f)`），
    /// 在中间插入任何会改变长度或高度东西，后面所有绝对目标都会错位。
    /// 上一轮的测试数据也证明，07–14 关手工主体的平路占比 83%–95%，最长的连续平路到 96 m。
    ///
    /// 本文件的解法和「在长平路中间打一个洞」完全不同：
    /// **每个改造 feature 都严格吃掉调用方原本就要消耗的那段长度，并且结束时的高度与开始时相同。**
    /// 因此 X/Y 端点、关卡总长、后续所有绝对坐标一律不变，改的只是这段路面本身的玩法内容。
    ///
    /// feature 类型按关卡主题分配（见 FlatPalettes），并且刻意避开该关已经过量使用的机关：
    /// 08 关不再加裂板、09 关不再加巡检车、11 关不再加刹停桥、12 关不再加风扇、14 关不再加弹簧。
    /// </summary>
    internal sealed partial class CampaignTrackCourse
    {
        private enum FlatFeature
        {
            RailLine,           // 高线磨栏：跳上去保速，落回原屋面
            DuctRun,            // 低顶管道：必须下蹲通过
            TrolleyRun,         // 巡检车：读车头时机
            BowlRun,            // 落差的碗：速度管理，端点高度不变
            CrackedRun,         // 两块裂板：读塌陷节奏
            CounterweightRun,   // 配重翻板：上层磨栏 / 下层直通
            HurdleRun           // 黄栏：连续短跳
        }

        private static readonly FlatFeature[][] FlatPalettes =
        {
            new[] { FlatFeature.RailLine, FlatFeature.DuctRun },
            new[] { FlatFeature.RailLine, FlatFeature.DuctRun, FlatFeature.HurdleRun },
            new[] { FlatFeature.DuctRun, FlatFeature.BowlRun },
            new[] { FlatFeature.BowlRun, FlatFeature.HurdleRun },
            new[] { FlatFeature.DuctRun, FlatFeature.TrolleyRun },
            new[] { FlatFeature.CounterweightRun, FlatFeature.DuctRun },
            new[] { FlatFeature.CrackedRun, FlatFeature.RailLine, FlatFeature.DuctRun },
            // 08 关原有 23 块裂板，这里只给磨栏 / 低顶 / 黄栏，避免继续堆裂板。
            new[] { FlatFeature.RailLine, FlatFeature.DuctRun, FlatFeature.HurdleRun },
            // 09 关原有 25 台巡检车，这里只给碗 / 低顶 / 磨栏。
            new[] { FlatFeature.BowlRun, FlatFeature.DuctRun, FlatFeature.RailLine },
            new[] { FlatFeature.BowlRun, FlatFeature.DuctRun, FlatFeature.CounterweightRun },
            // 11 关原有 14 座刹停桥，这里不再加限时机关。
            new[] { FlatFeature.BowlRun, FlatFeature.TrolleyRun, FlatFeature.DuctRun },
            // 12 关原有 21 个风口，这里不再加风扇相关。
            new[] { FlatFeature.RailLine, FlatFeature.BowlRun, FlatFeature.DuctRun },
            new[] { FlatFeature.RailLine, FlatFeature.HurdleRun, FlatFeature.DuctRun },
            // 14 关原有 23 块弹板，这里不再加弹簧。
            new[] { FlatFeature.BowlRun, FlatFeature.DuctRun, FlatFeature.RailLine },
            new[] { FlatFeature.RailLine, FlatFeature.BowlRun, FlatFeature.TrolleyRun }
        };

        private const float FlatRunTrigger = 34f;
        private const float FlatRunMinimumWindow = 11f;

        /// <summary>
        /// 自动改造总开关。默认关闭：实测会在机关入口前插入落差，导致
        /// 「刚出碗就要跳 9.6 m 到刹停桥」这种跳不上去的地方（11 关开场）。
        /// 保留实现是为了以后按「机关前方留出 20 m 净空」的规则再启用；
        /// 目前只保留手工设计的段落（09 关车-碗-车、10 关管道落差碗）。
        /// </summary>
        private bool decorateAuthoredFlat = false;
        private bool buildingFlatFeature;
        private float flatRun;
        private int flatFeatureCount;
        private readonly List<Vector2> flatFeatureAnchors = new List<Vector2>();

        /// <summary>本轮插入的长平路 feature 位置，供静态检查与报告使用。</summary>
        internal IReadOnlyList<Vector2> FlatFeatureAnchors => flatFeatureAnchors;

        private int MaxFlatFeatures => stageIndex switch
        {
            0 => 2,
            <= 3 => 4,
            _ => 6
        };

        private void ResetFlatRun() => flatRun = 0f;

        /// <summary>
        /// 返回 true 表示这次 Flat/QuietFlat 已经被 feature 接管（长度已全部消耗）。
        /// </summary>
        private bool TryBuildLongFlat(float width, bool track)
        {
            if (!decorateAuthoredFlat || buildingFlatFeature) return false;
            if (width < FlatRunMinimumWindow) return false;
            if (flatRun + width < FlatRunTrigger) return false;
            if (flatFeatureCount >= MaxFlatFeatures) return false;

            // 这段里有待插入的挂钩跨楼，必须先让 AddFlat 走原本的分段逻辑，否则挂钩会丢。
            float splice = streetLines.NextSplice;
            if (splice > cursor.x - 0.5f && splice < cursor.x + width + 0.5f) return false;

            FlatFeature[] palette = FlatPalettes[stageIndex];
            FlatFeature feature = palette[flatFeatureCount % palette.Length];
            if (!FeatureFits(feature, width)) return false;

            float startY = cursor.y;
            float startX = cursor.x;
            buildingFlatFeature = true;
            try
            {
                BuildFlatFeature(feature, width, track);
            }
            finally
            {
                buildingFlatFeature = false;
            }

            flatFeatureCount++;
            flatFeatureAnchors.Add(new Vector2(startX, startY));
            flatRun = 0f;

            float overshoot = cursor.x - (startX + width);
            if (Mathf.Abs(overshoot) > 0.02f)
                throw new InvalidOperationException(
                    $"{stageIndex + 1:00} flat feature {feature} consumed {cursor.x - startX:F2} m of {width:F2} m.");
            if (Mathf.Abs(cursor.y - startY) > 0.02f)
                throw new InvalidOperationException(
                    $"{stageIndex + 1:00} flat feature {feature} changed roof height by {cursor.y - startY:F2} m.");
            return true;
        }

        private static bool FeatureFits(FlatFeature feature, float width) => feature switch
        {
            FlatFeature.BowlRun => width >= 18f,
            FlatFeature.DuctRun => width >= 16f,
            FlatFeature.TrolleyRun => width >= 18f,
            FlatFeature.CrackedRun => width >= 34f,
            FlatFeature.CounterweightRun => width >= 30f,
            _ => width >= 11f
        };

        private void BuildFlatFeature(FlatFeature feature, float width, bool track)
        {
            switch (feature)
            {
                case FlatFeature.RailLine: BuildRangeRailLine(width, track); break;
                case FlatFeature.DuctRun: BuildRangeDuct(width, track); break;
                case FlatFeature.TrolleyRun: BuildRangeTrolley(width, track); break;
                case FlatFeature.BowlRun: BuildRangeBowl(width); break;
                case FlatFeature.CrackedRun: BuildRangeCracked(width); break;
                case FlatFeature.CounterweightRun: BuildRangeCounterweight(width, track); break;
                case FlatFeature.HurdleRun: BuildRangeHurdles(width, track); break;
                default: throw new ArgumentOutOfRangeException(nameof(feature));
            }
        }

        /// <summary>高线磨栏：地面照铺，磨栏架在 2.55 m，跳上去保速，杆尾落回同高度屋面。</summary>
        private void BuildRangeRailLine(float width, bool track)
        {
            float baseY = cursor.y;
            float startX = cursor.x + Mathf.Clamp(width * 0.12f, 1.8f, 4.5f);
            float endX = cursor.x + width - Mathf.Clamp(width * 0.12f, 1.8f, 4.5f);
            AddFlat(width, track);
            Plate(new Vector2(startX - 0.6f, baseY));
            Rail("Long roof high line", new Vector2(startX, baseY + 2.55f),
                new Vector2(endX, baseY + 2.34f), baseY, applyStageLift: false);
        }

        /// <summary>低顶管道：必须下蹲通过，长度吃掉整段。</summary>
        private void BuildRangeDuct(float width, bool track)
        {
            float duct = Mathf.Clamp(width * 0.55f, 9f, 18f);
            float lead = Mathf.Max(3f, (width - duct) * 0.5f);
            AddFlat(lead, track);
            CrouchDuct(cursor, duct);
            AddFlat(width - lead, track);
        }

        /// <summary>巡检车：车在屋面来回掉头，读车头时机通过。</summary>
        private void BuildRangeTrolley(float width, bool track)
        {
            float lead = Mathf.Clamp(width * 0.32f, 5f, 12f);
            float travel = Mathf.Clamp(width * 0.34f, 4.6f, 7.2f);
            float phase = Mathf.Repeat(cursor.x * 0.137f, 1f);
            AddFlat(lead, track);
            MaintenanceTrolley(cursor, travel, 4.55f, phase);
            AddFlat(width - lead, track);
        }

        /// <summary>落差碗：下沉后回到同一高度，用速度管理取代空滑。</summary>
        private void BuildRangeBowl(float width)
        {
            float floor = Mathf.Clamp(width * 0.2f, 3.5f, 6.5f);
            float side = (width - floor) * 0.5f;
            float depth = Mathf.Min(Mathf.Clamp(width * 0.17f, 2.4f, 7.4f), side * 0.62f);
            Vector2 entry = cursor;
            ArcSlope(side, -depth);
            AddFlat(floor, track: true);
            ArcSlope(side, depth);
            Plate(entry - Vector2.right * 1.4f);
            Plate(cursor);
            FrameTerrain(entry.x - 6f, cursor.x + 4f, cursor.y - depth - 1.2f, entry.y + 3.6f, 7.55f, 0.23f);
        }

        /// <summary>两块裂板：踩上即计时，间距按这段长度反解。</summary>
        private void BuildRangeCracked(float width)
        {
            const float entry = 6.2f;
            const float panels = 7.5f + 7.2f;
            float gap = Mathf.Clamp((width - entry - panels - 9f) / 2f, 6.8f, 9.8f);
            float runway = width - entry - panels - 2f * gap;
            if (runway < 7f)
                throw new InvalidOperationException(
                    $"{stageIndex + 1:00} flat cracked run needs more room ({width:F1} m).");

            CrackedRoofs(entry, runway,
                new CrackedSpan(7.5f, gap, 0f, 0.62f),
                new CrackedSpan(7.2f, gap, 0f, 0.52f));
        }

        /// <summary>配重翻板：上层磨栏 / 下层直通，两条线都落在同一高度上。</summary>
        private void BuildRangeCounterweight(float width, bool track)
        {
            float baseY = cursor.y;
            float startX = cursor.x;
            AddFlat(width, track);
            Vector2 pad = new Vector2(startX + 3.5f, baseY);
            BuildCounterweight(pad + new Vector2(0f, 0f), pad + new Vector2(8.6f, 0.03f), 5.4f, 6.6f);
            float railEnd = startX + width - 6f;
            Rail("Long roof counterweight line", new Vector2(startX + 16.5f, baseY + 2.25f),
                new Vector2(railEnd, baseY + 2.13f), baseY, applyStageLift: false);
            UpperDeck("Counterweight merge", new Vector2(railEnd - 1.2f, baseY + 1.9f),
                new Vector2(railEnd + 4.6f, baseY + 1.25f));
        }

        /// <summary>
        /// 黄栏：连续短跳，最低成本的真实输入要求。
        /// 注意 FinaleHurdle 内部自带 Flat(11)，所以每道栏占的槽位必须 ≥ 11 m。
        /// </summary>
        private void BuildRangeHurdles(float width, bool track)
        {
            int count = Mathf.Max(1, Mathf.FloorToInt(width / 12f));
            count = Mathf.Min(count, 3);
            float slot = width / count;
            for (int i = 0; i < count; i++)
            {
                float before = (slot - 11f) * 0.35f;
                if (before > 0.4f) AddFlat(before, track);
                FinaleHurdle(0.58f + 0.09f * ((i + stageIndex) % 3));
                float rest = slot - 11f - before;
                if (rest > 0.4f) AddFlat(rest, track);
            }
        }
    }
}
