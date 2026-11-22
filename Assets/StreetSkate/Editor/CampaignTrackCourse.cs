using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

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
        private readonly List<bool> trackSegments = new List<bool>();
        private readonly List<Vector2[]> mainDecks = new List<Vector2[]>();
        private readonly CampaignTrackMesh structure = new CampaignTrackMesh();
        private readonly CampaignTrackMesh surfaces = new CampaignTrackMesh();
        private readonly CampaignTrackMesh markings = new CampaignTrackMesh();
        private readonly CampaignTrackMesh roofs = new CampaignTrackMesh();
        private Vector2 cursor = new Vector2(-7f, 0f);

        public readonly List<RooftopWallTrack> Walls = new List<RooftopWallTrack>();
        public readonly List<RooftopLoopTrack> Loops = new List<RooftopLoopTrack>();
        public readonly List<RooftopLift> Lifts = new List<RooftopLift>();
        public readonly List<Collider2D> Rails = new List<Collider2D>();
        public readonly List<Collider2D> TransferRails = new List<Collider2D>();
        public readonly List<Collider2D> Barriers = new List<Collider2D>();
        public readonly List<RooftopGate> Gates = new List<RooftopGate>();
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
        public IReadOnlyList<(float x, string text)> JumpCues => jumpCues;
        public IReadOnlyList<(float from, float to, float height, float size, float lead)> CameraZones => cameraZones;
        internal IReadOnlyList<Vector2[]> MainDecks => mainDecks;
        internal int? RemovedLoadingApronIndex { get; private set; }
        public Vector2 Finish { get; private set; }
        public Collider2D GantryEntryRail { get; private set; }
        public Collider2D GantryBridge { get; private set; }
        public Collider2D GantryExitRail { get; private set; }
        public Collider2D GantryLanding { get; private set; }

        private readonly List<string> cues = new List<string>();
        private readonly List<bool> tallShots = new List<bool>();
        private readonly List<Vector2> landmarks = new List<Vector2>();
        private readonly List<Vector2> branches = new List<Vector2>();
        private readonly List<Vector2> hazardEdges = new List<Vector2>();
        private readonly List<Vector2> landings = new List<Vector2>();
        private readonly List<Vector2> mainJumpEdges = new List<Vector2>();
        private readonly List<Vector2> checkpointCandidates = new List<Vector2>();
        private readonly List<(float x, string text)> jumpCues = new List<(float x, string text)>();
        private readonly List<(float from, float to, float height, float size, float lead)> cameraZones =
            new List<(float from, float to, float height, float size, float lead)>();

        public CampaignTrackCourse(Transform root, PhysicsMaterial2D contact, int index, Sprite hazard, Sprite boostArrow)
        {
            this.root = root;
            this.contact = contact;
            stageIndex = index;
            this.hazard = hazard;
            this.boostArrow = boostArrow;
            streetLines = new CampaignStreetLineSections(root, contact, stageIndex);
            const string variantFolder = "Assets/StreetSkate/Art/Rail Variants/";
            railCap = AssetDatabase.LoadAssetAtPath<Sprite>(variantFolder + "Rail Cap.png");
            railBeam = AssetDatabase.LoadAssetAtPath<Sprite>(variantFolder + "Rail Beam.png");
            platformPanel = AssetDatabase.LoadAssetAtPath<Sprite>(variantFolder + "Platform Panel.png");
            gateShutter = AssetDatabase.LoadAssetAtPath<Sprite>(variantFolder + "Gate Shutter.png");
            gateLamp = AssetDatabase.LoadAssetAtPath<Sprite>(variantFolder + "Gate Lamp.png");
        }

        public Mesh Build(float spawnX)
        {
            Add(cursor);
            Flat(13f);
            const float finishOffset = 3.5f;
            const float finishRunout = 6f;
            CampaignStageTuning.Plan plan = CampaignStageTuning.For(stageIndex + 1);
            float finalRunoutStart = spawnX + plan.TargetSpan - finishOffset - finishRunout;
            Action buildRoute = stageIndex switch
            {
                0 => FirstPush,
                1 => RailSchool,
                2 => RooftopSteps,
                3 => () => MorningCircuit(finalRunoutStart),
                4 => () => LoadingDocks(finalRunoutStart),
                5 => () => CraneYard(finalRunoutStart),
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
            if (stageIndex == 2)
            {
                ExtendRooftopSteps(finalRunoutStart, plan.Demand);
            }
            else if (stageIndex < 3 || stageIndex > 14)
            {
                BuildFinale(plan);
                BuildExtension(plan, finalRunoutStart);
            }
            QuietFlat(finishRunout);

            Finish = cursor + Vector2.right * finishOffset;
            PlaceCheckpoints(spawnX);
            Marker(Finish, true);
            Flat(10f);
            FlushDeck();
            FinishStreetLineSplices();
            return structure.Build(roofs, surfaces, markings);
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
                checkpointCandidates.Add(cursor);
            }

            if (branchOffset >= 0f)
            {
                branches.Add(cursor + Vector2.right * branchOffset);
            }
        }

        private void PlaceCheckpoints(float spawnX)
        {
            if (stageIndex >= 3 && stageIndex <= 6)
            {
                foreach (Vector2 point in checkpointCandidates) AddCheckpoint(point);
                return;
            }

            float span = Finish.x - spawnX;
            int legs = Mathf.Max(2, Mathf.RoundToInt(span / 190f));
            int next = 0;
            for (int leg = 1; leg < legs && next < checkpointCandidates.Count; leg++)
            {
                float target = spawnX + span * leg / legs;
                while (next + 1 < checkpointCandidates.Count &&
                    Mathf.Abs(checkpointCandidates[next + 1].x - target) < Mathf.Abs(checkpointCandidates[next].x - target))
                {
                    next++;
                }

                AddCheckpoint(checkpointCandidates[next++]);
            }
        }

        private void AddCheckpoint(Vector2 point)
        {
            Checkpoints.Add(point + Vector2.up * 0.05f);
            Marker(point, false);
        }

        private void Slope(float width, float change)
        {
            Profile(width, t => change * Ease(t));
        }

        private void Roller(float width, float height)
        {
            height *= stageIndex == 1 ? 1.08f : Mathf.Lerp(1.12f, 1.24f, stageIndex / 19f);
            Vector2 start = cursor;
            Profile(width, t => height * Mathf.Pow(Mathf.Sin(t * Mathf.PI), 2f));
            Vector2 crest = start + new Vector2(width * 0.5f, height);
            Tags.Add(crest + Vector2.up * 0.68f);
        }

        private void CircularRamp(float radius, float degrees)
        {
            radius *= 1.08f;
            degrees += Mathf.Lerp(3f, 5f, stageIndex / 19f);
            Vector2 start = cursor;
            float radians = degrees * Mathf.Deg2Rad;
            float width = radius * Mathf.Sin(radians) * 1.25f;
            float height = radius * (1f - Mathf.Cos(radians));
            ArcSlope(width, height);
            // Clear the rising surface before switching from the rolling hull to the air hull.
            Add(cursor + Vector2.right * 1.65f, track: true);
            Plate(start);
        }

        private void Bowl(float depth, float descent, float floor, float rise, float exitRaise = 0f)
        {
            Vector2 entry = cursor;
            float extraDepth = depth * (stageIndex == 1 ? 0.12f : Mathf.Lerp(0.43f, 0.75f, stageIndex / 19f));
            depth += extraDepth;
            ArcSlope(Mathf.Max(descent + extraDepth * 0.7f, depth * 2.05f), -depth);
            Flat(floor, track: true);
            ArcSlope(Mathf.Max(rise + extraDepth * 0.9f, (depth + exitRaise) * 2.05f), depth + exitRaise);
            Plate(cursor - Vector2.right * 0.5f);
            FrameTerrain(entry.x - 12f, cursor.x, entry.y - depth, Mathf.Max(entry.y, cursor.y) + 1.4f, 7.55f, 0.23f);
        }

        private void FrameTerrain(float from, float to, float bottom, float top, float minSize, float lead)
        {
            float size = Mathf.Max(minSize, (top - bottom) * 0.5f + 2.1f);
            cameraZones.Add((from, to, (bottom + top) * 0.5f - 0.32f, size, lead));
        }

        private void ArcSlope(float width, float rise)
        {
            // Equal-radius arcs join tangentially at mid-slope and meet the deck and bowl floor horizontally.
            float height = Mathf.Abs(rise);
            if (width <= height)
                throw new ArgumentOutOfRangeException(nameof(width), "A tangent arc slope needs more run than rise.");
            if (height < 0.001f)
            {
                QuietFlat(width);
                return;
            }

            float radius = (width * width + height * height) / (4f * height);
            Profile(width, t =>
            {
                float x = width * Mathf.Min(t, 1f - t);
                float arcHeight = radius - Mathf.Sqrt(radius * radius - x * x);
                return Mathf.Sign(rise) * (t <= 0.5f ? arcHeight : height - arcHeight);
            }, 0.15f);
        }

        private void Stairs(int steps, float rise, float tread, float bevel = 0f)
        {
            Vector2 crest = cursor;
            for (int step = 0; step < steps; step++)
            {
                Add(cursor + Vector2.right * (tread - bevel));
                Add(cursor + new Vector2(bevel, -rise));
            }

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

        private Surface UpperDeck(string name, Vector2 start, Vector2 end, Color32? tint = null, bool track = false)
        {
            Vector2[] points = { start, end };
            EdgeCollider2D edge = OneWayEdge(name, points, 0.022f);
            Color32 color = tint ?? new Color32(214, 236, 249, 255);
            CampaignTrackMesh mesh = track ? surfaces : roofs;
            mesh.Ribbon(points, 0.46f, track ? 1.15f : 5.5f, color, edge.edgeRadius, vertical: true, roof: !track);
            Support(Vector2.Lerp(start, end, 0.24f), Mathf.Min(start.y, end.y) - 2.8f);
            Support(Vector2.Lerp(start, end, 0.82f), Mathf.Min(start.y, end.y) - 2.8f);
            Plate(start + Vector2.right * 0.38f);
            Tags.Add(Vector2.Lerp(start, end, 0.32f) + Vector2.up * 0.64f);
            Tags.Add(Vector2.Lerp(start, end, 0.72f) + Vector2.up * 0.64f);
            return new Surface(start, end, edge);
        }

        private Surface Rail(string name, Vector2 start, Vector2 end, float floor, bool applyStageLift = true)
        {
            if (applyStageLift && stageIndex >= 2)
            {
                Vector2 lift = Vector2.up * Mathf.Lerp(0.22f, 0.5f, (stageIndex - 2) / 17f);
                start += lift;
                end += lift;
            }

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

        /// <summary>波形磨杆：一根正弦起伏的开放磨杆，波峰轻微失重、波谷需控速。</summary>
        private void WaveRail(string name, float startX, float endX, float baseY, float amplitude, int waves, float floor)
        {
            const int samplesPerWave = 16;
            int segments = waves * samplesPerWave;
            var points = new Vector2[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float x = Mathf.Lerp(startX, endX, t);
                float y = baseY + amplitude * Mathf.Sin(t * waves * Mathf.PI * 2f);
                points[i] = new Vector2(x, y);
            }

            EdgeCollider2D rail = OneWayEdge(name, points, 0.045f);
            Rails.Add(rail);
            surfaces.Ribbon(points, 0.13f, 1.25f, Color.white, rail.edgeRadius, coping: true);
            for (int i = 0; i <= segments; i += samplesPerWave / 2)
            {
                Vector2 top = points[i];
                structure.Beam(new Vector2(top.x, Mathf.Min(top.y - 0.25f, floor)), top, 0.095f,
                    new Color32(95, 128, 152, 255));
                Tags.Add(top + Vector2.up * 0.64f);
            }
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

        private Crossing Gap(float distance, float drop, float landingWidth, float exitRise = 0f, bool slopedLanding = false)
        {
            bool alternateTiming = stageIndex >= 12;
            bool charged = alternateTiming && mainJumpEdges.Count % 2 == 0;
            if (alternateTiming)
            {
                float hintX = Mathf.Max(cursor.x - (charged ? 8.8f : 7.5f), deck[0].x + 0.4f);
                jumpCues.Add((hintX, charged ? "长跳。到第一组箭头开始蓄力，蓄力条变绿后在边缘前松手。"
                    : "贴边跳。蓄到中段，滑到紧挨边缘的箭头再松手。"));
                tallShots[tallShots.Count - 1] = true;
            }

            MarkGapTakeoff(alternateTiming, charged);
            float width = GapWidth(distance, drop, alternateTiming, charged);
            float tagHeight = alternateTiming ? (charged ? 2.75f : 2.3f) : Mathf.Lerp(1.24f, 2.2f, stageIndex / 12f);
            Vector2 landing = cursor + new Vector2(width, -drop);
            if (width >= 7f)
            {
                FrameTerrain(cursor.x - 9f, landing.x + 2f, Mathf.Min(cursor.y, landing.y),
                    Mathf.Max(cursor.y, landing.y) + 3f, 6.85f, 0.25f);
            }

            return GapTo(landing, landingWidth, exitRise, slopedLanding, tagHeight);
        }

        private Crossing GapTo(Vector2 landing, float landingWidth, float exitRise = 0f, bool slopedLanding = false,
            float tagHeight = 1.9f, Vector2? boostStart = null, float boostSpeed = 0f, string deckName = "Rideable deck")
        {
            Vector2 lip = cursor;
            if (landing.x <= lip.x || landingWidth <= 0f)
                throw new ArgumentException("A crossing needs a forward landing with positive width.", nameof(landing));

            bool boosted = boostStart.HasValue;
            EdgeCollider2D surface = FlushDeck(boosted ? "Wallride run-in and lip" : deckName);
            if (boosted) AddWallTrack(surface, boostStart.Value, lip, boostSpeed);

            hazardEdges.Add(lip);
            RecordLanding(landing);
            if (!boosted)
            {
                mainJumpEdges.Add(lip);
                AddCrossingTags(lip, landing, tagHeight);
            }

            if (landing.y > lip.y) AddRoofFace(landing, lip.y - 0.65f);

            ResumeDeck(landing, landingWidth, exitRise, slopedLanding);
            return new Crossing(lip, landing, landingWidth, exitRise);
        }

        private void AddCrossingTags(Vector2 lip, Vector2 landing, float height)
        {
            for (int i = 1; i <= 3; i++)
            {
                float t = i * 0.25f;
                Tags.Add(Vector2.Lerp(lip, landing, t) + Vector2.up * (0.62f + height * Mathf.Sin(t * Mathf.PI)));
            }
        }

        private float GapWidth(float distance, float drop, bool alternateTiming, bool charged)
        {
            float widening = Mathf.Lerp(0.35f, 1.1f, stageIndex / 19f);
            if (stageIndex >= 2) widening += Mathf.Lerp(0.65f, 1.55f, (stageIndex - 2) / 17f);
            float baseWidth = distance + widening;
            if (stageIndex == 0) return baseWidth + 0.65f;
            if (stageIndex == 1) return baseWidth + 0.55f;
            if (!alternateTiming) return baseWidth + Mathf.Lerp(1.8f, 2.45f, (stageIndex - 2) / 9f);

            float progress = (stageIndex - 12) / 7f;
            float target = charged ? Mathf.Lerp(9.05f, 10.05f, progress) : Mathf.Lerp(8.05f, 9.1f, progress);
            // Raised landings shorten the usable flight and need a shorter crossing.
            return Mathf.Max(baseWidth + 0.7f, target + Mathf.Clamp(drop, -0.95f, 0.95f) * 0.75f);
        }

        private void MarkGapTakeoff(bool alternateTiming, bool charged)
        {
            if (charged)
            {
                GapArrow(6.95f);
                GapArrow(6.35f);
                GapArrow(0.85f);
                return;
            }

            float nearest = alternateTiming ? 0.35f : 1.3f;
            for (int i = 0; i < 3; i++)
            {
                GapArrow(nearest + i * 0.43f);
            }
        }

        private void GapArrow(float offset)
        {
            float x = cursor.x - offset;
            for (int i = deck.Count - 1; i > 0; i--)
            {
                Vector2 start = deck[i - 1];
                Vector2 end = deck[i];
                if (x < start.x || end.x <= start.x) continue;

                Vector2 point = Vector2.Lerp(start, end, (x - start.x) / (end.x - start.x));
                Vector2 forward = (end - start).normalized;
                Arrow(point - Vector2.Perpendicular(forward) * 0.12f, Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg);
                return;
            }
        }

        private void RecordLanding(Vector2 landing)
        {
            landings.Add(landing);
        }

        private void ResumeDeck(Vector2 landing, float width, float exitRise, bool slopedLanding = false)
        {
            Add(landing);
            if (Mathf.Approximately(exitRise, 0f))
            {
                Flat(width);
            }
            else if (slopedLanding)
            {
                Slope(width, exitRise);
            }
            else
            {
                RoofStep(width, exitRise);
            }
        }

        private void RoofStep(float width, float rise)
        {
            QuietFlat(width * 0.7f);
            Vector2 lower = cursor;
            Add(cursor + Vector2.up * rise);
            if (rise > 0.05f) AddRoofFace(cursor, lower.y);

            QuietFlat(width * 0.3f);
        }

        private void AddRoofFace(Vector2 top, float bottom)
        {
            const float inset = 0.025f;
            float height = top.y - bottom - inset;
            var face = Child("Raised roof face").AddComponent<BoxCollider2D>();
            face.transform.localPosition = new Vector2(top.x + 0.045f, bottom + height * 0.5f);
            face.size = new Vector2(0.16f, height);
            face.sharedMaterial = contact;
            Barriers.Add(face);
        }

        private RooftopLoopTrack BoostLoop(float radius, bool elevated, float stripLength = 12.5f)
        {
            radius = LoopRadius(radius);
            Vector2 strip = cursor;
            if (elevated)
            {
                float elevation = 1.36f;
                Vector2 approach = cursor;
                Vector2 upperStart = approach + new Vector2(5.1f, elevation);
                strip = upperStart + Vector2.right * 0.6f;
                Vector2 entry = strip + Vector2.right * (stripLength + 2f);
                UpperDeck("Elevated steel loop runway", upperStart, entry + Vector2.right * (radius + 6f), track: true);
                Slope(10f, -0.65f);
                Flat(entry.x + radius + 7f - cursor.x);
                BoostStrip(strip, stripLength);
                return SteelLoop(entry, strip.x, radius, stripLength);
            }

            Flat(stripLength + 2f, track: true);
            RooftopLoopTrack loop = SteelLoop(cursor, strip.x, radius, stripLength);
            BoostStrip(strip, stripLength);
            Flat(radius + 4.7f, track: true);
            return loop;
        }

        private RooftopLoopTrack GravityLoop(float radius, bool elevated, float extraDrop = 0f)
        {
            radius = LoopRadius(radius);
            float drop = 3.15f * (radius - 0.64f) - 0.8f + extraDrop;
            if (!elevated)
            {
                Vector2 crest = GravityRunIn(drop, 20f, 1.6f);
                RooftopLoopTrack loop = SteelLoop(cursor, crest.x, radius, 0f);
                Flat(radius + 4f, track: true);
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

        private float LoopRadius(float radius)
        {
            if (stageIndex == 1) return radius + 0.08f;
            return radius + Mathf.Lerp(0.23f, 0.62f, stageIndex / 19f);
        }

        private RooftopLoopTrack SteelLoop(Vector2 entry, float approachStart, float radius, float boostLength)
        {
            FrameTerrain(Mathf.Max(approachStart, entry.x - 15f), entry.x + radius + 6f,
                entry.y - 0.5f, entry.y + 2f * radius + 1.5f, 7.3f, 0.17f);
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
            float upperHeight = 0f, float exitRise = 0f, float climb = 20f, float upperSpan = 0f,
            Vector2 takeoffVelocity = default)
        {
            float arcScale = Mathf.Lerp(1.07f, 1.13f, stageIndex / 19f);
            wallHeight *= arcScale;
            gap += Mathf.Lerp(1.15f, 2.05f, stageIndex / 19f);
            float drop = wallHeight + 2.6f;
            Vector2 crest = GravityRunIn(drop, climb, 2.6f);
            Vector2 origin = cursor;
            float run = 5.4f * arcScale;
            Profile(run, t => wallHeight * t * t, 0.14f);
            Vector2 lip = cursor;
            EdgeCollider2D surface = FlushDeck("Wallride run-in and lip");
            AddWallTrack(surface, crest, lip, takeoffVelocity: takeoffVelocity);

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
            FrameTerrain(origin.x - 11f, landing.x + 4f, Mathf.Min(origin.y, landing.y) - 0.35f,
                lip.y + 5.2f, 8.7f, 0.27f);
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

            ResumeDeck(landing, width, exitRise, slopedLanding: true);
            return new Crossing(lip, landing, width, exitRise, upper);
        }

        private void AddWallTrack(EdgeCollider2D surface, Vector2 start, Vector2 lip, float boostSpeed = 0f,
            Vector2 takeoffVelocity = default, float landingSpeed = 0f, RooftopStuntBeacon stuntBeacon = null)
        {
            GameObject holder = Child(boostSpeed > 0f ? "Boost launch" : "Wall transfer");
            holder.transform.localPosition = start;
            var track = holder.AddComponent<RooftopWallTrack>();
            var data = new SerializedObject(track);
            data.FindProperty("surface").objectReferenceValue = surface;
            data.FindProperty("launchLip").vector2Value = lip - start;
            data.FindProperty("boostSpeed").floatValue = boostSpeed;
            data.FindProperty("takeoffVelocity").vector2Value = takeoffVelocity;
            data.FindProperty("landingSpeed").floatValue = landingSpeed;
            data.FindProperty("stuntBeacon").objectReferenceValue = stuntBeacon;
            data.ApplyModifiedPropertiesWithoutUndo();
            Walls.Add(track);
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
            Profile(climb, t => height * Ease(t));
            Vector2 crest = cursor;
            Profile(descent, t => -height * Ease(t));
            Flat(runOut, track: true);
            return crest;
        }

        private void Marker(Vector2 point, bool finish)
        {
            float savedOffset = structure.OffsetX;
            structure.OffsetX = markings.OffsetX = RouteX(point.x) - point.x;
            Color32 post = new Color32(93, 136, 160, 255);
            Color32 beacon = finish ? new Color32(255, 202, 80, 255) : new Color32(106, 245, 208, 255);
            float height = finish ? 2.9f : 1.85f;
            structure.Beam(point, point + Vector2.up * height, 0.19f, post);
            for (int i = 0; i < 3; i++)
            {
                Vector2 offset = new Vector2(0.27f, height - 0.22f * i);
                markings.Beam(point + offset - Vector2.right * 0.22f, point + offset + Vector2.right * 0.22f, 0.11f, beacon, true);
            }
            structure.OffsetX = markings.OffsetX = savedOffset;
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
            data.FindProperty("startDistance").floatValue = 17f;
            data.FindProperty("phaseOffset").floatValue = 1.35f;
            data.ApplyModifiedPropertiesWithoutUndo();
            Gates.Add(gate);
        }

        /// <summary>通用节奏闸门：startDistance 控制起振距离，phaseOffset 控制开合相位。</summary>
        private void TimingGate(Vector2 floor, float startDistance, float phaseOffset, bool covered = false)
        {
            // 第 8 关起闸门周期收紧 14%：从“等一整轮再冲”变成“看准下一次开合”。
            if (stageIndex >= 7) startDistance *= 0.86f;
            GameObject frame = Child("Signal gate");
            frame.transform.localPosition = floor;
            GameObject panel = Child("Signal shutter");
            panel.transform.SetParent(frame.transform, false);
            panel.transform.localPosition = Vector2.up * 1.16f;
            var blocker = panel.AddComponent<BoxCollider2D>();
            blocker.size = new Vector2(0.72f, 2.32f);
            blocker.sharedMaterial = contact;
            Barriers.Add(blocker);
            FitArtwork(panel.transform, gateShutter, new Vector2(1.68f, 2.32f), 5);
            if (covered)
            {
                const float clearance = 2.42f;
                const float beamHeight = 2.9f;
                Vector2 bottom = floor + Vector2.up * clearance;
                var canopy = Child("Gate overhead").AddComponent<BoxCollider2D>();
                canopy.transform.localPosition = bottom + Vector2.up * (beamHeight * 0.5f);
                canopy.size = new Vector2(0.9f, beamHeight);
                canopy.sharedMaterial = contact;
                Barriers.Add(canopy);
                structure.Beam(bottom, bottom + Vector2.up * beamHeight, 1.66f, new Color32(91, 124, 147, 255));
            }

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
        private RooftopLift MovingPlatform(Vector2 floor, float width, float travel, float period, float phaseOffset = 0f,
            bool oneWay = false, string name = "Moving platform", float horizontalTravel = 0f)
        {
            GameObject platform = Child(name);
            platform.transform.localPosition = floor + Vector2.up * 0.35f;
            var body = platform.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var box = platform.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, 0.3f);
            box.sharedMaterial = contact;
            if (oneWay)
            {
                box.usedByEffector = true;
                var effector = platform.AddComponent<PlatformEffector2D>();
                effector.surfaceArc = 145f;
            }
            FitArtwork(platform.transform, platformPanel, box.size, 4);

            var lift = platform.AddComponent<RooftopLift>();
            var data = new SerializedObject(lift);
            data.FindProperty("travel").floatValue = travel;
            data.FindProperty("horizontalTravel").floatValue = horizontalTravel;
            data.FindProperty("period").floatValue = period;
            data.FindProperty("phaseOffset").floatValue = phaseOffset;
            data.ApplyModifiedPropertiesWithoutUndo();
            Lifts.Add(lift);
            Support(floor, floor.y - 2.1f);
            Tags.Add(floor + new Vector2(horizontalTravel, travel + 0.85f));
            return lift;
        }

        private static void FitArtwork(Transform parent, Sprite sprite, Vector2 size, int order)
        {
            var art = new GameObject(sprite.name);
            art.transform.SetParent(parent, false);
            var renderer = art.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            Vector3 bounds = sprite.bounds.size;
            art.transform.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, 1f);
        }

        private void RailSchoolTakeoff(Vector2 lip, float angle = 0f)
        {
            Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            for (int i = 1; i <= 3; i++)
            {
                Arrow(lip - direction * (0.22f + 0.43f * i) + Vector2.down * 0.12f, angle);
            }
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

        private void Flat(float width, bool track = false)
        {
            Vector2 start = cursor;
            AddFlat(width, track);
            for (float x = 3.5f; x < width - 1f; x += 4.7f)
            {
                if (start.x + x >= 3f) Tags.Add(start + new Vector2(x, 0.64f));
            }
        }

        private void Profile(float width, Func<float, float> height, float sampleSpacing = 0.28f)
        {
            Vector2 start = cursor;
            int samples = Mathf.CeilToInt(width / sampleSpacing);
            for (int i = 1; i <= samples; i++)
            {
                float t = i / (float)samples;
                Add(start + new Vector2(width * t, height(t)), track: true);
            }
        }

        private void Add(Vector2 point, bool track = false)
        {
            cursor = point;
            deck.Add(point);
            trackSegments.Add(track);
        }

        private EdgeCollider2D FlushDeck(string name = "Rideable deck")
        {
            EdgeCollider2D edge = null;
            if (deck.Count >= 2)
            {
                Vector2[] points = deck.ToArray();
                mainDecks.Add(Array.ConvertAll(points, point => point + Vector2.right * structure.OffsetX));
                edge = Edge(name, points, 0.018f);
                int start = 0;
                for (int i = 1; i < deck.Count; i++)
                {
                    bool track = trackSegments[i];
                    if (i < deck.Count - 1 && track == trackSegments[i + 1]) continue;

                    var section = deck.GetRange(start, i - start + 1);
                    CampaignTrackMesh mesh = track ? surfaces : roofs;
                    mesh.Ribbon(section, 0.78f, track ? 2.05f : 5.5f, Color.white, edge.edgeRadius,
                        vertical: true, roof: !track);
                    start = i;
                }
            }
            deck.Clear();
            trackSegments.Clear();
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
            child.transform.SetParent(routePart != null ? routePart : root, false);
            return child;
        }

        private static float Ease(float t) => 0.5f - 0.5f * Mathf.Cos(Mathf.PI * t);
    }
}
