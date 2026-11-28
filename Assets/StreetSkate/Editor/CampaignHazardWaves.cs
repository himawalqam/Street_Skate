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
            new[] { "L", "D", "LH" },
            new[] { "L", "DD", "HLD", "L" },
            new[] { "DL", "HL", "LDH", "DD", "LH" },
            new[] { "L", "EL", "D", "EH", "LHD" },
            new[] { "DL", "C", "CH", "LD", "CLH" },
            new[] { "LH", "S", "SD", "EH", "SHL" },
            new[] { "DD", "ELH", "SS", "HL", "SHD", "CL" },
            new[] { "HL", "DE", "S", "CD", "EL", "DLH" },
            new[] { "D", "SHL", "EL", "CDH", "HL", "SE" },
            new[] { "CL", "DHD", "SE", "HL", "CH", "ELD" },
            new[] { "E", "C", "SHD", "LHL", "DC", "ELH", "S" },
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
                Bounds[] blockers = course.KineticBlockers().Concat(course.Loops.Select(loop =>
                    new Bounds(loop.Center - Vector2.right * 2f,
                        new Vector3(loop.Radius * 2f + 16f, loop.Radius * 2f + 6f, 2f)))).ToArray();
                for (int index = 0; index < Waves[stage].Length; index++)
                {
                    string recipe = Waves[stage][index];
                    float progress = index == 0 && stage <= 3 ? 0.08f :
                        Mathf.Lerp(0.15f, 0.94f, index / (float)(Waves[stage].Length - 1));
                    float target = Mathf.Lerp(spawn, course.Finish.x, progress);
                    Vector2 site = FindSite(course, blockers, triggers, target, spawn,
                        recipe.Any(symbol => IsFixture(Parse(symbol))), recipe == "SS");
                    triggers.Add(MakeWave(group, course, blockers, site, recipe, stage, index));
                }
            }

            var runData = new SerializedObject(run);
            SerializedProperty entries = runData.FindProperty("hazardTriggers");
            entries.arraySize = triggers.Count;
            for (int i = 0; i < triggers.Count; i++) entries.GetArrayElementAtIndex(i).objectReferenceValue = triggers[i];
            runData.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Vector2 FindSite(CampaignTrackCourse course, Bounds[] blockers, List<HazardTrigger> chosen,
            float desiredX, float spawn, bool fixture, bool pairedSteam)
        {
            Vector2? best = null;
            float rank = float.PositiveInfinity;
            foreach (Vector2[] roof in course.MainDecks)
            {
                for (int i = 1; i < roof.Length; i++)
                {
                    Vector2 start = roof[i - 1];
                    while (i < roof.Length && Mathf.Abs(roof[i].y - start.y) < 0.01f) i++;
                    float end = roof[i - 1].x;
                    float left = Mathf.Max(start.x + (fixture ? 13f : 6f), spawn + 35f);
                    float right = Mathf.Min(end - (fixture ? 6f : 3f), course.Finish.x - 28f);
                    if (right < left) continue;

                    float x = Mathf.Clamp(desiredX, left, right);
                    for (float offset = 0f; offset < end - start.x; offset += 4f)
                    {
                        TrySite(x + offset);
                        if (offset > 0f) TrySite(x - offset);
                    }

                    void TrySite(float candidate)
                    {
                        float distance = Mathf.Abs(candidate - desiredX);
                        if (distance >= rank || candidate < left || candidate > right) return;
                        foreach (HazardTrigger trigger in chosen)
                            if (Mathf.Abs(trigger.transform.position.x - candidate) < 66f) return;

                        var clearance = new Bounds(new Vector3(candidate - 3f, start.y + 2.1f),
                            new Vector3(fixture ? 18f : 9f, 4f, 2f));
                        foreach (Bounds blocker in blockers)
                            if (clearance.Intersects(blocker)) return;
                        if (pairedSteam && !TryFindFixtureRoof(course, blockers, candidate + 26f, out _)) return;

                        best = new Vector2(candidate, start.y);
                        rank = distance;
                    }
                }
            }

            if (best.HasValue) return best.Value;

            foreach (Vector2[] roof in course.MainDecks)
            {
                float min = Mathf.Max(roof[0].x + 15f, spawn + 35f);
                float max = Mathf.Min(roof[roof.Length - 1].x - 8f, course.Finish.x - 28f);
                for (float x = min; x <= max; x += 3f)
                {
                    float distance = Mathf.Abs(x - desiredX);
                    if (distance >= rank || chosen.Exists(trigger => Mathf.Abs(trigger.transform.position.x - x) < 66f)) continue;

                    float y = course.DeckHeightAt(x, float.NaN);
                    float left = course.DeckHeightAt(x - 7f, float.NaN);
                    float right = course.DeckHeightAt(x + 5f, float.NaN);
                    if (float.IsNaN(y + left + right) || Mathf.Abs(y - left) > 1.15f || Mathf.Abs(y - right) > 1f) continue;

                    var clearance = new Bounds(new Vector3(x, y + 2.1f), new Vector3(10f, 3.5f, 2f));
                    if (Array.Exists(blockers, blocker => blocker.Intersects(clearance))) continue;
                    if (pairedSteam && !TryFindFixtureRoof(course, blockers, x + 26f, out _)) continue;

                    rank = distance;
                    best = new Vector2(x, y);
                }
            }

            return best ?? throw new InvalidOperationException($"Could not place a hazard wave near {desiredX:0} m.");
        }

        private static HazardTrigger MakeWave(Transform parent, CampaignTrackCourse course, Bounds[] blockers,
            Vector2 site, string recipe, int stage, int index)
        {
            var root = new GameObject($"Wave {index + 1:00} · {recipe}");
            root.transform.SetParent(parent, false);
            bool fixtureFirst = IsFixture(Parse(recipe[0]));
            root.transform.position = site + Vector2.left * (fixtureFirst ? 8f : 3f);

            var zone = root.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.offset = new Vector2(0f, 2.1f);
            zone.size = new Vector2(11f, 6f);
            root.layer = LayerMask.NameToLayer("HazardTrigger");
            var trigger = root.AddComponent<HazardTrigger>();
            var data = new SerializedObject(trigger);
            data.FindProperty("repeatWhileInside").boolValue = false;
            SerializedProperty steps = data.FindProperty("attacks");
            steps.arraySize = recipe.Length;
            for (int step = 0; step < recipe.Length; step++)
            {
                Attack kind = Parse(recipe[step]);
                Vector2 origin = site + Vector2.right * (step * 2f);
                if (step > 0 && IsFixture(kind))
                {
                    if (!TryFindFixtureRoof(course, blockers, site.x + step * 26f, out origin))
                    {
                        kind = Attack.Drop;
                        origin = site + Vector2.right * (step * 2f);
                    }
                }
                HazardBase hazard = MakeAttack(root.transform, kind, origin, stage, index + step);
                SerializedProperty entry = steps.GetArrayElementAtIndex(step);
                entry.FindPropertyRelative("hazard").objectReferenceValue = hazard;
                entry.FindPropertyRelative("waitForPrevious").boolValue = step > 0;
                entry.FindPropertyRelative("delay").floatValue = step == 0 ? 0f : 0.08f;
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            return trigger;
        }

        private static bool TryFindFixtureRoof(CampaignTrackCourse course, Bounds[] blockers, float desiredX, out Vector2 site)
        {
            for (int attempt = 0; attempt < 9; attempt++)
            {
                float step = (attempt + 1) / 2;
                float x = desiredX + step * ((attempt & 1) == 0 ? -2f : 2f);
                float y = course.DeckHeightAt(x, float.NaN);
                float left = course.DeckHeightAt(x - 5f, float.NaN);
                float right = course.DeckHeightAt(x + 5f, float.NaN);
                if (float.IsNaN(y + left + right) || Mathf.Abs(y - left) > 0.55f || Mathf.Abs(y - right) > 0.55f) continue;
                var clearance = new Bounds(new Vector3(x, y + 2.1f), new Vector3(10f, 3.8f, 2f));
                if (Array.Exists(blockers, blocker => blocker.Intersects(clearance))) continue;

                site = new Vector2(x, y);
                return true;
            }

            site = default;
            return false;
        }

        private static bool IsFixture(Attack kind) => kind is Attack.Cable or Attack.Crane or Attack.Steam;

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
