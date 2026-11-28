using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal static class CampaignHazardWaves
    {
        private const string Prefabs = "Assets/StreetSkate/Campaign/Hazards/";
        private const string Art = "Assets/StreetSkate/Art/Urban Physics Chaos/";

        private enum Attack { Low, High, Drop, Cable, Crane, Steam }

        private static readonly string[][] Waves =
        {
            Array.Empty<string>(),
            new[] { "L", "D", "LH", "S", "DL", "SL" },
            new[] { "L", "DD", "HLD", "L" },
            new[] { "DL", "HL", "EL", "DD", "HE" },
            new[] { "L", "EL", "D", "EH", "LHD" },
            new[] { "DL", "C", "CH", "LD", "CLH" },
            new[] { "LH", "S", "SL", "EH", "SHL" },
            new[] { "DD", "SLH", "SS", "HL", "SHD", "DL" },
            new[] { "HL", "DE", "E", "CD", "EL", "DLH" },
            new[] { "L", "SHL", "EL", "CLH", "HL", "SE" },
            new[] { "CL", "DHD", "SD", "HL", "CH", "CLD" },
            new[] { "E", "S", "SHD", "LHL", "DE", "ELH", "S" },
            new[] { "LD", "EH", "C", "SHL", "DH", "ELD", "LHL" },
            new[] { "DHL", "S", "CL", "EH", "DD", "CLH", "SLD" },
            new[] { "EL", "DHL", "SE", "CH", "HLH", "CLD", "SDL" },
            new[] { "SH", "DLL", "CLH", "EL", "SDD", "CH", "LHD", "EH" },
            new[] { "ELH", "DLD", "C", "SDL", "LHL", "CH", "SE", "EDH", "SL" },
            new[] { "DHD", "CLH", "EH", "S", "LHL", "CD", "EL", "SHL", "DLH" },
            new[] { "SDH", "LHL", "E", "CDL", "HLH", "ELD", "SE", "CHL", "DHL" },
            new[] { "LHD", "ED", "CLH", "SDL", "HLH", "C", "ELD", "SDH", "CHL", "LDH" }
        };

        internal static void Bind(RooftopRun run, Transform parent, CampaignTrackCourse course, int stage, float spawn)
        {
            var triggers = new List<HazardTrigger>();
            if (Waves[stage].Length != 0)
            {
                var group = new GameObject("Urban hazard waves").transform;
                group.SetParent(parent, false);
                List<(Vector2 center, bool wide)> roofs = FindCandidateRoofs(course);
                var ducts = parent.GetComponentsInChildren<RooftopCrouchDuct>()
                    .Select(duct => (start: duct.transform.position.x, end: duct.transform.position.x +
                        new SerializedObject(duct).FindProperty("length").floatValue)).ToArray();

                float first = spawn + (stage == 1 ? 205f : 64f);
                float last = course.Finish.x - 35f;
                float spacing = stage < 4 ? 122f : stage < 12 ? 107f : 113f;
                int waveCount = Mathf.CeilToInt((last - first) / spacing) + 1;
                float previousEncounter = first - 95f;
                var waves = new List<List<(Attack kind, Vector2 site)>>();
                for (int index = 0; index < waveCount; index++)
                {
                    string recipe = Waves[stage][index % Waves[stage].Length];
                    float desired = Mathf.Lerp(first, last, index / (float)(waveCount - 1));
                    float left = Mathf.Max(first, previousEncounter + 41f, desired - spacing * 0.48f);
                    float right = Mathf.Min(last, desired + spacing * 0.42f);
                    Attack firstKind = Parse(recipe[0]);
                    Vector2? anchor = FindSite(roofs, ducts, firstKind, desired, left, right);
                    if (!anchor.HasValue) continue;

                    var encounters = new List<(Attack kind, Vector2 site)> { (firstKind, anchor.Value) };
                    previousEncounter = anchor.Value.x;
                    for (int step = 1; step < recipe.Length; step++)
                    {
                        float between = stage <= 3 ? 40f : 36f;
                        float next = previousEncounter + between;
                        Attack kind = Parse(recipe[step]);
                        Vector2? site = FindSite(roofs, ducts, kind, next, next - 3f,
                            Mathf.Min(next + 25f, last, desired + spacing - 33f));
                        if (!site.HasValue) continue;
                        encounters.Add((kind, site.Value));
                        previousEncounter = site.Value.x;
                    }

                    waves.Add(encounters);
                }

                FillLongIntervals(waves, roofs, ducts, stage, first, last);
                for (int i = 0; i < waves.Count; i++) triggers.Add(MakeWave(group, waves[i], stage, i));
            }

            var runData = new SerializedObject(run);
            SerializedProperty entries = runData.FindProperty("hazardTriggers");
            entries.arraySize = triggers.Count;
            for (int i = 0; i < triggers.Count; i++) entries.GetArrayElementAtIndex(i).objectReferenceValue = triggers[i];
            runData.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void FillLongIntervals(List<List<(Attack kind, Vector2 site)>> waves,
            List<(Vector2 center, bool wide)> roofs,
            (float start, float end)[] ducts, int stage, float first, float last)
        {
            Attack[] allowed = Waves[stage].SelectMany(recipe => recipe).Select(Parse).Distinct().ToArray();
            float limit = stage < 4 ? 150f : 145f;
            for (int i = 0; i <= waves.Count; i++)
            {
                float from = i == 0 ? first - 41f : waves[i - 1].Last().site.x;
                float to = i == waves.Count ? last + 41f : waves[i][0].site.x;
                if (to - from <= limit) continue;

                float middle = Mathf.Lerp(from, to, 0.5f);
                float min = Mathf.Max(from + 41f, first);
                float max = Mathf.Min(to - 41f, last);
                float bestDistance = float.PositiveInfinity;
                (Attack kind, Vector2 site)? encounter = null;
                for (int candidate = 0; candidate < allowed.Length; candidate++)
                {
                    Attack kind = allowed[(candidate + stage + i) % allowed.Length];
                    Vector2? roof = FindSite(roofs, ducts, kind, middle, min, max);
                    if (!roof.HasValue) continue;

                    float distance = Mathf.Abs(roof.Value.x - middle);
                    if (distance >= bestDistance) continue;
                    bestDistance = distance;
                    encounter = (kind, roof.Value);
                }

                if (!encounter.HasValue) continue;
                waves.Insert(i, new List<(Attack kind, Vector2 site)> { encounter.Value });
                i--;
            }
        }

        private static List<(Vector2 center, bool wide)> FindCandidateRoofs(CampaignTrackCourse course)
        {
            Bounds[] blockers = course.KineticBlockers().Concat(course.Loops.Select(loop =>
                new Bounds(loop.Center - Vector2.right * 2f,
                    new Vector3(loop.Radius * 2f + 18f, loop.Radius * 2f + 6f, 2f)))).ToArray();
            var candidates = new List<(Vector2 center, bool wide)>();
            foreach (Vector2[] roof in course.MainDecks)
            {
                float start = roof[0].x;
                float end = roof[roof.Length - 1].x;
                for (float x = start + 6f; x < end - 5.5f; x += 2.5f)
                {
                    float y = course.DeckHeightAt(x, float.NaN);
                    float before = course.DeckHeightAt(x - 5.5f, float.NaN);
                    float after = course.DeckHeightAt(x + 5f, float.NaN);
                    if (float.IsNaN(y + before + after) || Mathf.Abs(y - before) > 1.25f || Mathf.Abs(y - after) > 1.15f)
                        continue;

                    Vector3 center = new Vector3(x - 0.75f, y + 1.7f);
                    var narrowClearance = new Bounds(center, new Vector3(10f, 4.3f, 2f));
                    if (Array.Exists(blockers, blocker => blocker.Intersects(narrowClearance))) continue;

                    var wideClearance = new Bounds(center, new Vector3(16f, 4.3f, 2f));
                    bool wide = x >= start + 10f && x <= end - 8f &&
                        !Array.Exists(blockers, blocker => blocker.Intersects(wideClearance));
                    candidates.Add((new Vector2(x, y), wide));
                }
            }

            return candidates;
        }

        private static Vector2? FindSite(List<(Vector2 center, bool wide)> roofs,
            (float start, float end)[] ducts, Attack kind,
            float desiredX, float minimumX, float maximumX)
        {
            Vector2? chosen = null;
            float bestDistance = float.PositiveInfinity;
            bool board = kind is Attack.Low or Attack.High;
            float before = board ? 27f : 13f;
            float after = board ? 22f : 10f;
            foreach (var roof in roofs)
            {
                if ((board || kind == Attack.Crane) && !roof.wide) continue;

                float x = roof.center.x;
                float distance = Mathf.Abs(x - desiredX) + (roof.wide ? 0f : 4f);
                if (x < minimumX || x > maximumX || distance >= bestDistance) continue;
                if (Array.Exists(ducts, duct => duct.start < x + after && duct.end > x - before)) continue;

                chosen = roof.center;
                bestDistance = distance;
            }

            return chosen;
        }

        private static HazardTrigger MakeWave(Transform parent, List<(Attack kind, Vector2 site)> encounters,
            int stage, int index)
        {
            string[] names = encounters.Select(encounter => encounter.kind.ToString()).ToArray();
            var root = new GameObject($"Wave {index + 1:00} · {string.Join(" → ", names)}");
            root.transform.SetParent(parent, false);
            root.transform.position = encounters[0].site + Vector2.left * 52f;

            var zone = root.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.enabled = false;
            zone.size = new Vector2(8f, 6f);
            root.layer = LayerMask.NameToLayer("HazardTrigger");
            var trigger = root.AddComponent<HazardTrigger>();
            var data = new SerializedObject(trigger);
            data.FindProperty("useRouteWindows").boolValue = true;
            data.FindProperty("repeatWhileInside").boolValue = false;
            SerializedProperty steps = data.FindProperty("attacks");
            steps.arraySize = encounters.Count;
            for (int step = 0; step < encounters.Count; step++)
            {
                var encounter = encounters[step];
                HazardBase hazard = MakeAttack(root.transform, encounter.kind, encounter.site, stage, index + step);
                SerializedProperty entry = steps.GetArrayElementAtIndex(step);
                entry.FindPropertyRelative("hazard").objectReferenceValue = hazard;
                entry.FindPropertyRelative("encounterOffset").floatValue = encounter.site.x - root.transform.position.x;
                entry.FindPropertyRelative("flightLead").floatValue = encounter.kind switch
                {
                    Attack.Low or Attack.High => 0.35f, Attack.Drop => 0.43f, Attack.Crane => 0.29f, _ => 0f
                };
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            return trigger;
        }


        private static Attack Parse(char symbol)
        {
            return symbol switch
            {
                'L' => Attack.Low, 'H' => Attack.High, 'D' => Attack.Drop,
                'E' => Attack.Cable, 'C' => Attack.Crane, 'S' => Attack.Steam,
                _ => throw new ArgumentOutOfRangeException(nameof(symbol))
            };
        }

        private static HazardBase MakeAttack(Transform parent, Attack kind, Vector2 origin, int stage, int variation)
        {
            string prefabName = kind switch
            {
                Attack.Drop => "Falling Object", Attack.Cable => "Electric Arc",
                Attack.Crane => "Crane", Attack.Steam => "Steam", _ => "Skateboard"
            };
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + prefabName + " Hazard.prefab");
            if (prefab == null) throw new InvalidOperationException($"Missing {prefabName} Hazard prefab.");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Transform pose = instance.transform;
            pose.position = origin;
            if (kind == Attack.Crane) pose.position += Vector3.up * ((variation & 1) == 0 ? 3.3f : 2.62f);
            if (kind == Attack.Steam) pose.position += Vector3.up * 0.23f;
            var hazard = instance.GetComponent<HazardBase>();
            var data = new SerializedObject(hazard);
            data.FindProperty("warningTime").floatValue = stage <= 3 ? 1.2f : 1.02f;
            data.FindProperty("cooldownTime").floatValue = 0.14f;
            if (kind == Attack.Low || kind == Attack.High)
            {
                data.FindProperty("startsHigh").boolValue = kind == Attack.High;
                data.FindProperty("alternateHeights").boolValue = false;
                data.FindProperty("speed").floatValue = 32f;
                data.FindProperty("board").objectReferenceValue = LoadArt("Incoming Skateboard");
            }
            else if (kind == Attack.Drop)
            {
                data.FindProperty("prop").enumValueIndex = (stage + variation) % 4;
            }
            else if (kind == Attack.Cable)
            {
                bool high = (variation & 1) != 0;
                data.FindProperty("startsHigh").boolValue = high;
                data.FindProperty("lowHeight").floatValue = 0.58f;
                data.FindProperty("highHeight").floatValue = 2.44f;
                data.FindProperty("length").floatValue = stage >= 8 ? 6.1f : 5.2f;
                float half = data.FindProperty("length").floatValue * 0.75f;
                AddArt(parent, "Cable terminal", origin + new Vector2(-half, 1.35f), new Vector2(1.3f, 2.7f), 4);
                AddArt(parent, "Cable terminal", origin + new Vector2(half, 1.35f), new Vector2(1.3f, 2.7f), 4, flip: true);
            }
            else if (kind == Attack.Crane)
            {
                float travel = stage >= 8 ? 9.8f : 8f;
                data.FindProperty("travel").floatValue = travel;
                data.FindProperty("activeTime").floatValue = 0.92f;
                float boomY = pose.position.y + data.FindProperty("cableHeight").floatValue;
                AddArt(parent, "Crane boom", new Vector2(origin.x, boomY + 0.19f), new Vector2(travel + 2.5f, 0.9f), 5);
                AddArt(parent, "Crane tower", new Vector2(origin.x + travel * 0.5f + 0.9f, (boomY + origin.y) * 0.5f),
                    new Vector2(1.7f, boomY - origin.y + 0.45f), 4);
                if ((variation & 1) != 0)
                    ((SpriteRenderer)data.FindProperty("load").objectReferenceValue).sprite = LoadArt("Steel Beams");
            }
            else
            {
                data.FindProperty("width").floatValue = variation % 3 == 0 ? 1.55f : 1.12f;
                data.FindProperty("height").floatValue = variation % 2 == 0 ? 2.55f : 3.45f;
                AddArt(parent, "Steam manifold", origin + new Vector2(0f, -0.07f), new Vector2(4.6f, 1.65f), 4);
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            return hazard;
        }

        private static Sprite LoadArt(string name)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");
            if (sprite == null) throw new InvalidOperationException($"Missing hazard art {name}.");
            return sprite;
        }

        private static void AddArt(Transform parent, string name, Vector2 position, Vector2 size, int order, bool flip = false)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            Transform transform = renderer.transform;
            transform.SetParent(parent, false);
            transform.position = position;
            renderer.sprite = LoadArt(name);
            Vector2 bounds = renderer.sprite.bounds.size;
            transform.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, 1f);
            renderer.sortingOrder = order;
            renderer.flipX = flip;
        }
    }
}
