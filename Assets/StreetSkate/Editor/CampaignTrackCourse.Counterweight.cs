using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private void BuildFirstPushCounterweight()
        {
            Segment("越过矮箱，落在配重踏板上。踩得越靠右，前面的坡抬得越高。", true,
                new Vector2(18f, 2f), branchOffset: 16f, checkpoint: false);
            BuildCounterweightLane(0.43f, 0.57f, 4.2f);
        }

        private void BuildCounterweightLane(float entryObstacle, float exitObstacle, float pedalLength)
        {
            Vector2 start = cursor;
            FinaleHurdle(entryObstacle);
            BuildCounterweight(start + new Vector2(2.8f, 0f), start + new Vector2(12.4f, 0.035f), pedalLength, 7.3f);
            Rail("Counterweight rooftop rail", start + new Vector2(22.2f, 2.35f),
                start + new Vector2(34.2f, 2.18f), start.y, applyStageLift: false);
            UpperDeck("Counterweight high landing", start + new Vector2(34.5f, 1.75f), start + new Vector2(41f, 1.3f));
            RailSchoolBarrier("Low yellow hurdle", start + new Vector2(21.8f, 0f), 0.88f, exitObstacle);
            QuietFlat(31f);
        }

        private void BuildCounterweight(Vector2 pad, Vector2 axle, float pedalLength, float rampLength)
        {
            GameObject holder = Child("Counterweight ramp");
            holder.transform.localPosition = pad;
            Transform pivot = new GameObject("Ramp axle").transform;
            pivot.SetParent(holder.transform, false);
            pivot.localPosition = axle - pad;

            EdgeCollider2D ramp = pivot.gameObject.AddComponent<EdgeCollider2D>();
            ramp.points = new[] { Vector2.zero, Vector2.right * rampLength };
            ramp.edgeRadius = 0.03f;
            ramp.sharedMaterial = contact;
            ramp.usedByEffector = true;
            ramp.enabled = false;
            PlatformEffector2D effector = pivot.gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 165f;

            FitArtwork(pivot, platformPanel, new Vector2(rampLength, 0.4f), 5);
            SpriteRenderer rampArt = pivot.GetComponentInChildren<SpriteRenderer>();
            rampArt.transform.localPosition = new Vector2(rampLength * 0.5f, -0.16f);
            FitArtwork(holder.transform, platformPanel, new Vector2(pedalLength, 0.27f), 5);
            SpriteRenderer pedal = holder.transform.GetChild(holder.transform.childCount - 1).GetComponent<SpriteRenderer>();
            pedal.transform.localPosition = new Vector2(pedalLength * 0.5f, -0.105f);
            pedal.color = new Color32(209, 154, 89, 255);

            var data = new SerializedObject(holder.AddComponent<RooftopCounterweightRamp>());
            data.FindProperty("ramp").objectReferenceValue = ramp;
            data.FindProperty("rampArt").objectReferenceValue = rampArt;
            data.FindProperty("pedal").objectReferenceValue = pedal;
            data.FindProperty("pedalLength").floatValue = pedalLength;
            data.ApplyModifiedPropertiesWithoutUndo();

            Plate(pad - Vector2.right * 1.2f);
            structure.Beam(pad + new Vector2(0.5f, -0.62f), axle + new Vector2(0f, -0.55f), 0.21f,
                new Color32(129, 131, 139, 255));
        }
    }
}
