using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed class CampaignTrackCourse
    {
        internal enum Track { Stairs, Rollers, Bowl, Wall, Loop }

        internal readonly struct Section
        {
            public readonly Track Kind;
            public readonly int Count;

            public Section(Track kind, int count)
            {
                Kind = kind;
                Count = count;
            }
        }

        internal static readonly Section[][] Routes =
        {
            new[] { S(Track.Stairs, 1), S(Track.Stairs, 2) },
            new[] { S(Track.Rollers, 2), S(Track.Rollers, 3), S(Track.Rollers, 3) },
            new[] { S(Track.Bowl, 1), S(Track.Rollers, 3), S(Track.Bowl, 2) },
            new[] { S(Track.Wall, 1), S(Track.Wall, 1), S(Track.Stairs, 1) },
            new[] { S(Track.Loop, 1), S(Track.Rollers, 3), S(Track.Loop, 1) },
            new[] { S(Track.Stairs, 2), S(Track.Wall, 2), S(Track.Stairs, 1) },
            new[] { S(Track.Wall, 2), S(Track.Rollers, 4), S(Track.Wall, 2) },
            new[] { S(Track.Bowl, 2), S(Track.Bowl, 2), S(Track.Stairs, 1) },
            new[] { S(Track.Rollers, 4), S(Track.Bowl, 1), S(Track.Rollers, 5) },
            new[] { S(Track.Stairs, 3), S(Track.Stairs, 2), S(Track.Wall, 2) },
            new[] { S(Track.Loop, 2), S(Track.Bowl, 2), S(Track.Loop, 2) },
            new[] { S(Track.Rollers, 4), S(Track.Stairs, 2), S(Track.Rollers, 5) },
            new[] { S(Track.Loop, 2), S(Track.Rollers, 3), S(Track.Loop, 3) },
            new[] { S(Track.Wall, 2), S(Track.Stairs, 3), S(Track.Wall, 2) },
            new[] { S(Track.Bowl, 3), S(Track.Loop, 3), S(Track.Bowl, 2) },
            new[] { S(Track.Stairs, 3), S(Track.Rollers, 5), S(Track.Stairs, 3) },
            new[] { S(Track.Wall, 3), S(Track.Rollers, 4), S(Track.Wall, 3) },
            new[] { S(Track.Loop, 3), S(Track.Wall, 2), S(Track.Loop, 3) },
            new[] { S(Track.Rollers, 4), S(Track.Loop, 4), S(Track.Bowl, 2), S(Track.Wall, 3) }
        };

        private static Section S(Track kind, int count) => new Section(kind, count);

        private readonly Transform root;
        private readonly PhysicsMaterial2D contact;
        private readonly float difficulty;
        private readonly Sprite hazard;
        private readonly Sprite boostArrow;
        private readonly List<Vector2> deck = new List<Vector2>();
        private readonly CampaignTrackMesh structure = new CampaignTrackMesh();
        private readonly CampaignTrackMesh surfaces = new CampaignTrackMesh();
        private readonly CampaignTrackMesh markings = new CampaignTrackMesh();
        private Vector2 cursor = new Vector2(-7f, 0f);

        public readonly List<RooftopWallTrack> Walls = new List<RooftopWallTrack>();
        public readonly List<RooftopLoopTrack> Loops = new List<RooftopLoopTrack>();
        public readonly List<Collider2D> Rails = new List<Collider2D>();
        public readonly List<Vector2> Tags = new List<Vector2>();
        public readonly List<Vector2> Checkpoints = new List<Vector2>();
        public readonly List<float> Starts = new List<float>();
        public Vector2 Finish { get; private set; }

        public CampaignTrackCourse(Transform root, PhysicsMaterial2D contact, int index, Sprite hazard, Sprite boostArrow)
        {
            this.root = root;
            this.contact = contact;
            this.hazard = hazard;
            this.boostArrow = boostArrow;
            difficulty = Mathf.InverseLerp(1, 19, index);
        }

        public Mesh Build(Section[] route)
        {
            deck.Add(cursor);
            Flat(21f);
            foreach (Section section in route)
            {
                Starts.Add(cursor.x - 5f);
                if (Starts.Count > 1 || section.Kind == Track.Loop)
                {
                    Vector2 checkpoint = cursor - Vector2.right * 4f;
                    Checkpoints.Add(checkpoint + Vector2.up * 0.05f);
                    Marker(checkpoint, false);
                }

                for (int index = 0; index < section.Count; index++)
                {
                    int variant = index + Starts.Count - 1;
                    switch (section.Kind)
                    {
                        case Track.Stairs:
                            Stairs(variant);
                            break;
                        case Track.Rollers:
                            Roller(variant);
                            break;
                        case Track.Bowl:
                            Bowl(variant);
                            break;
                        case Track.Wall:
                            Wall(variant);
                            break;
                        case Track.Loop:
                            Loop(variant, index == 0);
                            break;
                    }
                }

                Flat(11f);
            }

            Finish = cursor + Vector2.right * 3.5f;
            Marker(Finish, true);
            Flat(16f);
            FlushDeck();
            return structure.Build(surfaces, markings);
        }

        private void Roller(int index)
        {
            float width = Mathf.Lerp(13f, 10f, difficulty) + (index % 3) * 1.3f;
            float height = 0.7f + (index % 3) * 0.29f + difficulty * 0.38f;
            Vector2 origin = cursor;
            Profile(width, t => height * Mathf.Pow(Mathf.Sin(t * Mathf.PI), 2f));
            Vector2 crest = origin + new Vector2(width * 0.5f, height);
            Support(crest, origin.y - 2.4f);
            Tags.Add(origin + new Vector2(width * 0.22f, height * 0.42f + 0.66f));
            Tags.Add(origin + new Vector2(width * 0.5f, height + 0.68f));
            Tags.Add(origin + new Vector2(width * 0.76f, height * 0.48f + 0.66f));
        }

        private void Bowl(int index)
        {
            float depth = 2.7f + difficulty * 0.96f + (index % 2) * 0.39f;
            float slopeWidth = 7.9f + depth * 0.58f;
            Vector2 origin = cursor;
            Profile(slopeWidth, t => -depth * Ease(t));
            Support(cursor + Vector2.right * 2.5f, cursor.y - 1.8f);
            Flat(5f);
            Profile(slopeWidth, t => depth * Ease(t));
            Support(origin + new Vector2(slopeWidth * 0.37f, -depth * Ease(0.37f)), origin.y - depth - 1.8f);
            Support(origin + new Vector2(slopeWidth * 1.65f + 5f, -depth * (1f - Ease(0.65f))), origin.y - depth - 1.8f);
            Tags.Add(origin + new Vector2(slopeWidth * 0.42f, -depth * Ease(0.42f) + 0.7f));
            Tags.Add(origin + new Vector2(slopeWidth + 2.5f, -depth + 0.65f));
            Tags.Add(origin + new Vector2(slopeWidth * 1.68f + 5f, -depth * (1f - Ease(0.68f)) + 0.72f));
            Tags.Add(cursor + new Vector2(-0.8f, 1.48f));
            Flat(3f);
        }

        private void Stairs(int index)
        {
            Flat(5f);
            Vector2 crest = cursor;
            int steps = 7 + index % 3 + Mathf.RoundToInt(difficulty * 3f);
            float tread = 0.94f;
            float rise = 0.23f + difficulty * 0.035f;
            for (int step = 0; step < steps; step++)
            {
                Add(cursor + Vector2.right * tread);
                Add(cursor + Vector2.down * rise);
            }

            Vector2 basePoint = cursor;
            Support(crest - Vector2.right * 1.1f, basePoint.y - 1.9f);
            Support(basePoint + Vector2.right * 0.8f, basePoint.y - 1.9f);
            Vector2 start = crest + new Vector2(-0.8f, 0.68f);
            Vector2 end = basePoint + new Vector2(1.55f, 0.57f);
            Vector2[] railPath = { start, end };
            EdgeCollider2D rail = Edge("Stair grind rail", railPath, 0.045f);
            rail.usedByEffector = true;
            PlatformEffector2D effector = rail.gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 145f;
            Rails.Add(rail);

            for (int post = 0; post < 4; post++)
            {
                Vector2 top = Vector2.Lerp(start, end, post / 3f);
                float floor = top.x <= crest.x ? crest.y : crest.y - Mathf.Min(steps, Mathf.FloorToInt((top.x - crest.x) / tread)) * rise;
                structure.Beam(new Vector2(top.x, floor - 0.04f), top, 0.095f, new Color32(95, 128, 152, 255));
                Tags.Add(top + Vector2.up * 0.64f);
            }

            surfaces.Ribbon(railPath, 0.13f, 1.25f, Color.white, rail.edgeRadius, coping: true);
            Tags.Add(Vector2.Lerp(crest, basePoint, 0.52f) + Vector2.up * 0.62f);
            Flat(4f);
            Profile(9f, t => (crest.y - basePoint.y) * Ease(t));
            Flat(2f);
        }

        private void Loop(int index, bool firstInSection)
        {
            Flat(firstInSection ? 6f : 3.5f);
            float radius = 2.85f + difficulty * 0.6f + (index % 2) * 0.23f;
            bool boost = difficulty < 0.75f ? index % 2 == 0 : index % 3 == 2;
            float approachStart = cursor.x;
            float boostLength = 0f;
            if (boost)
            {
                boostLength = Mathf.Lerp(14f, 10.5f, difficulty);
                Vector2 strip = cursor;
                Flat(boostLength + 2f);
                BoostStrip(strip, boostLength);
            }
            else
            {
                float height = 3.15f * (radius - 0.64f) - 0.8f;
                approachStart = GravityRunIn(height, 22f, 1.6f).x;
            }

            Vector2 entry = cursor;
            Vector2 center = entry + Vector2.up * radius;
            GameObject holder = Child("Steel loop / " + (boost ? "boost strip" : "gravity run-in"));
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
            Support(center + Vector2.right * (radius + 0.28f), entry.y - 2.3f);
            Support(center + Vector2.left * (radius + 0.28f), entry.y - 2.3f);
            Plate(entry - Vector2.right * 0.65f);
            Flat(radius + 6.5f);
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

        private void Wall(int index)
        {
            float height = 4f + difficulty * 0.82f + (index % 2) * 0.28f;
            float drop = height + Mathf.Lerp(2.5f, 1.55f, difficulty);
            Flat(4f);
            Vector2 crest = GravityRunIn(drop, 24f, 2.6f);
            Vector2 origin = cursor;
            const float run = 5.4f;
            Profile(run, t => height * t * t, 0.14f);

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
            Tags.Add(origin + new Vector2(-1.5f, 0.64f));
            Support(lip - new Vector2(0.45f, 0.82f), origin.y - 2.15f);
            for (int i = 1; i <= 3; i++)
            {
                float t = 0.32f + i * 0.17f;
                Vector2 point = origin + new Vector2(run * t, height * t * t);
                Vector2 tangent = new Vector2(run, 2f * height * t);
                Vector2 normal = Vector2.Perpendicular(tangent.normalized);
                float angle = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg;
                Arrow(point - normal * 0.31f, angle);
            }

            float landingHeight = origin.y + 2.12f;
            float gap = 2.3f + difficulty * difficulty * 4.7f + (index % 2) * 0.24f;
            cursor = new Vector2(lip.x + gap, landingHeight);
            deck.Clear();
            deck.Add(cursor);
            Plate(cursor + Vector2.right * 0.65f);
            Support(cursor + new Vector2(0.65f, 0f), origin.y - 2.15f);
            Tags.Add(lip + new Vector2(0.6f, 0.9f));
            Tags.Add(lip + new Vector2(gap * 0.83f, 1.1f));
            Tags.Add(cursor + new Vector2(2.8f, 0.65f));
            Flat(Mathf.Lerp(9f, 7f, difficulty));
            Profile(10f, t => -(landingHeight - origin.y) * Ease(t));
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
                edge = Edge(name, deck.ToArray(), 0.018f);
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
