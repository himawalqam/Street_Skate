using System;
using System.Collections.Generic;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private readonly CampaignStreetLineSections streetLines;
        private readonly List<(float x, float offset, Transform part)> streetLineSplices =
            new List<(float x, float offset, Transform part)>();
        private readonly List<(float from, float to)> streetLineGameplayWindows = new List<(float from, float to)>();
        private Transform routePart;
        private float lastDuctExitX = float.NegativeInfinity;

        internal float AddedStreetLineLength => structure.OffsetX;

        internal bool IsStreetLineRejoin(float x) =>
            streetLineSplices.Exists(splice => Mathf.Abs(splice.x + splice.offset - x) < 0.08f);

        internal float RouteX(float logicalX)
        {
            for (int i = streetLineSplices.Count - 1; i >= 0; i--)
            {
                var splice = streetLineSplices[i];
                if (logicalX >= splice.x) return logicalX + splice.offset;
            }
            return logicalX;
        }

        private void AddFlat(float width, bool track = false)
        {
            // 手工路由里的长平路交给长平路改造接管（长度与端点高度都不变，见 Ranges.cs）。
            if (decorateAuthoredFlat && !buildingFlatFeature)
            {
                if (TryBuildLongFlat(width, track)) return;
                flatRun += width;
            }

            Vector2 end = cursor + Vector2.right * width;
            while (streetLines.NextSplice > cursor.x + 0.5f && streetLines.NextSplice < end.x - 0.5f)
            {
                AddDensityRoof(new Vector2(streetLines.NextSplice, cursor.y), track);
                FlushDeck("Rideable deck - Street line approach");

                // Keep authored distances on the old grid. Move the generated suffix after the route is built.
                float prior = AddedStreetLineLength;
                float offset = prior + streetLines.InsertAt(cursor + Vector2.right * prior, lastDuctExitX);
                routePart = new GameObject("Route after street line " + (streetLineSplices.Count + 1)).transform;
                routePart.SetParent(root, false);
                streetLineSplices.Add((cursor.x, offset, routePart));
                structure.OffsetX = surfaces.OffsetX = markings.OffsetX = roofs.OffsetX = offset;
                Add(cursor);
            }
            AddDensityRoof(end, track);
        }

        /// <summary>
        /// 在当前位置插入下一次挂钩跨楼（按 Plans 里的顺序取下一个 Crossing 组）。
        /// 刻意不走「按绝对 X 找平屋面」的路径：02 关重写后没有任何绝对坐标，
        /// 挂钩位置由路段结构直接决定，避免出现「平屋面找不到锚点」的隐式耦合。
        /// </summary>
        private RooftopStreetLineCrossing HookCrossing(Action<Vector2> buildApproach = null)
        {
            FlushDeck("Rideable deck - Street line approach");
            float prior = AddedStreetLineLength;
            float offset = prior + streetLines.InsertAt(cursor + Vector2.right * prior, lastDuctExitX, buildApproach);
            routePart = new GameObject("Route after street line " + (streetLineSplices.Count + 1)).transform;
            routePart.SetParent(root, false);
            streetLineSplices.Add((cursor.x, offset, routePart));
            structure.OffsetX = surfaces.OffsetX = markings.OffsetX = roofs.OffsetX = offset;
            Add(cursor);
            return streetLines.Anchors[streetLines.Anchors.Count - 1];
        }

        private void FinishStreetLineSplices()
        {
            if (!float.IsPositiveInfinity(streetLines.NextSplice))
                throw new InvalidOperationException($"Stage {stageIndex + 1:00} has no flat rooftop at {streetLines.NextSplice:0.0} m.");

            foreach (var splice in streetLineSplices)
                splice.part.localPosition = Vector3.right * splice.offset;

            Finish = ShiftRoutePoint(Finish);
            for (int i = 0; i < Starts.Count; i++) Starts[i] = RouteX(Starts[i]);
            ShiftRoutePoints(Tags);
            ShiftRoutePoints(Checkpoints);
            ShiftRoutePoints(shortRunCheckpoints);
            ShiftRoutePoints(landmarks);
            ShiftRoutePoints(hazardEdges);
            ShiftRoutePoints(landings);
            ShiftRoutePoints(mainJumpEdges);
            for (int i = 0; i < cameraZones.Count; i++)
            {
                var zone = cameraZones[i];
                cameraZones[i] = (RouteX(zone.from), RouteX(zone.to), zone.height, zone.size, zone.lead);
            }
            for (int i = 0; i < gameplayWindows.Count; i++)
            {
                var window = gameplayWindows[i];
                gameplayWindows[i] = (RouteX(window.from), RouteX(window.to));
            }
            gameplayWindows.AddRange(streetLineGameplayWindows);
        }

        /// <summary>静态审计用：Build 结束后仍未按顺序消费的挂钩计划数。</summary>
        internal int UnconsumedSplicePlans => streetLines.UnconsumedPlans;

        private Vector2 ShiftRoutePoint(Vector2 point) => new Vector2(RouteX(point.x), point.y);

        private void ShiftRoutePoints(List<Vector2> points)
        {
            for (int i = 0; i < points.Count; i++) points[i] = ShiftRoutePoint(points[i]);
        }

        internal void BindStreetLines(RooftopRun run) => streetLines.Bind(run);
    }
}
