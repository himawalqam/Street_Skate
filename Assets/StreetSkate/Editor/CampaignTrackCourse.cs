using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using RouteAction = StreetSkate.RooftopRouteChallenge.Action;
using Step = StreetSkate.RooftopRouteChallenge.Step;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private readonly Transform root;
        private readonly PhysicsMaterial2D contact;
        private readonly int stageIndex;
        private readonly Sprite hazard;
        private readonly Sprite boostArrow;
        private readonly Sprite railCap;
        private readonly Sprite railBeam;
        private readonly Sprite platformPanel;
        private readonly Sprite gateShutter;
        private readonly Sprite gateLamp;
        private readonly List<Vector2> deck = new List<Vector2>();
        private readonly List<Vector2[]> mainDecks = new List<Vector2[]>();
        private readonly CampaignTrackMesh structure = new CampaignTrackMesh();
        private readonly CampaignTrackMesh surfaces = new CampaignTrackMesh();
        private readonly CampaignTrackMesh markings = new CampaignTrackMesh();
        private Vector2 cursor = new Vector2(-7f, 0f);

        public readonly List<RooftopWallTrack> Walls = new List<RooftopWallTrack>();
        public readonly List<RooftopLoopTrack> Loops = new List<RooftopLoopTrack>();
        public readonly List<RooftopLift> Lifts = new List<RooftopLift>();
        public readonly List<Collider2D> Rails = new List<Collider2D>();
        public readonly List<Collider2D> Barriers = new List<Collider2D>();
        public readonly List<RooftopGate> Gates = new List<RooftopGate>();
        public readonly List<RooftopRouteChallenge.Exam> Exams = new List<RooftopRouteChallenge.Exam>();
        public readonly List<Vector2> Tags = new List<Vector2>();
        public readonly List<Vector2> Checkpoints = new List<Vector2>();
        public readonly List<float> Starts = new List<float>();
        public IReadOnlyList<string> Cues => cues;
        public IReadOnlyList<bool> TallShots => tallShots;
        public IReadOnlyList<Vector2> Landmarks => landmarks;
        public IReadOnlyList<Vector2> Branches => branches;
        public IReadOnlyList<Vector2> HazardEdges => hazardEdges;
        public IReadOnlyList<Vector2> Landings => landings;
        public IReadOnlyList<Vector2> MainJumpEdges => mainJumpEdges;
        public string TwoStarHint { get; private set; }
        public string ThreeStarHint { get; private set; }
        public Step[] TwoStarSteps { get; private set; }
        public Step[] ThreeStarSteps { get; private set; }
        public Vector2 Finish { get; private set; }

        private readonly List<string> cues = new List<string>();
        private readonly List<bool> tallShots = new List<bool>();
        private readonly List<Vector2> landmarks = new List<Vector2>();
        private readonly List<Vector2> branches = new List<Vector2>();
        private readonly List<Vector2> hazardEdges = new List<Vector2>();
        private readonly List<Vector2> landings = new List<Vector2>();
        private readonly List<Vector2> mainJumpEdges = new List<Vector2>();

        public CampaignTrackCourse(Transform root, PhysicsMaterial2D contact, int index, Sprite hazard, Sprite boostArrow)
        {
            this.root = root;
            this.contact = contact;
            stageIndex = index;
            this.hazard = hazard;
            this.boostArrow = boostArrow;
            const string variantFolder = "Assets/StreetSkate/Art/Rail Variants/";
            railCap = AssetDatabase.LoadAssetAtPath<Sprite>(variantFolder + "Rail Cap.png");
            railBeam = AssetDatabase.LoadAssetAtPath<Sprite>(variantFolder + "Rail Beam.png");
            platformPanel = AssetDatabase.LoadAssetAtPath<Sprite>(variantFolder + "Platform Panel.png");
            gateShutter = AssetDatabase.LoadAssetAtPath<Sprite>(variantFolder + "Gate Shutter.png");
            gateLamp = AssetDatabase.LoadAssetAtPath<Sprite>(variantFolder + "Gate Lamp.png");
        }

        public Mesh Build()
        {
            deck.Add(cursor);
            Flat(13f);
            Action buildRoute = stageIndex switch
            {
                0 => FirstPush,
                1 => RailSchool,
                2 => RooftopSteps,
                3 => MorningCircuit,
                4 => LoadingDocks,
                5 => CraneYard,
                6 => ScaffoldLine,
                7 => ShiftChange,
                8 => Waterfront,
                9 => Breakwater,
                10 => ContainerRoofs,
                11 => HarborCircuit,
                12 => AmberLine,
                13 => SunsetRelay,
                14 => LongShadows,
                15 => LastLight,
                16 => NeonEntry,
                17 => NightFreight,
                18 => SkylineRelay,
                19 => MidnightRun,
                _ => throw new ArgumentOutOfRangeException(nameof(stageIndex))
            };
            buildRoute();
            int signatureCheckpoints = Checkpoints.Count;
            int signatureExams = Exams.Count;
            int missing = signatureCheckpoints + 1 - signatureExams;
            if (missing > 1)
            {
                for (int i = 0; i < missing - 1; i++)
                {
                    Vector2 point = Checkpoints[signatureExams + i];
                    Exams.Add(new RooftopRouteChallenge.Exam(
                        new[] { new Step(RouteAction.Traverse, point, new Vector2(1.2f, 0.8f)) },
                        "滑过检查点", "已通过检查点"));
                }
            }
            ExtendCourse();

            Finish = cursor + Vector2.right * 3.5f;
            if (missing > 0)
            {
                Exams.Add(new RooftopRouteChallenge.Exam(
                    new[] { new Step(RouteAction.Traverse, Finish, new Vector2(1.2f, 0.8f)) },
                    "滑过终点", "已通过终点"));
            }
            Marker(Finish, true);
            Flat(10f);
            FlushDeck();
            return structure.Build(surfaces, markings);
        }

        internal float DeckHeightAt(float x, float fallback)
        {
            foreach (Vector2[] path in mainDecks)
            {
                if (x < path[0].x || x > path[path.Length - 1].x) continue;

                for (int i = 1; i < path.Length; i++)
                {
                    Vector2 start = path[i - 1];
                    Vector2 end = path[i];
                    if (x > end.x) continue;

                    float span = end.x - start.x;
                    return span > 0f ? Mathf.Lerp(start.y, end.y, (x - start.x) / span) : end.y;
                }
            }

            return fallback;
        }

        private void Segment(string cue, bool tall, Vector2 landmarkOffset, float branchOffset = -1f, bool checkpoint = true)
        {
            Starts.Add(cursor.x - 3.5f);
            cues.Add(cue);
            tallShots.Add(tall);
            landmarks.Add(cursor + landmarkOffset);
            if (checkpoint && (Starts.Count > 1 || branchOffset >= 0f))
            {
                Checkpoints.Add(cursor + Vector2.up * 0.05f);
                Marker(cursor, false);
            }

            if (branchOffset >= 0f)
            {
                branches.Add(cursor + Vector2.right * branchOffset);
            }
        }

        private void Goals(string twoStarHint, Step[] twoStarSteps, string threeStarHint, params Step[] threeStarSteps)
        {
            TwoStarHint = twoStarHint;
            TwoStarSteps = twoStarSteps;
            ThreeStarHint = threeStarHint;
            ThreeStarSteps = threeStarSteps;
        }

        private void Slope(float width, float change)
        {
            Vector2 start = cursor;
            Profile(width, t => change * Ease(t));
            Support(Vector2.Lerp(start, cursor, 0.5f), Mathf.Min(start.y, cursor.y) - 2.2f);
        }

        private void Roller(float width, float height)
        {
            Vector2 start = cursor;
            Profile(width, t => height * Mathf.Pow(Mathf.Sin(t * Mathf.PI), 2f));
            Vector2 crest = start + new Vector2(width * 0.5f, height);
            Support(crest, start.y - 2.4f);
            Tags.Add(crest + Vector2.up * 0.68f);
        }

        private void CircularRamp(float radius, float degrees)
        {
            Vector2 start = cursor;
            Vector2 center = start + Vector2.up * radius;
            float radians = degrees * Mathf.Deg2Rad;
            int samples = Mathf.CeilToInt(radius * radians / 0.15f);
            for (int i = 1; i <= samples; i++)
            {
                float angle = radians * i / samples;
                Add(center + radius * new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)));
            }

            Support(Vector2.Lerp(start, cursor, 0.65f), start.y - 2.4f);
            Plate(start);
        }

        private void Bowl(float depth, float descent, float floor, float rise, float exitRaise = 0f)
        {
            Slope(descent, -depth);
            Flat(floor);
            Slope(rise, depth + exitRaise);
            Plate(cursor - Vector2.right * 0.5f);
        }

        private void Stairs(int steps, float rise, float tread, float bevel = 0f, float treadDropShare = 0f)
        {
            Vector2 crest = cursor;
            float treadDrop = rise * treadDropShare;
            for (int step = 0; step < steps; step++)
            {
                Add(cursor + new Vector2(tread - bevel, -treadDrop));
                Add(cursor + new Vector2(bevel, -(rise - treadDrop)));
            }

            Support(crest, cursor.y - 1.9f);
            Support(cursor, cursor.y - 1.9f);
            Tags.Add(crest + new Vector2(1.4f, 0.55f));
        }

        private readonly struct Surface
        {
            public readonly Vector2 Start;
            public readonly Vector2 End;
            public readonly EdgeCollider2D Collider;

            public Surface(Vector2 start, Vector2 end, EdgeCollider2D collider)
            {
                Start = start;
                End = end;
                Collider = collider;
            }
        }

        private readonly struct Crossing
        {
            public readonly Vector2 Lip;
            public readonly Vector2 Landing;
            public readonly float Width;
            public readonly float ExitRise;
            public readonly Surface Upper;

            public Crossing(Vector2 lip, Vector2 landing, float width, float exitRise, Surface upper = default)
            {
                Lip = lip;
                Landing = landing;
                Width = width;
                ExitRise = exitRise;
                Upper = upper;
            }
        }

        private Surface UpperDeck(string name, Vector2 start, Vector2 end, Color32? tint = null)
        {
            Vector2[] points = { start, end };
            EdgeCollider2D edge = OneWayEdge(name, points, 0.022f);
            Color32 color = tint ?? new Color32(214, 236, 249, 255);
            surfaces.Ribbon(points, 0.46f, 1.15f, color, edge.edgeRadius, vertical: true);
            Support(Vector2.Lerp(start, end, 0.24f), Mathf.Min(start.y, end.y) - 2.8f);
            Support(Vector2.Lerp(start, end, 0.82f), Mathf.Min(start.y, end.y) - 2.8f);
            Plate(start + Vector2.right * 0.38f);
            Tags.Add(Vector2.Lerp(start, end, 0.32f) + Vector2.up * 0.64f);
            Tags.Add(Vector2.Lerp(start, end, 0.72f) + Vector2.up * 0.64f);
            return new Surface(start, end, edge);
        }

        private Surface Rail(string name, Vector2 start, Vector2 end, float floor)
        {
            Vector2[] points = { start, end };
            // 第二关的下线允许从栏头侧下方通过，单向栏只接住从上方落下的板。
            EdgeCollider2D rail = OneWayEdge(name, points, 0.045f, stageIndex == 1 ? 100f : 170f);
            Rails.Add(rail);
            surfaces.Ribbon(points, 0.13f, 1.25f, Color.white, rail.edgeRadius, coping: true);
            for (int post = 0; post < 4; post++)
            {
                Vector2 top = Vector2.Lerp(start, end, post / 3f);
                structure.Beam(new Vector2(top.x, Mathf.Min(top.y - 0.25f, floor)), top, 0.095f,
                    new Color32(95, 128, 152, 255));
                Tags.Add(top + Vector2.up * 0.64f);
            }

            if (railCap != null)
            {
                Decal("Rail cap", railCap, start, new Vector2(0.6f, 0.6f), 0f);
                Decal("Rail cap", railCap, end, new Vector2(0.6f, 0.6f), 0f);
            }

            return new Surface(start, end, rail);
        }

        private EdgeCollider2D OneWayEdge(string name, Vector2[] points, float radius, float surfaceArc = 170f)
        {
            EdgeCollider2D edge = Edge(name, points, radius);
            edge.usedByEffector = true;
            PlatformEffector2D effector = edge.gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = surfaceArc;
            return edge;
        }

        private Crossing Gap(float distance, float drop, float landingWidth, float exitRise = 0f)
        {
            Vector2 lip = cursor;
            Vector2 landing = lip + new Vector2(distance, -drop);
            FlushDeck();
            hazardEdges.Add(lip);
            RecordLanding(landing);
            mainJumpEdges.Add(lip);
            for (int i = 1; i <= 3; i++)
            {
                float t = i * 0.25f;
                Tags.Add(Vector2.Lerp(lip, landing, t) + Vector2.up * (0.62f + 1.24f * Mathf.Sin(t * Mathf.PI)));
            }

            ResumeDeck(landing, landingWidth, exitRise);
            return new Crossing(lip, landing, landingWidth, exitRise);
        }

        private void RecordLanding(Vector2 landing)
        {
            landings.Add(landing);
            Support(landing + Vector2.right * 0.58f, landing.y - 2.6f);
        }

        private void ResumeDeck(Vector2 landing, float width, float exitRise)
        {
            Add(landing);
            if (Mathf.Approximately(exitRise, 0f))
            {
                Flat(width);
            }
            else
            {
                Slope(width, exitRise);
            }
        }

        private static Step SurfaceStep(RouteAction action, Surface surface)
        {
            Vector2 delta = surface.End - surface.Start;
            Vector2 bounds = new Vector2(delta.x * 0.5f + 0.35f, Mathf.Abs(delta.y) * 0.5f + 0.42f);
            return new Step(action, (surface.Start + surface.End) * 0.5f, bounds, surface.Collider);
        }

        private static Step RailExit(Surface rail)
        {
            return new Step(RouteAction.Ollie, rail.End + new Vector2(-0.48f, 0.06f), new Vector2(2.55f, 0.65f), rail.Collider);
        }

        private static Step OllieAt(Vector2 lip, float halfWidth = 2.6f)
        {
            return new Step(RouteAction.Ollie, lip + Vector2.up * 0.08f, new Vector2(halfWidth, 1.1f));
        }

        private static Step LandZone(Vector2 center, float halfWidth, float halfHeight)
        {
            return new Step(RouteAction.Land, center, new Vector2(halfWidth, halfHeight));
        }

        private static Step Land(Crossing crossing)
        {
            Vector2 center = crossing.Landing + new Vector2(crossing.Width * 0.48f, crossing.ExitRise * 0.5f + 0.06f);
            Vector2 bounds = new Vector2(crossing.Width * 0.5f + 0.18f, Mathf.Abs(crossing.ExitRise) * 0.5f + 0.46f);
            return new Step(RouteAction.Land, center, bounds);
        }

        private static Step LandAlternatives(Crossing crossing, Surface upper)
        {
            float floor = crossing.Landing.y + Mathf.Min(0f, crossing.ExitRise);
            float ceiling = Mathf.Max(upper.Start.y, upper.End.y);
            float halfHeight = (ceiling - floor) * 0.5f + 0.46f;
            Vector2 center = new Vector2(crossing.Landing.x + crossing.Width * 0.48f, (ceiling + floor) * 0.5f);
            return LandZone(center, crossing.Width * 0.5f + 0.18f, halfHeight);
        }

        private static Step Air(Crossing crossing)
        {
            Vector2 center = (crossing.Lip + crossing.Landing) * 0.5f + Vector2.up;
            return new Step(RouteAction.Air, center, new Vector2(0.42f, Mathf.Abs(crossing.Lip.y - crossing.Landing.y) + 3.45f));
        }

        private static Step LoopStep(RooftopLoopTrack track)
        {
            return new Step(RouteAction.Loop, track.Entry + Vector2.up * 0.25f, new Vector2(1.45f, 0.85f), track);
        }

        private RooftopLoopTrack BoostLoop(float radius, bool elevated)
        {
            const float stripLength = 12.5f;
            Vector2 strip = cursor;
            if (elevated)
            {
                float elevation = 1.36f;
                Vector2 approach = cursor;
                Vector2 upperStart = approach + new Vector2(5.1f, elevation);
                strip = upperStart + Vector2.right * 0.6f;
                Vector2 entry = strip + Vector2.right * (stripLength + 2f);
                UpperDeck("Elevated steel loop runway", upperStart, entry + Vector2.right * (radius + 6f));
                Slope(10f, -0.65f);
                Flat(entry.x + radius + 7f - cursor.x);
                BoostStrip(strip, stripLength);
                return SteelLoop(entry, strip.x, radius, stripLength);
            }

            Flat(stripLength + 2f);
            RooftopLoopTrack loop = SteelLoop(cursor, strip.x, radius, stripLength);
            BoostStrip(strip, stripLength);
            Flat(radius + 4.7f);
            return loop;
        }

        private RooftopLoopTrack GravityLoop(float radius, bool elevated)
        {
            float drop = 3.15f * (radius - 0.64f) - 0.8f;
            if (!elevated)
            {
                Vector2 crest = GravityRunIn(drop, 20f, 1.6f);
                RooftopLoopTrack loop = SteelLoop(cursor, crest.x, radius, 0f);
                Flat(radius + 4f);
                return loop;
            }

            Vector2 basePoint = cursor;
            float rise = drop + 2.35f;
            Slope(21f, rise);
            Vector2 fork = cursor;
            Vector2 upperStart = fork + new Vector2(2.1f, 1.7f);
            const float descent = 25f;
            const float entryFlat = 1.8f;
            Vector2 approachEnd = new Vector2(upperStart.x + descent, basePoint.y + 1.4f);
            Vector2 entry = approachEnd + Vector2.right * entryFlat;
            Vector2 end = entry + Vector2.right * (radius + 5.2f);
            const int samples = 100;
            var upper = new Vector2[samples + 2];
            for (int i = 0; i <= samples; i++)
            {
                float t = i / (float)samples;
                upper[i] = new Vector2(Mathf.Lerp(upperStart.x, approachEnd.x, t), Mathf.Lerp(upperStart.y, approachEnd.y, Ease(t)));
            }
            upper[samples + 1] = end;
            EdgeCollider2D edge = OneWayEdge("High gravity approach and loop floor", upper, 0.018f);
            surfaces.Ribbon(upper, 0.58f, 1.15f, Color.white, edge.edgeRadius, vertical: true);
            Support(upper[12], basePoint.y - 2.5f);
            Support(upper[46], basePoint.y - 2.5f);
            Support(upper[76], basePoint.y - 2.5f);
            Plate(upperStart + Vector2.right * 0.44f);
            Tags.Add(upperStart + Vector2.up * 0.65f);

            Slope(25f, -(rise + 0.8f));
            Flat(end.x - cursor.x + 1.3f);
            return SteelLoop(entry, upperStart.x, radius, 0f);
        }

        private RooftopLoopTrack SteelLoop(Vector2 entry, float approachStart, float radius, float boostLength)
        {
            Vector2 center = entry + Vector2.up * radius;
            GameObject holder = Child(boostLength > 0f ? "Steel loop / boost strip" : "Steel loop / gravity run-in");
            holder.transform.localPosition = center;
            const int halfSamples = 64;
            var rising = new Vector2[halfSamples + 1];
            var returning = new Vector2[halfSamples + 1];
            var ribbon = new Vector2[halfSamples * 2 + 1];
            for (int sample = 0; sample <= halfSamples; sample++)
            {
                float angle = sample * Mathf.PI / halfSamples;
                Vector2 offset = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * radius;
                rising[sample] = offset;
                returning[sample] = -offset;
            }

            rising[0] = Vector2.down * radius;
            returning[halfSamples] = rising[0];
            rising[halfSamples] = Vector2.up * radius;
            returning[0] = rising[halfSamples];
            for (int i = 0; i <= halfSamples; i++)
            {
                ribbon[i] = center + rising[i];
                ribbon[halfSamples + i] = center + returning[i];
            }

            EdgeCollider2D riseEdge = LoopEdge(holder.transform, "Rising steel arc", rising);
            EdgeCollider2D returnEdge = LoopEdge(holder.transform, "Return steel arc", returning);
            surfaces.Ribbon(ribbon, 0.61f, 1.15f, Color.white, riseEdge.edgeRadius);
            riseEdge.useAdjacentStartPoint = true;
            riseEdge.adjacentStartPoint = rising[0] + Vector2.left * 0.25f;
            riseEdge.useAdjacentEndPoint = true;
            riseEdge.adjacentEndPoint = returning[1];
            returnEdge.useAdjacentStartPoint = true;
            returnEdge.adjacentStartPoint = rising[halfSamples - 1];
            returnEdge.useAdjacentEndPoint = true;
            returnEdge.adjacentEndPoint = returning[halfSamples] + Vector2.right * 0.25f;

            RooftopLoopTrack loop = holder.AddComponent<RooftopLoopTrack>();
            var data = new SerializedObject(loop);
            data.FindProperty("risingArc").objectReferenceValue = riseEdge;
            data.FindProperty("returnArc").objectReferenceValue = returnEdge;
            data.FindProperty("radius").floatValue = radius;
            data.FindProperty("approachLength").floatValue = entry.x - approachStart;
            data.FindProperty("boostLength").floatValue = boostLength;
            data.ApplyModifiedPropertiesWithoutUndo();
            Loops.Add(loop);

            for (int sample = 12; sample < ribbon.Length - 8; sample += 16)
            {
                Vector2 inward = (center - ribbon[sample]).normalized;
                Tags.Add(ribbon[sample] + inward * 0.67f);
            }

            Support(entry + Vector2.right * (radius + 0.28f), entry.y - 2.3f);
            Support(entry - Vector2.right * (radius + 0.28f), entry.y - 2.3f);
            Plate(entry - Vector2.right * 0.65f);
            return loop;
        }

        private Crossing WallTransfer(float wallHeight, float gap, float width, float landingHeight,
            float upperHeight = 0f, float exitRise = 0f, float climb = 20f, float upperSpan = 0f)
        {
            float drop = wallHeight + 2.6f;
            Vector2 crest = GravityRunIn(drop, climb, 2.6f);
            Vector2 origin = cursor;
            const float run = 5.4f;
            Profile(run, t => wallHeight * t * t, 0.14f);
            Vector2 lip = cursor;
            EdgeCollider2D surface = FlushDeck("Wallride run-in and lip");
            GameObject holder = Child("Wall transfer");
            holder.transform.localPosition = crest;
            var track = holder.AddComponent<RooftopWallTrack>();
            var data = new SerializedObject(track);
            data.FindProperty("surface").objectReferenceValue = surface;
            data.FindProperty("launchLip").vector2Value = lip - crest;
            data.ApplyModifiedPropertiesWithoutUndo();
            Walls.Add(track);

            Plate(origin - Vector2.right * 1.2f);
            Support(lip - new Vector2(0.45f, 0.82f), origin.y - 2.15f);
            for (int i = 1; i <= 3; i++)
            {
                float t = 0.32f + i * 0.17f;
                Vector2 point = origin + new Vector2(run * t, wallHeight * t * t);
                Vector2 tangent = new Vector2(run, 2f * wallHeight * t);
                Vector2 normal = Vector2.Perpendicular(tangent.normalized);
                float angle = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg;
                Arrow(point - normal * 0.31f, angle);
            }

            Vector2 landing = lip + new Vector2(gap, landingHeight - wallHeight);
            RecordLanding(landing);
            Tags.Add(lip + new Vector2(gap * 0.35f, 1.1f));
            Tags.Add(lip + new Vector2(gap * 0.8f, 1.05f));
            Surface upper = default;
            if (upperHeight > 0f)
            {
                Vector2 upperStart = landing + new Vector2(0.75f, upperHeight);
                Vector2 upperEnd = landing + new Vector2(width - 0.45f + upperSpan, upperHeight + exitRise * 0.48f);
                upper = UpperDeck("Upper transfer landing", upperStart, upperEnd);
                landings.Add(upperStart);
            }

            ResumeDeck(landing, width, exitRise);
            return new Crossing(lip, landing, width, exitRise, upper);
        }


        private EdgeCollider2D LoopEdge(Transform holder, string name, Vector2[] points)
        {
            var segment = new GameObject(name);
            segment.transform.SetParent(holder, false);
            var edge = segment.AddComponent<EdgeCollider2D>();
            edge.points = points;
            edge.edgeRadius = 0.018f;
            edge.sharedMaterial = contact;
            return edge;
        }

        private void Support(Vector2 top, float floor)
        {
            Color32 steel = new Color32(72, 107, 133, 255);
            Color32 footing = new Color32(58, 84, 108, 255);
            structure.Beam(new Vector2(top.x, floor - 7f), new Vector2(top.x, floor), 0.57f, footing);
            structure.Beam(new Vector2(top.x + 1.7f, floor - 7f), new Vector2(top.x + 1.7f, floor), 0.46f, footing);
            structure.Beam(new Vector2(top.x, floor), top, 0.34f, steel);
            structure.Beam(new Vector2(top.x + 1.7f, floor), top - Vector2.up * 0.7f, 0.19f, steel);
            structure.Beam(new Vector2(top.x - 0.45f, floor + 0.09f), new Vector2(top.x + 2.0f, floor + 0.09f), 0.2f, steel);
        }

        private Vector2 GravityRunIn(float height, float climb, float runOut)
        {
            const float descent = 25f;
            Vector2 start = cursor;
            Profile(climb, t => height * Ease(t));
            Vector2 crest = cursor;
            Profile(descent, t => -height * Ease(t));
            float footing = start.y - 2.3f;
            Support(start + new Vector2(climb * 0.55f, height * Ease(0.55f)), footing);
            Support(crest, footing);
            Support(crest + new Vector2(descent * 0.55f, -height * Ease(0.55f)), footing);
            Flat(runOut);
            return crest;
        }

        private void Marker(Vector2 point, bool finish)
        {
            Color32 post = new Color32(93, 136, 160, 255);
            Color32 beacon = finish ? new Color32(255, 202, 80, 255) : new Color32(106, 245, 208, 255);
            float height = finish ? 2.9f : 1.85f;
            structure.Beam(point, point + Vector2.up * height, 0.19f, post);
            for (int i = 0; i < 3; i++)
            {
                Vector2 offset = new Vector2(0.27f, height - 0.22f * i);
                markings.Beam(point + offset - Vector2.right * 0.22f, point + offset + Vector2.right * 0.22f, 0.11f, beacon, true);
            }
        }

        private void Plate(Vector2 point)
        {
            Decal("Hazard stripe", hazard, point + Vector2.down * 0.13f, new Vector2(1.05f, 0.64f), 0f);
        }

        private void RailSchoolBarrier(string name, Vector2 floor, float width, float height)
        {
            GameObject obstacle = Child(name);
            obstacle.transform.localPosition = floor + Vector2.up * (height * 0.5f);
            var box = obstacle.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, height);
            box.sharedMaterial = contact;
            Barriers.Add(box);
            RailSchoolSprite(obstacle, name, box.size);
            Plate(floor - Vector2.right * 1.4f);
        }

        private void RailSchoolGate(Vector2 floor)
        {
            GameObject frame = Child("Signal gate");
            frame.transform.localPosition = floor;
            GameObject panel = Child("Signal shutter");
            panel.transform.SetParent(frame.transform, false);
            panel.transform.localPosition = Vector2.up * 1.16f;
            var blocker = panel.AddComponent<BoxCollider2D>();
            blocker.size = new Vector2(0.65f, 2.32f);
            blocker.sharedMaterial = contact;
            Barriers.Add(blocker);
            RailSchoolSprite(panel, "Signal shutter", new Vector2(1.68f, 2.32f));

            Vector2 top = floor + Vector2.up * 4.2f;
            var steel = new Color32(84, 119, 140, 255);
            structure.Beam(floor - Vector2.right * 0.95f, top - Vector2.right * 0.95f, 0.22f, steel);
            structure.Beam(floor + Vector2.right * 0.95f, top + Vector2.right * 0.95f, 0.22f, steel);
            structure.Beam(top - Vector2.right, top + Vector2.right, 0.22f, steel);
            Plate(floor - Vector2.right * 6.5f);

            GameObject lamp = Child("Gate signal");
            lamp.transform.SetParent(frame.transform, false);
            lamp.transform.localPosition = new Vector2(-1.02f, 2.48f);
            SpriteRenderer signal = RailSchoolSprite(lamp, "Low yellow hurdle", new Vector2(0.65f, 0.43f));
            signal.color = new Color32(246, 93, 69, 255);
            var gate = frame.AddComponent<RooftopGate>();
            var data = new SerializedObject(gate);
            data.FindProperty("panel").objectReferenceValue = panel.transform;
            data.FindProperty("blocker").objectReferenceValue = blocker;
            data.FindProperty("signal").objectReferenceValue = signal;
            data.FindProperty("startDistance").floatValue = 7.5f;
            data.ApplyModifiedPropertiesWithoutUndo();
            Gates.Add(gate);
        }

        /// <summary>通用节奏闸门：startDistance 控制起振距离，phaseOffset 控制开合相位。</summary>
        private void TimingGate(Vector2 floor, float startDistance, float phaseOffset)
        {
            GameObject frame = Child("Signal gate");
            frame.transform.localPosition = floor;
            GameObject panel = Child("Signal shutter");
            panel.transform.SetParent(frame.transform, false);
            panel.transform.localPosition = Vector2.up * 1.16f;
            var blocker = panel.AddComponent<BoxCollider2D>();
            blocker.size = new Vector2(0.72f, 2.32f);
            blocker.sharedMaterial = contact;
            Barriers.Add(blocker);
            SpriteRenderer shutterArt = panel.AddComponent<SpriteRenderer>();
            shutterArt.sprite = gateShutter;
            shutterArt.sortingOrder = 5;
            Vector3 shutterBounds = gateShutter.bounds.size;
            panel.transform.localScale = new Vector3(1.68f / shutterBounds.x, 2.32f / shutterBounds.y, 1f);

            GameObject lamp = Child("Gate signal");
            lamp.transform.SetParent(frame.transform, false);
            lamp.transform.localPosition = new Vector2(-1.02f, 2.48f);
            SpriteRenderer signal = lamp.AddComponent<SpriteRenderer>();
            signal.sprite = gateLamp;
            signal.sortingOrder = 6;

            var gate = frame.AddComponent<RooftopGate>();
            var data = new SerializedObject(gate);
            data.FindProperty("panel").objectReferenceValue = panel.transform;
            data.FindProperty("blocker").objectReferenceValue = blocker;
            data.FindProperty("signal").objectReferenceValue = signal;
            data.FindProperty("startDistance").floatValue = startDistance;
            data.FindProperty("phaseOffset").floatValue = phaseOffset;
            data.ApplyModifiedPropertiesWithoutUndo();
            Gates.Add(gate);
            Plate(floor - Vector2.right * 6.5f);
        }

        /// <summary>垂直移动平台：需要读节奏后起跳，不靠数值提升难度。</summary>
        private void MovingPlatform(Vector2 floor, float width, float travel, float period)
        {
            GameObject platform = Child("Moving platform");
            platform.transform.localPosition = floor + Vector2.up * 0.35f;
            var body = platform.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var box = platform.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, 0.3f);
            box.sharedMaterial = contact;
            SpriteRenderer art = platform.AddComponent<SpriteRenderer>();
            art.sprite = platformPanel;
            art.sortingOrder = 4;
            Vector3 panelBounds = platformPanel.bounds.size;
            platform.transform.localScale = new Vector3(width / panelBounds.x, 0.3f / panelBounds.y, 1f);

            var lift = platform.AddComponent<RooftopLift>();
            var data = new SerializedObject(lift);
            data.FindProperty("travel").floatValue = travel;
            data.FindProperty("period").floatValue = period;
            data.ApplyModifiedPropertiesWithoutUndo();
            Lifts.Add(lift);
            Support(floor + Vector2.right * (width * 0.5f), floor.y - 2.1f);
            Tags.Add(floor + new Vector2(width * 0.5f, 0.68f));
        }

        private void RailSchoolTakeoff(Vector2 lip, float angle = 0f)
        {
            Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            for (int i = 1; i <= 3; i++)
            {
                Arrow(lip - direction * (0.22f + 0.43f * i) + Vector2.down * 0.12f, angle);
            }
        }

        private void RailSchoolIndustrialProp(string name, Vector2 point, float width)
        {
            const string folder = "Assets/StreetSkate/Art/Rail School Industrial/";
            string path = folder + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            float scale = width / sprite.bounds.size.x;
            Decal(name, sprite, point, Vector2.one * scale, 0f);
        }

        private static SpriteRenderer RailSchoolSprite(GameObject target, string spriteName, Vector2 size)
        {
            const string atlas = "Assets/StreetSkate/Art/RailSchoolHazards.png";
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(atlas))
            {
                if (!(asset is Sprite sprite) || sprite.name != spriteName) continue;

                var art = new GameObject(spriteName + " art");
                art.transform.SetParent(target.transform, false);
                var renderer = art.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                Vector3 bounds = sprite.bounds.size;
                art.transform.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, 1f);
                renderer.sortingOrder = 5;
                return renderer;
            }

            throw new InvalidOperationException("Missing Rail School sprite: " + spriteName);
        }

        private void BoostStrip(Vector2 start, float length)
        {
            Vector2 edge = start + Vector2.down * 0.16f;
            markings.Beam(edge, edge + Vector2.right * length, 0.24f, Color.white);
            for (float x = 0.6f; x < length - 0.35f; x += 1.1f)
            {
                Arrow(edge + Vector2.right * x, 0f);
            }
        }

        private void Arrow(Vector2 point, float angle)
        {
            Decal("Track direction arrow", boostArrow, point, new Vector2(0.64f, 0.43f), angle);
        }

        private void Decal(string name, Sprite sprite, Vector2 point, Vector2 scale, float angle)
        {
            var renderer = Child(name).AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 3;
            renderer.transform.localPosition = point;
            renderer.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            renderer.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        }

        private void Flat(float width)
        {
            Vector2 start = cursor;
            Add(cursor + Vector2.right * width);
            for (float x = 3.5f; x < width - 1f; x += 4.7f)
            {
                if (start.x + x >= 3f) Tags.Add(start + new Vector2(x, 0.64f));
            }
            if (width > 9f)
            {
                for (float x = 3f; x < width - 2f; x += 7f)
                {
                    Support(start + Vector2.right * x, start.y - 2.3f);
                }
            }
        }

        private void Profile(float width, Func<float, float> height, float sampleSpacing = 0.28f)
        {
            Vector2 start = cursor;
            int samples = Mathf.CeilToInt(width / sampleSpacing);
            for (int i = 1; i <= samples; i++)
            {
                float t = i / (float)samples;
                Add(start + new Vector2(width * t, height(t)));
            }
        }

        private void Add(Vector2 point)
        {
            cursor = point;
            deck.Add(point);
        }

        private EdgeCollider2D FlushDeck(string name = "Rideable deck")
        {
            EdgeCollider2D edge = null;
            if (deck.Count >= 2)
            {
                Vector2[] points = deck.ToArray();
                mainDecks.Add(points);
                edge = Edge(name, points, 0.018f);
                surfaces.Ribbon(deck, 0.78f, 1.25f, Color.white, edge.edgeRadius, vertical: true);
            }
            deck.Clear();
            return edge;
        }

        private EdgeCollider2D Edge(string name, Vector2[] points, float radius)
        {
            var edge = Child(name).AddComponent<EdgeCollider2D>();
            edge.points = points;
            edge.edgeRadius = radius;
            edge.sharedMaterial = contact;
            return edge;
        }

        private GameObject Child(string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(root, false);
            return child;
        }

        private static float Ease(float t) => 0.5f - 0.5f * Mathf.Cos(Mathf.PI * t);
    }
}
