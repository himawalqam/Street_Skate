using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

internal static class CampaignReviewOnce
{
    private const string ReviewDirectory = "Library/StreetSkateCameraReview";
    private const string Status = ReviewDirectory + "/campaign-review-status.txt";

    [InitializeOnLoadMethod]
    private static void StartWhenImported()
    {
        if (!File.Exists(ReviewDirectory + "/campaign-review.request") || File.Exists(Status)) return;
        EditorApplication.delayCall += Bake;
    }

    private static void Bake()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            File.WriteAllText(Status, "Blocked by Play Mode");
            return;
        }

        File.WriteAllText(Status, "Baking");
        try
        {
            StreetSkate.Editor.CampaignTrackBaker.Bake();
            var started = EditorApplication.timeSinceStartup;
            EditorApplication.CallbackFunction run = null;
            run = () =>
            {
                if (EditorApplication.timeSinceStartup - started < 2) return;
                EditorApplication.update -= run;
                Verify();
            };
            EditorApplication.update += run;
        }
        catch (Exception error)
        {
            File.WriteAllText(Status, error.ToString());
        }
    }

    private static void Verify()
    {
        try
        {
            File.WriteAllText(Status, "Verifying");
            WithPreviewLighting(() =>
            {
                var results = new
                {
                    normal = Normal(),
                    second = Second(),
                    checkpoints = Checkpoint(),
                    negativeRail = NegativeRail(),
                    negativeGate = NegativeGate(),
                    camera = Camera()
                };
                File.WriteAllText(ReviewDirectory + "/campaign-physics.json", Newtonsoft.Json.JsonConvert.SerializeObject(results));
            });
            File.WriteAllText(Status, "Complete");
        }
        catch (Exception error)
        {
            File.WriteAllText(Status, error.ToString());
        }
    }

    internal static void WithPreviewLighting(Action review)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Campaign scene previews require Edit Mode.");

        // URP registers global 2D lights across loaded scenes, including preview scenes.
        var openSceneLights = new List<Light2D>();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Light2D light in root.GetComponentsInChildren<Light2D>())
                {
                    if (light.isActiveAndEnabled && light.lightType == Light2D.LightType.Global)
                        openSceneLights.Add(light);
                }
            }
        }

        try
        {
            foreach (Light2D light in openSceneLights) light.enabled = false;
            review();
        }
        finally
        {
            foreach (Light2D light in openSceneLights)
            {
                if (light != null) light.enabled = true;
            }
        }
    }

    internal static string[] StagePaths()
    {
        string[] paths = Array.ConvertAll(AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes/Stages" }),
            AssetDatabase.GUIDToAssetPath);
        Array.Sort(paths, StringComparer.Ordinal);
        return paths;
    }

private static object Normal()
{

var rf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var riderType = typeof(StreetSkate.RooftopSkater);
var fixedTick = riderType.GetMethod("FixedUpdate", rf);
var drive = riderType.GetField("driveDirection", rf);
var brake = riderType.GetField("braking", rf);
var touchLeft = riderType.GetField("touchLeft", rf);
var dataField = riderType.GetField("jump", rf);
var chargeDuration = riderType.GetField("chargeDuration", rf);
var gateTick = typeof(StreetSkate.RooftopGate).GetMethod("FixedUpdate", rf);
var liftTick = typeof(StreetSkate.RooftopLift).GetMethod("FixedUpdate", rf);
var paths = StagePaths();
var results = new System.Collections.Generic.List<object>();
var openPreview = typeof(UnityEditor.SceneManagement.EditorSceneManager).GetMethod("OpenPreviewScene",
    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static,
    null, new System.Type[] { typeof(string) }, null);
for (int stage = 1; stage <= 20; stage++)
{
    if (stage == 2) continue;
    var scene = (UnityEngine.SceneManagement.Scene)openPreview.Invoke(null, new object[] { paths[stage-1] });
    try
    {
        StreetSkate.RooftopRun run = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            var component = root.GetComponent<StreetSkate.RooftopRun>();
            if (component != null) run = component;
        }
        var runData = new SerializedObject(run);
        var rider = (StreetSkate.RooftopSkater)runData.FindProperty("rider").objectReferenceValue;
        var spawn = (Transform)runData.FindProperty("spawn").objectReferenceValue;
        var finish = (Transform)runData.FindProperty("finish").objectReferenceValue;
        var course = finish.parent;
        var wall = runData.FindProperty("fallHeight").floatValue;
        riderType.GetProperty("DistrictArt", rf).SetValue(rider, runData.FindProperty("districtArt").objectReferenceValue, null);
        riderType.GetField("animator", rf).SetValue(rider, null);
        riderType.GetMethod("Awake", rf).Invoke(rider, null);
        var skaterTick = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), rider, fixedTick);
        var body = rider.GetComponent<Rigidbody2D>();
        var jump = dataField.GetValue(rider);
        float duration = (float)chargeDuration.GetValue(rider);
        var setHeld = (System.Action<bool,float,float,bool>)System.Delegate.CreateDelegate(
            typeof(System.Action<bool,float,float,bool>), jump, jump.GetType().GetMethod("SetJumpHeld", rf));
        var grace = jump.GetType().GetField("groundGrace", rf);
        var buffer = jump.GetType().GetField("jumpBuffer", rf);
        var charge = jump.GetType().GetField("bufferedCharge", rf);
        var gates = course.GetComponentsInChildren<StreetSkate.RooftopGate>();
        var lifts = course.GetComponentsInChildren<StreetSkate.RooftopLift>();
        var barriers = course.GetComponentsInChildren<BoxCollider2D>();
        var pieces = new System.Collections.Generic.List<EdgeCollider2D>();
        foreach (var e in course.GetComponentsInChildren<EdgeCollider2D>())
            if (e.name == "Rideable deck" || e.name == "Wallride run-in and lip") pieces.Add(e);
        pieces.Sort((a,b) => a.points[0].x.CompareTo(b.points[0].x));
        var targets = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Repeat(new { Lip = Vector2.zero, Landing = Vector2.zero, Kind = "" }, 0));
        int normalIndex = 0;
        for (int i = 1; i < pieces.Count; i++)
        {
            var p = pieces[i-1].points;
            Vector2 lip = p[p.Length-1];
            Vector2 landing = pieces[i].points[0];
            bool wallGap = pieces[i-1].name.StartsWith("Wallride");
            string mode = wallGap ? "wall" : stage < 13 ? "standard" : normalIndex % 2 == 0 ? "charged" : "edge";
            if (!wallGap) normalIndex++;
            if (!wallGap && landing.x - lip.x > 16f)
            {
                foreach (var edge in course.GetComponentsInChildren<EdgeCollider2D>())
                {
                    if (edge.name != "Cross-gap transfer rail") continue;
                    var path = edge.points;
                    if (path[0].x < lip.x || path[0].x > landing.x) continue;
                    targets.Add(new { Lip = lip, Landing = path[0], Kind = "railEnter" });
                    targets.Add(new { Lip = path[1], Landing = landing, Kind = "railExit" });
                }
            }
            else targets.Add(new { Lip = lip, Landing = landing, Kind = mode });
        }
        foreach (var box in barriers)
            if (box.name == "Low yellow hurdle")
                targets.Add(new { Lip = (Vector2)box.transform.position, Landing = (Vector2)box.transform.position, Kind = "hurdle" });
        targets.Sort((a,b) => a.Lip.x.CompareTo(b.Lip.x));
        var mechanisms = new System.Collections.Generic.List<System.Action>();
        foreach (var g in gates)
        {
            g.GetType().GetMethod("Awake", rf).Invoke(g, null);
            g.SetPaused(false);
            mechanisms.Add((System.Action)System.Delegate.CreateDelegate(typeof(System.Action), g, gateTick));
        }
        foreach (var l in lifts)
        {
            l.GetType().GetMethod("Awake", rf).Invoke(l, null);
            l.SetPaused(false);
            mechanisms.Add((System.Action)System.Delegate.CreateDelegate(typeof(System.Action), l, liftTick));
        }
        rider.ResetRider(spawn.position);
        rider.BeginRide();
        var local = scene.GetPhysicsScene2D();
        Physics2D.SyncTransforms();
        int targetIndex = 0;
        int jumpCount = 0, passed = 0;
        float chargingSince = -1f;
        var jumpDetails = new System.Collections.Generic.List<string>();
        int ticks;
        Vector2 lastLaunch = Vector2.zero;
        float lastVX = 0, lastDepth = 0;
        string lastKind = "";
        var misses = new System.Collections.Generic.List<string>();
        for (ticks = 0; ticks < 10000; ticks++)
        {
            Vector2 board = rider.TrackPosition;
            if (board.x >= finish.position.x || board.y < wall || rider.HitBarrier || rider.LoopFallImpact || rider.FlipBailed)
                break;
            foreach (var tickMechanism in mechanisms) tickMechanism();
            bool stopping = false;
            foreach (var gate in gates)
            {
                float dx = gate.transform.position.x - board.x;
                stopping |= !gate.CanPass && dx > 1.2f && dx < 1.9f + body.velocity.x * body.velocity.x / 27f;
            }
            drive.SetValue(rider, 1);
            brake.SetValue(rider, stopping);
            touchLeft.SetValue(rider, stopping);
            while (targetIndex < targets.Count &&
                (targets[targetIndex].Kind == "wall" || targets[targetIndex].Lip.x + 0.7f < board.x))
            {
                var skipped = targets[targetIndex++];
                if (skipped.Kind != "wall" && skipped.Kind != "hurdle")
                    misses.Add(skipped.Kind + "@" + skipped.Lip.x.ToString("0.0"));
            }
            if (targetIndex < targets.Count && !stopping)
            {
                var target = targets[targetIndex];
                float width = target.Landing.x - target.Lip.x;
                float lead = target.Kind == "hurdle" ? 2.9f : target.Kind == "charged" ? .82f : target.Kind == "edge" ? .47f :
                    target.Kind == "railExit" ? .65f : 1.05f;
                float hold = target.Kind == "hurdle" ? 0.23f : target.Kind == "charged" ? 0.56f :
                    target.Kind == "railEnter" ? .32f : target.Kind == "railExit" ? .38f :
                    target.Kind == "edge" ? .385f : width < 4.6f ? .26f : .51f;
                if (target.Kind != "hurdle" && board.y > target.Lip.y + 1.2f && body.velocity.y < -2f)
                    lead = -0.34f;
                float dx = target.Lip.x - board.x;
                float launchSpeed = Mathf.Clamp(body.velocity.x, 6f, 14f);
                float now = ticks * Time.fixedDeltaTime;
                float arm = lead + hold * launchSpeed;
                if (target.Kind == "charged") arm = Mathf.Min(arm, 7.12f);
                if (stage == 2 && width >= 6f) arm = 6.95f;
                if (stage == 2 && target.Kind == "standard" && width >= 4.6f) arm = lead + 0.485f * launchSpeed;
                if (stage == 2 && width >= 6f) arm = 6.95f;
                if (chargingSince < 0f && dx <= arm && (float)grace.GetValue(jump) > 0f && !rider.IsGuided &&
                    (target.Kind != "railExit" || rider.IsGrinding))
                {
                    setHeld(true, now, duration, false);
                    if (rider.IsCharging) chargingSince = now;
                    else setHeld(false, now, duration, false);
                }
                if (chargingSince >= 0f && dx <= lead)
                {
                    setHeld(false, now, duration, rider.IsGuided);
                    jumpDetails.Add(target.Kind + "@" + target.Lip.x.ToString("0.00") + " hold=" +
                        (now - chargingSince).ToString("0.00") + " xlead=" + dx.ToString("0.00") + " vx=" + body.velocity.x.ToString("0.00"));
                    chargingSince = -1f;
                    lastLaunch = board;
                    lastVX = body.velocity.x;
                    lastDepth = dx;
                    lastKind = target.Kind;
                    jumpCount++;
                    targetIndex++;
                }
            }
            skaterTick();
            if (!local.Simulate(Time.fixedDeltaTime)) throw new System.InvalidOperationException("Preview physics not simulated.");
        }
        Vector2 position = rider.TrackPosition;
        foreach (var target in targets)
            if (target.Kind != "hurdle" && position.x >= target.Landing.x + 0.3f) passed++;
        results.Add(new { stage, finished = position.x >= finish.position.x, passed, targets = normalIndex,
            seconds = Mathf.Round(ticks * Time.fixedDeltaTime * 10f) / 10f, x = Mathf.Round(position.x * 10f) / 10f, y = Mathf.Round(position.y * 10f) / 10f,
            barrier = rider.HitBarrier, loopFall = rider.LoopFallImpact, flipBail = rider.FlipBailed, jumps = jumpCount, misses,
            lastLaunch = System.Math.Round(lastLaunch.x, 2), lastLaunchY = System.Math.Round(lastLaunch.y, 2),
            lastVX = System.Math.Round(lastVX, 2), lastLead = System.Math.Round(lastDepth, 2), lastKind, lastInputs = jumpDetails.GetRange(Mathf.Max(0,jumpDetails.Count-4),Mathf.Min(4,jumpDetails.Count)) });
    }
    catch (System.Exception e)
    {
        results.Add(new { stage, error = e.GetBaseException().ToString() });
    }
    finally
    {
        UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
    }
}
return results;

}
private static object Second()
{

var rf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var riderType = typeof(StreetSkate.RooftopSkater);
var fixedTick = riderType.GetMethod("FixedUpdate", rf);
var drive = riderType.GetField("driveDirection", rf);
var brake = riderType.GetField("braking", rf);
var touchLeft = riderType.GetField("touchLeft", rf);
var dataField = riderType.GetField("jump", rf);
var chargeDuration = riderType.GetField("chargeDuration", rf);
var gateTick = typeof(StreetSkate.RooftopGate).GetMethod("FixedUpdate", rf);
var liftTick = typeof(StreetSkate.RooftopLift).GetMethod("FixedUpdate", rf);
var paths = StagePaths();
var results = new System.Collections.Generic.List<object>();
var openPreview = typeof(UnityEditor.SceneManagement.EditorSceneManager).GetMethod("OpenPreviewScene",
    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static,
    null, new System.Type[] { typeof(string) }, null);
for (int stage = 2; stage <= 2; stage++)
{
    var scene = (UnityEngine.SceneManagement.Scene)openPreview.Invoke(null, new object[] { paths[stage-1] });
    try
    {
        StreetSkate.RooftopRun run = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            var component = root.GetComponent<StreetSkate.RooftopRun>();
            if (component != null) run = component;
        }
        var runData = new SerializedObject(run);
        var rider = (StreetSkate.RooftopSkater)runData.FindProperty("rider").objectReferenceValue;
        var spawn = (Transform)runData.FindProperty("spawn").objectReferenceValue;
        var finish = (Transform)runData.FindProperty("finish").objectReferenceValue;
        var course = finish.parent;
        var wall = runData.FindProperty("fallHeight").floatValue;
        riderType.GetProperty("DistrictArt", rf).SetValue(rider, runData.FindProperty("districtArt").objectReferenceValue, null);
        riderType.GetField("animator", rf).SetValue(rider, null);
        riderType.GetMethod("Awake", rf).Invoke(rider, null);
        var skaterTick = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), rider, fixedTick);
        var body = rider.GetComponent<Rigidbody2D>();
        var jump = dataField.GetValue(rider);
        float duration = (float)chargeDuration.GetValue(rider);
        var setHeld = (System.Action<bool,float,float,bool>)System.Delegate.CreateDelegate(
            typeof(System.Action<bool,float,float,bool>), jump, jump.GetType().GetMethod("SetJumpHeld", rf));
        var grace = jump.GetType().GetField("groundGrace", rf);
        var buffer = jump.GetType().GetField("jumpBuffer", rf);
        var charge = jump.GetType().GetField("bufferedCharge", rf);
        var gates = course.GetComponentsInChildren<StreetSkate.RooftopGate>();
        var lifts = course.GetComponentsInChildren<StreetSkate.RooftopLift>();
        var barriers = course.GetComponentsInChildren<BoxCollider2D>();
        var pieces = new System.Collections.Generic.List<EdgeCollider2D>();
        foreach (var e in course.GetComponentsInChildren<EdgeCollider2D>())
            if (e.name == "Rideable deck" || e.name == "Wallride run-in and lip") pieces.Add(e);
        pieces.Sort((a,b) => a.points[0].x.CompareTo(b.points[0].x));
        var targets = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Repeat(new { Lip = Vector2.zero, Landing = Vector2.zero, Kind = "" }, 0));
        int normalIndex = 0;
        for (int i = 1; i < pieces.Count; i++)
        {
            var p = pieces[i-1].points;
            Vector2 lip = p[p.Length-1];
            Vector2 landing = pieces[i].points[0];
            bool wallGap = pieces[i-1].name.StartsWith("Wallride");
            string mode = wallGap ? "wall" : stage < 13 ? "standard" : normalIndex % 2 == 0 ? "charged" : "edge";
            if (!wallGap) normalIndex++;
            targets.Add(new { Lip = lip, Landing = landing, Kind = mode });
        }
        foreach (var box in barriers)
            if (box.name == "Low yellow hurdle")
                targets.Add(new { Lip = (Vector2)box.transform.position, Landing = (Vector2)box.transform.position, Kind = "hurdle" });
        targets.Sort((a,b) => a.Lip.x.CompareTo(b.Lip.x));
        var mechanisms = new System.Collections.Generic.List<System.Action>();
        foreach (var g in gates)
        {
            g.GetType().GetMethod("Awake", rf).Invoke(g, null);
            g.SetPaused(false);
            mechanisms.Add((System.Action)System.Delegate.CreateDelegate(typeof(System.Action), g, gateTick));
        }
        foreach (var l in lifts)
        {
            l.GetType().GetMethod("Awake", rf).Invoke(l, null);
            l.SetPaused(false);
            mechanisms.Add((System.Action)System.Delegate.CreateDelegate(typeof(System.Action), l, liftTick));
        }
        rider.ResetRider(spawn.position);
        rider.BeginRide();
        var local = scene.GetPhysicsScene2D();
        Physics2D.SyncTransforms();
        int targetIndex = 0;
        int jumpCount = 0, passed = 0;
        float chargingSince = -1f;
        var jumpDetails = new System.Collections.Generic.List<string>();
        int ticks;
        Vector2 lastLaunch = Vector2.zero;
        float lastVX = 0, lastDepth = 0;
        string lastKind = "";
        var misses = new System.Collections.Generic.List<string>();
        for (ticks = 0; ticks < 10000; ticks++)
        {
            Vector2 board = rider.TrackPosition;
            if (board.x >= finish.position.x || board.y < wall || rider.HitBarrier || rider.LoopFallImpact || rider.FlipBailed)
                break;
            foreach (var tickMechanism in mechanisms) tickMechanism();
            bool stopping = false;
            foreach (var gate in gates)
            {
                float dx = gate.transform.position.x - board.x;
                stopping |= !gate.CanPass && dx > 1.2f && dx < 1.9f + body.velocity.x * body.velocity.x / 27f;
            }
            drive.SetValue(rider, 1);
            brake.SetValue(rider, stopping);
            touchLeft.SetValue(rider, stopping);
            while (targetIndex < targets.Count &&
                (targets[targetIndex].Kind == "wall" || targets[targetIndex].Lip.x + 0.7f < board.x))
            {
                var skipped = targets[targetIndex++];
                if (skipped.Kind != "wall" && skipped.Kind != "hurdle")
                    misses.Add(skipped.Kind + "@" + skipped.Lip.x.ToString("0.0"));
            }
            if (targetIndex < targets.Count && !stopping)
            {
                var target = targets[targetIndex];
                float width = target.Landing.x - target.Lip.x;
                float lead = target.Kind == "hurdle" ? 2.9f : target.Kind == "charged" ? 0.86f : target.Kind == "edge" ? 0.48f : 1.05f;
                float hold = target.Kind == "hurdle" ? 0.23f : target.Kind == "charged" ? 0.56f :
                    target.Kind == "edge" ? 0.37f : width < 4.6f ? 0.26f : 0.485f;
                if (target.Kind != "hurdle" && board.y > target.Lip.y + 1.2f && body.velocity.y < -2f)
                    lead = -0.34f;
                float dx = target.Lip.x - board.x;
                float launchSpeed = Mathf.Clamp(body.velocity.x, 6f, 14f);
                float now = ticks * Time.fixedDeltaTime;
                float arm = lead + hold * launchSpeed;
                if (target.Kind == "charged") arm = Mathf.Min(arm, 7.12f);
                if (stage == 2 && width >= 6f) arm = 6.95f;
                if (chargingSince < 0f && dx <= arm && (float)grace.GetValue(jump) > 0f && !rider.IsGuided)
                {
                    setHeld(true, now, duration, false);
                    if (rider.IsCharging) chargingSince = now;
                    else setHeld(false, now, duration, false);
                }
                if (chargingSince >= 0f && dx <= lead)
                {
                    setHeld(false, now, duration, rider.IsGuided);
                    jumpDetails.Add(target.Kind + "@" + target.Lip.x.ToString("0.00") + " hold=" +
                        (now - chargingSince).ToString("0.00") + " xlead=" + dx.ToString("0.00") + " vx=" + body.velocity.x.ToString("0.00"));
                    chargingSince = -1f;
                    lastLaunch = board;
                    lastVX = body.velocity.x;
                    lastDepth = dx;
                    lastKind = target.Kind;
                    jumpCount++;
                    targetIndex++;
                }
            }
            skaterTick();
            if (!local.Simulate(Time.fixedDeltaTime)) throw new System.InvalidOperationException("Preview physics not simulated.");
        }
        Vector2 position = rider.TrackPosition;
        foreach (var target in targets)
            if (target.Kind != "hurdle" && position.x >= target.Landing.x + 0.3f) passed++;
        results.Add(new { stage, finished = position.x >= finish.position.x, passed, targets = normalIndex,
            seconds = Mathf.Round(ticks * Time.fixedDeltaTime * 10f) / 10f, x = Mathf.Round(position.x * 10f) / 10f, y = Mathf.Round(position.y * 10f) / 10f,
            barrier = rider.HitBarrier, loopFall = rider.LoopFallImpact, flipBail = rider.FlipBailed, jumps = jumpCount, misses,
            lastLaunch = System.Math.Round(lastLaunch.x, 2), lastLaunchY = System.Math.Round(lastLaunch.y, 2),
            lastVX = System.Math.Round(lastVX, 2), lastLead = System.Math.Round(lastDepth, 2), lastKind, lastInputs = jumpDetails.GetRange(Mathf.Max(0,jumpDetails.Count-4),Mathf.Min(4,jumpDetails.Count)) });
    }
    catch (System.Exception e)
    {
        results.Add(new { stage, error = e.GetBaseException().ToString() });
    }
    finally
    {
        UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
    }
}
return results;

}
private static object Checkpoint()
{

var rf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var riderType = typeof(StreetSkate.RooftopSkater);
var fixedTick = riderType.GetMethod("FixedUpdate", rf);
var drive = riderType.GetField("driveDirection", rf);
var brake = riderType.GetField("braking", rf);
var touchLeft = riderType.GetField("touchLeft", rf);
var dataField = riderType.GetField("jump", rf);
var chargeDuration = riderType.GetField("chargeDuration", rf);
var gateTick = typeof(StreetSkate.RooftopGate).GetMethod("FixedUpdate", rf);
var liftTick = typeof(StreetSkate.RooftopLift).GetMethod("FixedUpdate", rf);
var paths = StagePaths();
var results = new System.Collections.Generic.List<object>();
var openPreview = typeof(UnityEditor.SceneManagement.EditorSceneManager).GetMethod("OpenPreviewScene",
    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static,
    null, new System.Type[] { typeof(string) }, null);
for (int stage = 1; stage <= 20; stage++)
{
    var scene = (UnityEngine.SceneManagement.Scene)openPreview.Invoke(null, new object[] { paths[stage-1] });
    try
    {
        StreetSkate.RooftopRun run = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            var component = root.GetComponent<StreetSkate.RooftopRun>();
            if (component != null) run = component;
        }
        var runData = new SerializedObject(run);
        var rider = (StreetSkate.RooftopSkater)runData.FindProperty("rider").objectReferenceValue;
        var spawn = (Transform)runData.FindProperty("spawn").objectReferenceValue;
        var finish = (Transform)runData.FindProperty("finish").objectReferenceValue;
        var course = finish.parent;
        var wall = runData.FindProperty("fallHeight").floatValue;
        riderType.GetProperty("DistrictArt", rf).SetValue(rider, runData.FindProperty("districtArt").objectReferenceValue, null);
        riderType.GetField("animator", rf).SetValue(rider, null);
        riderType.GetMethod("Awake", rf).Invoke(rider, null);
        var skaterTick = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), rider, fixedTick);
        var body = rider.GetComponent<Rigidbody2D>();
        var jump = dataField.GetValue(rider);
        float duration = (float)chargeDuration.GetValue(rider);
        var setHeld = (System.Action<bool,float,float,bool>)System.Delegate.CreateDelegate(
            typeof(System.Action<bool,float,float,bool>), jump, jump.GetType().GetMethod("SetJumpHeld", rf));
        var grace = jump.GetType().GetField("groundGrace", rf);
        var buffer = jump.GetType().GetField("jumpBuffer", rf);
        var charge = jump.GetType().GetField("bufferedCharge", rf);
        var gates = course.GetComponentsInChildren<StreetSkate.RooftopGate>();
        var lifts = course.GetComponentsInChildren<StreetSkate.RooftopLift>();
        var barriers = course.GetComponentsInChildren<BoxCollider2D>();
        var pieces = new System.Collections.Generic.List<EdgeCollider2D>();
        foreach (var e in course.GetComponentsInChildren<EdgeCollider2D>())
            if (e.name == "Rideable deck" || e.name == "Wallride run-in and lip") pieces.Add(e);
        pieces.Sort((a,b) => a.points[0].x.CompareTo(b.points[0].x));
        var targets = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Repeat(new { Lip = Vector2.zero, Landing = Vector2.zero, Kind = "" }, 0));
        int normalIndex = 0;
        for (int i = 1; i < pieces.Count; i++)
        {
            var p = pieces[i-1].points;
            Vector2 lip = p[p.Length-1];
            Vector2 landing = pieces[i].points[0];
            bool wallGap = pieces[i-1].name.StartsWith("Wallride");
            string mode = wallGap ? "wall" : stage < 13 ? "standard" : normalIndex % 2 == 0 ? "charged" : "edge";
            if (!wallGap) normalIndex++;
            if (!wallGap && landing.x - lip.x > 16f)
            {
                foreach (var edge in course.GetComponentsInChildren<EdgeCollider2D>())
                {
                    if (edge.name != "Cross-gap transfer rail") continue;
                    var path = edge.points;
                    if (path[0].x < lip.x || path[0].x > landing.x) continue;
                    targets.Add(new { Lip = lip, Landing = path[0], Kind = "railEnter" });
                    targets.Add(new { Lip = path[1], Landing = landing, Kind = "railExit" });
                }
            }
            else targets.Add(new { Lip = lip, Landing = landing, Kind = mode });
        }
        foreach (var box in barriers)
            if (box.name == "Low yellow hurdle")
                targets.Add(new { Lip = (Vector2)box.transform.position, Landing = (Vector2)box.transform.position, Kind = "hurdle" });
        targets.Sort((a,b) => a.Lip.x.CompareTo(b.Lip.x));
        var mechanisms = new System.Collections.Generic.List<System.Action>();
        foreach (var g in gates)
        {
            g.GetType().GetMethod("Awake", rf).Invoke(g, null);
            g.SetPaused(false);
            mechanisms.Add((System.Action)System.Delegate.CreateDelegate(typeof(System.Action), g, gateTick));
        }
        foreach (var l in lifts)
        {
            l.GetType().GetMethod("Awake", rf).Invoke(l, null);
            l.SetPaused(false);
            mechanisms.Add((System.Action)System.Delegate.CreateDelegate(typeof(System.Action), l, liftTick));
        }
        var checkpoints = runData.FindProperty("checkpoints");
        for (int restart = 0; restart < checkpoints.arraySize; restart++)
        {
        var point = (Transform)checkpoints.GetArrayElementAtIndex(restart).objectReferenceValue;
        foreach (var gate in gates) gate.ResetCycle();
        foreach (var lift in lifts) lift.ResetCycle();
        rider.ResetRider(point.position);
        rider.BeginRide();
        var local = scene.GetPhysicsScene2D();
        Physics2D.SyncTransforms();
        int targetIndex = 0;
        while (targetIndex < targets.Count && targets[targetIndex].Lip.x < point.position.x) targetIndex++;
        int jumpCount = 0, passed = 0;
        float chargingSince = -1f;
        var jumpDetails = new System.Collections.Generic.List<string>();
        int ticks;
        Vector2 lastLaunch = Vector2.zero;
        float lastVX = 0, lastDepth = 0;
        string lastKind = "";
        var misses = new System.Collections.Generic.List<string>();
        for (ticks = 0; ticks < 10000; ticks++)
        {
            Vector2 board = rider.TrackPosition;
            if (board.x >= finish.position.x || board.y < wall || rider.HitBarrier || rider.LoopFallImpact || rider.FlipBailed)
                break;
            foreach (var tickMechanism in mechanisms) tickMechanism();
            bool stopping = false;
            foreach (var gate in gates)
            {
                float dx = gate.transform.position.x - board.x;
                stopping |= !gate.CanPass && dx > 1.2f && dx < 1.9f + body.velocity.x * body.velocity.x / 27f;
            }
            drive.SetValue(rider, 1);
            brake.SetValue(rider, stopping);
            touchLeft.SetValue(rider, stopping);
            while (targetIndex < targets.Count &&
                (targets[targetIndex].Kind == "wall" || targets[targetIndex].Lip.x + 0.7f < board.x))
            {
                var skipped = targets[targetIndex++];
                if (skipped.Kind != "wall" && skipped.Kind != "hurdle")
                    misses.Add(skipped.Kind + "@" + skipped.Lip.x.ToString("0.0"));
            }
            if (targetIndex < targets.Count && !stopping)
            {
                var target = targets[targetIndex];
                float width = target.Landing.x - target.Lip.x;
                float lead = target.Kind == "hurdle" ? 2.9f : target.Kind == "charged" ? .82f : target.Kind == "edge" ? .47f :
                    target.Kind == "railExit" ? .65f : 1.05f;
                float hold = target.Kind == "hurdle" ? 0.23f : target.Kind == "charged" ? 0.56f :
                    target.Kind == "railEnter" ? .32f : target.Kind == "railExit" ? .38f :
                    target.Kind == "edge" ? .385f : width < 4.6f ? .26f : .51f;
                if (target.Kind != "hurdle" && board.y > target.Lip.y + 1.2f && body.velocity.y < -2f)
                    lead = -0.34f;
                float dx = target.Lip.x - board.x;
                float launchSpeed = Mathf.Clamp(body.velocity.x, 6f, 14f);
                float now = ticks * Time.fixedDeltaTime;
                float arm = lead + hold * launchSpeed;
                if (target.Kind == "charged") arm = Mathf.Min(arm, 7.12f);
                if (stage == 2 && width >= 6f) arm = 6.95f;
                if (stage == 2 && target.Kind == "standard" && width >= 4.6f) arm = lead + 0.485f * launchSpeed;
                if (stage == 2 && width >= 6f) arm = 6.95f;
                if (chargingSince < 0f && dx <= arm && (float)grace.GetValue(jump) > 0f && !rider.IsGuided &&
                    (target.Kind != "railExit" || rider.IsGrinding))
                {
                    setHeld(true, now, duration, false);
                    if (rider.IsCharging) chargingSince = now;
                    else setHeld(false, now, duration, false);
                }
                if (chargingSince >= 0f && dx <= lead)
                {
                    setHeld(false, now, duration, rider.IsGuided);
                    jumpDetails.Add(target.Kind + "@" + target.Lip.x.ToString("0.00") + " hold=" +
                        (now - chargingSince).ToString("0.00") + " xlead=" + dx.ToString("0.00") + " vx=" + body.velocity.x.ToString("0.00"));
                    chargingSince = -1f;
                    lastLaunch = board;
                    lastVX = body.velocity.x;
                    lastDepth = dx;
                    lastKind = target.Kind;
                    jumpCount++;
                    targetIndex++;
                }
            }
            skaterTick();
            if (!local.Simulate(Time.fixedDeltaTime)) throw new System.InvalidOperationException("Preview physics not simulated.");
        }
        Vector2 position = rider.TrackPosition;
        foreach (var target in targets)
            if (target.Kind != "hurdle" && position.x >= target.Landing.x + 0.3f) passed++;
        results.Add(new { stage, checkpoint=restart+1, finished = position.x >= finish.position.x, passed, targets = normalIndex,
            seconds = Mathf.Round(ticks * Time.fixedDeltaTime * 10f) / 10f, x = Mathf.Round(position.x * 10f) / 10f, y = Mathf.Round(position.y * 10f) / 10f,
            barrier = rider.HitBarrier, loopFall = rider.LoopFallImpact, flipBail = rider.FlipBailed, jumps = jumpCount, misses,
            lastLaunch = System.Math.Round(lastLaunch.x, 2), lastLaunchY = System.Math.Round(lastLaunch.y, 2),
            lastVX = System.Math.Round(lastVX, 2), lastLead = System.Math.Round(lastDepth, 2), lastKind, lastInputs = jumpDetails.GetRange(Mathf.Max(0,jumpDetails.Count-4),Mathf.Min(4,jumpDetails.Count)) });
        }
    }
    catch (System.Exception e)
    {
        results.Add(new { stage, error = e.GetBaseException().ToString() });
    }
    finally
    {
        UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
    }
}
return results;

}
private static object NegativeRail()
{

var rf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var riderType = typeof(StreetSkate.RooftopSkater);
var fixedTick = riderType.GetMethod("FixedUpdate", rf);
var drive = riderType.GetField("driveDirection", rf);
var brake = riderType.GetField("braking", rf);
var touchLeft = riderType.GetField("touchLeft", rf);
var dataField = riderType.GetField("jump", rf);
var chargeDuration = riderType.GetField("chargeDuration", rf);
var gateTick = typeof(StreetSkate.RooftopGate).GetMethod("FixedUpdate", rf);
var liftTick = typeof(StreetSkate.RooftopLift).GetMethod("FixedUpdate", rf);
var paths = StagePaths();
var results = new System.Collections.Generic.List<object>();
var openPreview = typeof(UnityEditor.SceneManagement.EditorSceneManager).GetMethod("OpenPreviewScene",
    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static,
    null, new System.Type[] { typeof(string) }, null);
for (int stage = 1; stage <= 20; stage++)
{
    if (stage != 13 && stage != 17 && stage != 20) continue;
    var scene = (UnityEngine.SceneManagement.Scene)openPreview.Invoke(null, new object[] { paths[stage-1] });
    try
    {
        StreetSkate.RooftopRun run = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            var component = root.GetComponent<StreetSkate.RooftopRun>();
            if (component != null) run = component;
        }
        var runData = new SerializedObject(run);
        var rider = (StreetSkate.RooftopSkater)runData.FindProperty("rider").objectReferenceValue;
        var spawn = (Transform)runData.FindProperty("spawn").objectReferenceValue;
        var finish = (Transform)runData.FindProperty("finish").objectReferenceValue;
        var course = finish.parent;
        var wall = runData.FindProperty("fallHeight").floatValue;
        riderType.GetProperty("DistrictArt", rf).SetValue(rider, runData.FindProperty("districtArt").objectReferenceValue, null);
        riderType.GetField("animator", rf).SetValue(rider, null);
        riderType.GetMethod("Awake", rf).Invoke(rider, null);
        var skaterTick = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), rider, fixedTick);
        var body = rider.GetComponent<Rigidbody2D>();
        var jump = dataField.GetValue(rider);
        float duration = (float)chargeDuration.GetValue(rider);
        var setHeld = (System.Action<bool,float,float,bool>)System.Delegate.CreateDelegate(
            typeof(System.Action<bool,float,float,bool>), jump, jump.GetType().GetMethod("SetJumpHeld", rf));
        var grace = jump.GetType().GetField("groundGrace", rf);
        var buffer = jump.GetType().GetField("jumpBuffer", rf);
        var charge = jump.GetType().GetField("bufferedCharge", rf);
        var gates = course.GetComponentsInChildren<StreetSkate.RooftopGate>();
        var lifts = course.GetComponentsInChildren<StreetSkate.RooftopLift>();
        var barriers = course.GetComponentsInChildren<BoxCollider2D>();
        var pieces = new System.Collections.Generic.List<EdgeCollider2D>();
        foreach (var e in course.GetComponentsInChildren<EdgeCollider2D>())
            if (e.name == "Rideable deck" || e.name == "Wallride run-in and lip") pieces.Add(e);
        pieces.Sort((a,b) => a.points[0].x.CompareTo(b.points[0].x));
        var targets = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Repeat(new { Lip = Vector2.zero, Landing = Vector2.zero, Kind = "" }, 0));
        int normalIndex = 0;
        for (int i = 1; i < pieces.Count; i++)
        {
            var p = pieces[i-1].points;
            Vector2 lip = p[p.Length-1];
            Vector2 landing = pieces[i].points[0];
            bool wallGap = pieces[i-1].name.StartsWith("Wallride");
            string mode = wallGap ? "wall" : stage < 13 ? "standard" : normalIndex % 2 == 0 ? "charged" : "edge";
            if (!wallGap) normalIndex++;
            if (!wallGap && landing.x - lip.x > 16f)
            {
                foreach (var edge in course.GetComponentsInChildren<EdgeCollider2D>())
                {
                    if (edge.name != "Cross-gap transfer rail") continue;
                    var path = edge.points;
                    if (path[0].x < lip.x || path[0].x > landing.x) continue;
                    targets.Add(new { Lip = lip, Landing = path[0], Kind = "railEnter" });
                    targets.Add(new { Lip = path[1], Landing = landing, Kind = "railExit" });
                }
            }
            else targets.Add(new { Lip = lip, Landing = landing, Kind = mode });
        }
        foreach (var box in barriers)
            if (box.name == "Low yellow hurdle")
                targets.Add(new { Lip = (Vector2)box.transform.position, Landing = (Vector2)box.transform.position, Kind = "hurdle" });
        targets.Sort((a,b) => a.Lip.x.CompareTo(b.Lip.x));
        var mechanisms = new System.Collections.Generic.List<System.Action>();
        foreach (var g in gates)
        {
            g.GetType().GetMethod("Awake", rf).Invoke(g, null);
            g.SetPaused(false);
            mechanisms.Add((System.Action)System.Delegate.CreateDelegate(typeof(System.Action), g, gateTick));
        }
        foreach (var l in lifts)
        {
            l.GetType().GetMethod("Awake", rf).Invoke(l, null);
            l.SetPaused(false);
            mechanisms.Add((System.Action)System.Delegate.CreateDelegate(typeof(System.Action), l, liftTick));
        }
        rider.ResetRider(spawn.position);
        rider.BeginRide();
        var local = scene.GetPhysicsScene2D();
        Physics2D.SyncTransforms();
        int targetIndex = 0;
        int jumpCount = 0, passed = 0;
        float chargingSince = -1f;
        var jumpDetails = new System.Collections.Generic.List<string>();
        int ticks;
        Vector2 lastLaunch = Vector2.zero;
        float lastVX = 0, lastDepth = 0;
        string lastKind = "";
        var misses = new System.Collections.Generic.List<string>();
        for (ticks = 0; ticks < 10000; ticks++)
        {
            Vector2 board = rider.TrackPosition;
            if (board.x >= finish.position.x || board.y < wall || rider.HitBarrier || rider.LoopFallImpact || rider.FlipBailed)
                break;
            foreach (var tickMechanism in mechanisms) tickMechanism();
            bool stopping = false;
            foreach (var gate in gates)
            {
                float dx = gate.transform.position.x - board.x;
                stopping |= !gate.CanPass && dx > 1.2f && dx < 1.9f + body.velocity.x * body.velocity.x / 27f;
            }
            drive.SetValue(rider, 1);
            brake.SetValue(rider, stopping);
            touchLeft.SetValue(rider, stopping);
            while (targetIndex < targets.Count &&
                (targets[targetIndex].Kind == "wall" || targets[targetIndex].Lip.x + 0.7f < board.x))
            {
                var skipped = targets[targetIndex++];
                if (skipped.Kind != "wall" && skipped.Kind != "hurdle")
                    misses.Add(skipped.Kind + "@" + skipped.Lip.x.ToString("0.0"));
            }
            if (targetIndex < targets.Count && !stopping)
            {
                var target = targets[targetIndex];
                float width = target.Landing.x - target.Lip.x;
                float lead = target.Kind == "hurdle" ? 2.9f : target.Kind == "charged" ? .82f : target.Kind == "edge" ? .47f :
                    target.Kind == "railExit" ? .65f : 1.05f;
                float hold = target.Kind == "hurdle" ? 0.23f : target.Kind == "charged" ? 0.56f :
                    target.Kind == "railEnter" ? .32f : target.Kind == "railExit" ? .38f :
                    target.Kind == "edge" ? .385f : width < 4.6f ? .26f : .51f;
                if (target.Kind != "hurdle" && board.y > target.Lip.y + 1.2f && body.velocity.y < -2f)
                    lead = -0.34f;
                float dx = target.Lip.x - board.x;
                float launchSpeed = Mathf.Clamp(body.velocity.x, 6f, 14f);
                float now = ticks * Time.fixedDeltaTime;
                float arm = lead + hold * launchSpeed;
                if (target.Kind == "charged") arm = Mathf.Min(arm, 7.12f);
                if (stage == 2 && width >= 6f) arm = 6.95f;
                if (stage == 2 && target.Kind == "standard" && width >= 4.6f) arm = lead + 0.485f * launchSpeed;
                if (stage == 2 && width >= 6f) arm = 6.95f;
                if (chargingSince < 0f && dx <= arm && (float)grace.GetValue(jump) > 0f && !rider.IsGuided &&
                    (target.Kind != "railExit" || rider.IsGrinding))
                {
                    setHeld(true, now, duration, false);
                    if (rider.IsCharging) chargingSince = now;
                    else setHeld(false, now, duration, false);
                }
                if (chargingSince >= 0f && dx <= lead && target.Kind != "railExit")
                {
                    setHeld(false, now, duration, rider.IsGuided);
                    jumpDetails.Add(target.Kind + "@" + target.Lip.x.ToString("0.00") + " hold=" +
                        (now - chargingSince).ToString("0.00") + " xlead=" + dx.ToString("0.00") + " vx=" + body.velocity.x.ToString("0.00"));
                    chargingSince = -1f;
                    lastLaunch = board;
                    lastVX = body.velocity.x;
                    lastDepth = dx;
                    lastKind = target.Kind;
                    jumpCount++;
                    targetIndex++;
                }
            }
            skaterTick();
            if (!local.Simulate(Time.fixedDeltaTime)) throw new System.InvalidOperationException("Preview physics not simulated.");
        }
        Vector2 position = rider.TrackPosition;
        foreach (var target in targets)
            if (target.Kind != "hurdle" && position.x >= target.Landing.x + 0.3f) passed++;
        results.Add(new { stage, finished = position.x >= finish.position.x, passed, targets = normalIndex,
            seconds = Mathf.Round(ticks * Time.fixedDeltaTime * 10f) / 10f, x = Mathf.Round(position.x * 10f) / 10f, y = Mathf.Round(position.y * 10f) / 10f,
            barrier = rider.HitBarrier, loopFall = rider.LoopFallImpact, flipBail = rider.FlipBailed, jumps = jumpCount, misses,
            lastLaunch = System.Math.Round(lastLaunch.x, 2), lastLaunchY = System.Math.Round(lastLaunch.y, 2),
            lastVX = System.Math.Round(lastVX, 2), lastLead = System.Math.Round(lastDepth, 2), lastKind, lastInputs = jumpDetails.GetRange(Mathf.Max(0,jumpDetails.Count-4),Mathf.Min(4,jumpDetails.Count)) });
    }
    catch (System.Exception e)
    {
        results.Add(new { stage, error = e.GetBaseException().ToString() });
    }
    finally
    {
        UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
    }
}
return results;

}
private static object NegativeGate()
{

var rf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var riderType = typeof(StreetSkate.RooftopSkater);
var fixedTick = riderType.GetMethod("FixedUpdate", rf);
var drive = riderType.GetField("driveDirection", rf);
var brake = riderType.GetField("braking", rf);
var touchLeft = riderType.GetField("touchLeft", rf);
var dataField = riderType.GetField("jump", rf);
var chargeDuration = riderType.GetField("chargeDuration", rf);
var gateTick = typeof(StreetSkate.RooftopGate).GetMethod("FixedUpdate", rf);
var liftTick = typeof(StreetSkate.RooftopLift).GetMethod("FixedUpdate", rf);
var paths = StagePaths();
var results = new System.Collections.Generic.List<object>();
var openPreview = typeof(UnityEditor.SceneManagement.EditorSceneManager).GetMethod("OpenPreviewScene",
    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static,
    null, new System.Type[] { typeof(string) }, null);
for (int stage = 17; stage <= 17; stage++)
{
    var scene = (UnityEngine.SceneManagement.Scene)openPreview.Invoke(null, new object[] { paths[stage-1] });
    try
    {
        StreetSkate.RooftopRun run = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            var component = root.GetComponent<StreetSkate.RooftopRun>();
            if (component != null) run = component;
        }
        var runData = new SerializedObject(run);
        var rider = (StreetSkate.RooftopSkater)runData.FindProperty("rider").objectReferenceValue;
        var spawn = (Transform)runData.FindProperty("spawn").objectReferenceValue;
        var finish = (Transform)runData.FindProperty("finish").objectReferenceValue;
        var course = finish.parent;
        var wall = runData.FindProperty("fallHeight").floatValue;
        riderType.GetProperty("DistrictArt", rf).SetValue(rider, runData.FindProperty("districtArt").objectReferenceValue, null);
        riderType.GetField("animator", rf).SetValue(rider, null);
        riderType.GetMethod("Awake", rf).Invoke(rider, null);
        var skaterTick = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), rider, fixedTick);
        var body = rider.GetComponent<Rigidbody2D>();
        var jump = dataField.GetValue(rider);
        float duration = (float)chargeDuration.GetValue(rider);
        var setHeld = (System.Action<bool,float,float,bool>)System.Delegate.CreateDelegate(
            typeof(System.Action<bool,float,float,bool>), jump, jump.GetType().GetMethod("SetJumpHeld", rf));
        var grace = jump.GetType().GetField("groundGrace", rf);
        var buffer = jump.GetType().GetField("jumpBuffer", rf);
        var charge = jump.GetType().GetField("bufferedCharge", rf);
        var gates = course.GetComponentsInChildren<StreetSkate.RooftopGate>();
        var lifts = course.GetComponentsInChildren<StreetSkate.RooftopLift>();
        var barriers = course.GetComponentsInChildren<BoxCollider2D>();
        var pieces = new System.Collections.Generic.List<EdgeCollider2D>();
        foreach (var e in course.GetComponentsInChildren<EdgeCollider2D>())
            if (e.name == "Rideable deck" || e.name == "Wallride run-in and lip") pieces.Add(e);
        pieces.Sort((a,b) => a.points[0].x.CompareTo(b.points[0].x));
        var targets = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Repeat(new { Lip = Vector2.zero, Landing = Vector2.zero, Kind = "" }, 0));
        int normalIndex = 0;
        for (int i = 1; i < pieces.Count; i++)
        {
            var p = pieces[i-1].points;
            Vector2 lip = p[p.Length-1];
            Vector2 landing = pieces[i].points[0];
            bool wallGap = pieces[i-1].name.StartsWith("Wallride");
            string mode = wallGap ? "wall" : stage < 13 ? "standard" : normalIndex % 2 == 0 ? "charged" : "edge";
            if (!wallGap) normalIndex++;
            if (!wallGap && landing.x - lip.x > 16f)
            {
                foreach (var edge in course.GetComponentsInChildren<EdgeCollider2D>())
                {
                    if (edge.name != "Cross-gap transfer rail") continue;
                    var path = edge.points;
                    if (path[0].x < lip.x || path[0].x > landing.x) continue;
                    targets.Add(new { Lip = lip, Landing = path[0], Kind = "railEnter" });
                    targets.Add(new { Lip = path[1], Landing = landing, Kind = "railExit" });
                }
            }
            else targets.Add(new { Lip = lip, Landing = landing, Kind = mode });
        }
        foreach (var box in barriers)
            if (box.name == "Low yellow hurdle")
                targets.Add(new { Lip = (Vector2)box.transform.position, Landing = (Vector2)box.transform.position, Kind = "hurdle" });
        targets.Sort((a,b) => a.Lip.x.CompareTo(b.Lip.x));
        var mechanisms = new System.Collections.Generic.List<System.Action>();
        foreach (var g in gates)
        {
            g.GetType().GetMethod("Awake", rf).Invoke(g, null);
            g.SetPaused(false);
            mechanisms.Add((System.Action)System.Delegate.CreateDelegate(typeof(System.Action), g, gateTick));
        }
        foreach (var l in lifts)
        {
            l.GetType().GetMethod("Awake", rf).Invoke(l, null);
            l.SetPaused(false);
            mechanisms.Add((System.Action)System.Delegate.CreateDelegate(typeof(System.Action), l, liftTick));
        }
        rider.ResetRider(spawn.position);
        rider.BeginRide();
        var local = scene.GetPhysicsScene2D();
        Physics2D.SyncTransforms();
        int targetIndex = 0;
        int jumpCount = 0, passed = 0;
        float chargingSince = -1f;
        var jumpDetails = new System.Collections.Generic.List<string>();
        int ticks;
        Vector2 lastLaunch = Vector2.zero;
        float lastVX = 0, lastDepth = 0;
        string lastKind = "";
        var misses = new System.Collections.Generic.List<string>();
        for (ticks = 0; ticks < 10000; ticks++)
        {
            Vector2 board = rider.TrackPosition;
            if (board.x >= finish.position.x || board.y < wall || rider.HitBarrier || rider.LoopFallImpact || rider.FlipBailed)
                break;
            foreach (var tickMechanism in mechanisms) tickMechanism();
            bool stopping = false;
            foreach (var gate in gates)
            {
                float dx = gate.transform.position.x - board.x;
                bool covered = System.Array.Exists(barriers, box=>box.name == "Gate overhead" &&
                    Mathf.Abs(box.transform.position.x - gate.transform.position.x) < .2f);
                stopping |= !covered && !gate.CanPass && dx > 1.2f && dx < 1.9f + body.velocity.x * body.velocity.x / 27f;
            }
            drive.SetValue(rider, 1);
            brake.SetValue(rider, stopping);
            touchLeft.SetValue(rider, stopping);
            while (targetIndex < targets.Count &&
                (targets[targetIndex].Kind == "wall" || targets[targetIndex].Lip.x + 0.7f < board.x))
            {
                var skipped = targets[targetIndex++];
                if (skipped.Kind != "wall" && skipped.Kind != "hurdle")
                    misses.Add(skipped.Kind + "@" + skipped.Lip.x.ToString("0.0"));
            }
            if (targetIndex < targets.Count && !stopping)
            {
                var target = targets[targetIndex];
                float width = target.Landing.x - target.Lip.x;
                float lead = target.Kind == "hurdle" ? 2.9f : target.Kind == "charged" ? .82f : target.Kind == "edge" ? .47f :
                    target.Kind == "railExit" ? .65f : 1.05f;
                float hold = target.Kind == "hurdle" ? 0.23f : target.Kind == "charged" ? 0.56f :
                    target.Kind == "railEnter" ? .32f : target.Kind == "railExit" ? .38f :
                    target.Kind == "edge" ? .385f : width < 4.6f ? .26f : .51f;
                if (target.Kind != "hurdle" && board.y > target.Lip.y + 1.2f && body.velocity.y < -2f)
                    lead = -0.34f;
                float dx = target.Lip.x - board.x;
                float launchSpeed = Mathf.Clamp(body.velocity.x, 6f, 14f);
                float now = ticks * Time.fixedDeltaTime;
                float arm = lead + hold * launchSpeed;
                if (target.Kind == "charged") arm = Mathf.Min(arm, 7.12f);
                if (stage == 2 && width >= 6f) arm = 6.95f;
                if (stage == 2 && target.Kind == "standard" && width >= 4.6f) arm = lead + 0.485f * launchSpeed;
                if (stage == 2 && width >= 6f) arm = 6.95f;
                if (chargingSince < 0f && dx <= arm && (float)grace.GetValue(jump) > 0f && !rider.IsGuided &&
                    (target.Kind != "railExit" || rider.IsGrinding))
                {
                    setHeld(true, now, duration, false);
                    if (rider.IsCharging) chargingSince = now;
                    else setHeld(false, now, duration, false);
                }
                if (chargingSince >= 0f && dx <= lead)
                {
                    setHeld(false, now, duration, rider.IsGuided);
                    jumpDetails.Add(target.Kind + "@" + target.Lip.x.ToString("0.00") + " hold=" +
                        (now - chargingSince).ToString("0.00") + " xlead=" + dx.ToString("0.00") + " vx=" + body.velocity.x.ToString("0.00"));
                    chargingSince = -1f;
                    lastLaunch = board;
                    lastVX = body.velocity.x;
                    lastDepth = dx;
                    lastKind = target.Kind;
                    jumpCount++;
                    targetIndex++;
                }
            }
            skaterTick();
            if (!local.Simulate(Time.fixedDeltaTime)) throw new System.InvalidOperationException("Preview physics not simulated.");
        }
        Vector2 position = rider.TrackPosition;
        foreach (var target in targets)
            if (target.Kind != "hurdle" && position.x >= target.Landing.x + 0.3f) passed++;
        results.Add(new { stage, finished = position.x >= finish.position.x, passed, targets = normalIndex,
            seconds = Mathf.Round(ticks * Time.fixedDeltaTime * 10f) / 10f, x = Mathf.Round(position.x * 10f) / 10f, y = Mathf.Round(position.y * 10f) / 10f,
            barrier = rider.HitBarrier, loopFall = rider.LoopFallImpact, flipBail = rider.FlipBailed, jumps = jumpCount, misses,
            lastLaunch = System.Math.Round(lastLaunch.x, 2), lastLaunchY = System.Math.Round(lastLaunch.y, 2),
            lastVX = System.Math.Round(lastVX, 2), lastLead = System.Math.Round(lastDepth, 2), lastKind, lastInputs = jumpDetails.GetRange(Mathf.Max(0,jumpDetails.Count-4),Mathf.Min(4,jumpDetails.Count)) });
    }
    catch (System.Exception e)
    {
        results.Add(new { stage, error = e.GetBaseException().ToString() });
    }
    finally
    {
        UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
    }
}
return results;

}
private static object Camera()
{

var rf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var riderType = typeof(StreetSkate.RooftopSkater);
var fixedTick = riderType.GetMethod("FixedUpdate", rf);
var drive = riderType.GetField("driveDirection", rf);
var brake = riderType.GetField("braking", rf);
var touchLeft = riderType.GetField("touchLeft", rf);
var dataField = riderType.GetField("jump", rf);
var chargeDuration = riderType.GetField("chargeDuration", rf);
var gateTick = typeof(StreetSkate.RooftopGate).GetMethod("FixedUpdate", rf);
var liftTick = typeof(StreetSkate.RooftopLift).GetMethod("FixedUpdate", rf);
var paths = StagePaths();
var results = new System.Collections.Generic.List<object>();
var openPreview = typeof(UnityEditor.SceneManagement.EditorSceneManager).GetMethod("OpenPreviewScene",
    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static,
    null, new System.Type[] { typeof(string) }, null);
for (int stage = 1; stage <= 20; stage++)
{
    if (stage != 4 && stage != 12 && stage != 20) continue;
    var scene = (UnityEngine.SceneManagement.Scene)openPreview.Invoke(null, new object[] { paths[stage-1] });
    float oldCineDelta = Cinemachine.CinemachineCore.UniformDeltaTimeOverride;
    RenderTexture previous = RenderTexture.active;
    var rt = new RenderTexture(1000,562,24);
    try
    {
        StreetSkate.RooftopRun run = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            var component = root.GetComponent<StreetSkate.RooftopRun>();
            if (component != null) run = component;
        }
        var runData = new SerializedObject(run);
        var rider = (StreetSkate.RooftopSkater)runData.FindProperty("rider").objectReferenceValue;
        var spawn = (Transform)runData.FindProperty("spawn").objectReferenceValue;
        var finish = (Transform)runData.FindProperty("finish").objectReferenceValue;
        var course = finish.parent;
        var wall = runData.FindProperty("fallHeight").floatValue;
        riderType.GetProperty("DistrictArt", rf).SetValue(rider, runData.FindProperty("districtArt").objectReferenceValue, null);
        riderType.GetField("animator", rf).SetValue(rider, null);
        riderType.GetMethod("Awake", rf).Invoke(rider, null);
        var skaterTick = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), rider, fixedTick);
        var body = rider.GetComponent<Rigidbody2D>();
        var jump = dataField.GetValue(rider);
        float duration = (float)chargeDuration.GetValue(rider);
        var setHeld = (System.Action<bool,float,float,bool>)System.Delegate.CreateDelegate(
            typeof(System.Action<bool,float,float,bool>), jump, jump.GetType().GetMethod("SetJumpHeld", rf));
        var grace = jump.GetType().GetField("groundGrace", rf);
        var buffer = jump.GetType().GetField("jumpBuffer", rf);
        var charge = jump.GetType().GetField("bufferedCharge", rf);
        var gates = course.GetComponentsInChildren<StreetSkate.RooftopGate>();
        var lifts = course.GetComponentsInChildren<StreetSkate.RooftopLift>();
        var barriers = course.GetComponentsInChildren<BoxCollider2D>();
        var pieces = new System.Collections.Generic.List<EdgeCollider2D>();
        foreach (var e in course.GetComponentsInChildren<EdgeCollider2D>())
            if (e.name == "Rideable deck" || e.name == "Wallride run-in and lip") pieces.Add(e);
        pieces.Sort((a,b) => a.points[0].x.CompareTo(b.points[0].x));
        var targets = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Repeat(new { Lip = Vector2.zero, Landing = Vector2.zero, Kind = "" }, 0));
        int normalIndex = 0;
        for (int i = 1; i < pieces.Count; i++)
        {
            var p = pieces[i-1].points;
            Vector2 lip = p[p.Length-1];
            Vector2 landing = pieces[i].points[0];
            bool wallGap = pieces[i-1].name.StartsWith("Wallride");
            string mode = wallGap ? "wall" : stage < 13 ? "standard" : normalIndex % 2 == 0 ? "charged" : "edge";
            if (!wallGap) normalIndex++;
            if (!wallGap && landing.x - lip.x > 16f)
            {
                foreach (var edge in course.GetComponentsInChildren<EdgeCollider2D>())
                {
                    if (edge.name != "Cross-gap transfer rail") continue;
                    var path = edge.points;
                    if (path[0].x < lip.x || path[0].x > landing.x) continue;
                    targets.Add(new { Lip = lip, Landing = path[0], Kind = "railEnter" });
                    targets.Add(new { Lip = path[1], Landing = landing, Kind = "railExit" });
                }
            }
            else targets.Add(new { Lip = lip, Landing = landing, Kind = mode });
        }
        foreach (var box in barriers)
            if (box.name == "Low yellow hurdle")
                targets.Add(new { Lip = (Vector2)box.transform.position, Landing = (Vector2)box.transform.position, Kind = "hurdle" });
        targets.Sort((a,b) => a.Lip.x.CompareTo(b.Lip.x));
        var mechanisms = new System.Collections.Generic.List<System.Action>();
        foreach (var g in gates)
        {
            g.GetType().GetMethod("Awake", rf).Invoke(g, null);
            g.SetPaused(false);
            mechanisms.Add((System.Action)System.Delegate.CreateDelegate(typeof(System.Action), g, gateTick));
        }
        foreach (var l in lifts)
        {
            l.GetType().GetMethod("Awake", rf).Invoke(l, null);
            l.SetPaused(false);
            mechanisms.Add((System.Action)System.Delegate.CreateDelegate(typeof(System.Action), l, liftTick));
        }
        rider.ResetRider(spawn.position);
        rider.BeginRide();
        var local = scene.GetPhysicsScene2D();
        var director = System.Array.Find(scene.GetRootGameObjects(),g=>g.GetComponent<StreetSkate.RooftopCamera>() != null).GetComponent<StreetSkate.RooftopCamera>();
        var fields = new SerializedObject(director);
        var camera = director.GetComponent<Camera>();
        var cine = (Cinemachine.CinemachineVirtualCamera)fields.FindProperty("virtualCamera").objectReferenceValue;
        typeof(StreetSkate.RooftopCamera).GetMethod("Awake", rf).Invoke(director,null);
        Cinemachine.CinemachineCore.UniformDeltaTimeOverride = Time.fixedDeltaTime;
        camera.overrideSceneCullingMask = UnityEditor.SceneManagement.EditorSceneManager.GetSceneCullingMask(scene);
        camera.targetTexture = rt;
        camera.aspect = 1000f / 562f;
        director.Warp(Vector3.zero);
        float[] marks;
        if (stage == 4) marks = new[]{ -1f, 15f, 26f, 39f };
        else if (stage == 12) marks = new[] { -1f, 55f, 70f, 96f, 108f };
        else
        {
            float lip = targets.Find(item=>item.Kind == "railEnter").Lip.x;
            marks = new[] { -1f, 14f, 28f, 43f, 125f, lip - 1f, lip + 8f, lip + 17f };
        }
        int frame = 0;
        var captures = new System.Collections.Generic.List<object>();
        Physics2D.SyncTransforms();

        Physics2D.SyncTransforms();
        int targetIndex = 0;
        int jumpCount = 0, passed = 0;
        float chargingSince = -1f;
        var jumpDetails = new System.Collections.Generic.List<string>();
        int ticks;
        Vector2 lastLaunch = Vector2.zero;
        float lastVX = 0, lastDepth = 0;
        string lastKind = "";
        var misses = new System.Collections.Generic.List<string>();
        for (ticks = 0; ticks < 10000; ticks++)
        {
            Vector2 board = rider.TrackPosition;
            if (board.x >= finish.position.x || board.y < wall || rider.HitBarrier || rider.LoopFallImpact || rider.FlipBailed)
                break;
            foreach (var tickMechanism in mechanisms) tickMechanism();
            bool stopping = false;
            foreach (var gate in gates)
            {
                float dx = gate.transform.position.x - board.x;
                stopping |= !gate.CanPass && dx > 1.2f && dx < 1.9f + body.velocity.x * body.velocity.x / 27f;
            }
            drive.SetValue(rider, 1);
            brake.SetValue(rider, stopping);
            touchLeft.SetValue(rider, stopping);
            while (targetIndex < targets.Count &&
                (targets[targetIndex].Kind == "wall" || targets[targetIndex].Lip.x + 0.7f < board.x))
            {
                var skipped = targets[targetIndex++];
                if (skipped.Kind != "wall" && skipped.Kind != "hurdle")
                    misses.Add(skipped.Kind + "@" + skipped.Lip.x.ToString("0.0"));
            }
            if (targetIndex < targets.Count && !stopping)
            {
                var target = targets[targetIndex];
                float width = target.Landing.x - target.Lip.x;
                float lead = target.Kind == "hurdle" ? 2.9f : target.Kind == "charged" ? .82f : target.Kind == "edge" ? .47f :
                    target.Kind == "railExit" ? .65f : 1.05f;
                float hold = target.Kind == "hurdle" ? 0.23f : target.Kind == "charged" ? 0.56f :
                    target.Kind == "railEnter" ? .32f : target.Kind == "railExit" ? .38f :
                    target.Kind == "edge" ? .385f : width < 4.6f ? .26f : .51f;
                if (target.Kind != "hurdle" && board.y > target.Lip.y + 1.2f && body.velocity.y < -2f)
                    lead = -0.34f;
                float dx = target.Lip.x - board.x;
                float launchSpeed = Mathf.Clamp(body.velocity.x, 6f, 14f);
                float now = ticks * Time.fixedDeltaTime;
                float arm = lead + hold * launchSpeed;
                if (target.Kind == "charged") arm = Mathf.Min(arm, 7.12f);
                if (stage == 2 && width >= 6f) arm = 6.95f;
                if (stage == 2 && target.Kind == "standard" && width >= 4.6f) arm = lead + 0.485f * launchSpeed;
                if (stage == 2 && width >= 6f) arm = 6.95f;
                if (chargingSince < 0f && dx <= arm && (float)grace.GetValue(jump) > 0f && !rider.IsGuided &&
                    (target.Kind != "railExit" || rider.IsGrinding))
                {
                    setHeld(true, now, duration, false);
                    if (rider.IsCharging) chargingSince = now;
                    else setHeld(false, now, duration, false);
                }
                if (chargingSince >= 0f && dx <= lead)
                {
                    setHeld(false, now, duration, rider.IsGuided);
                    jumpDetails.Add(target.Kind + "@" + target.Lip.x.ToString("0.00") + " hold=" +
                        (now - chargingSince).ToString("0.00") + " xlead=" + dx.ToString("0.00") + " vx=" + body.velocity.x.ToString("0.00"));
                    chargingSince = -1f;
                    lastLaunch = board;
                    lastVX = body.velocity.x;
                    lastDepth = dx;
                    lastKind = target.Kind;
                    jumpCount++;
                    targetIndex++;
                }
            }
            skaterTick();
            if (!local.Simulate(Time.fixedDeltaTime)) throw new System.InvalidOperationException("Preview physics not simulated.");
            director.Tick();
            cine.InternalUpdateCameraState(Vector3.up,Time.fixedDeltaTime);
            if (frame < marks.Length && rider.TrackPosition.x >= marks[frame])
            {
                var state = cine.State;
                camera.transform.SetPositionAndRotation(state.FinalPosition,state.FinalOrientation);
                camera.orthographicSize = state.Lens.OrthographicSize;
                camera.Render();
                RenderTexture.active = rt;
                var img = new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                img.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                img.Apply();
                string name = "campaign-" + stage.ToString("00") + "-" + frame.ToString("00");
                System.IO.File.WriteAllBytes("Library/StreetSkateCameraReview/" + name + ".png",img.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(img);
                captures.Add(new {name,rider=rider.TrackPosition.ToString("F2"), center=camera.transform.position.ToString("F2"), size=camera.orthographicSize,
                    right=camera.transform.position.x + camera.aspect*camera.orthographicSize,
                    bottom=camera.transform.position.y - camera.orthographicSize});
                frame++;
            }
        }

        Vector2 position = rider.TrackPosition;
        foreach (var target in targets)
            if (target.Kind != "hurdle" && position.x >= target.Landing.x + 0.3f) passed++;
        results.Add(new { stage, finished = position.x >= finish.position.x, passed, targets = normalIndex,
            seconds = Mathf.Round(ticks * Time.fixedDeltaTime * 10f) / 10f, x = Mathf.Round(position.x * 10f) / 10f, y = Mathf.Round(position.y * 10f) / 10f,
            barrier = rider.HitBarrier, loopFall = rider.LoopFallImpact, flipBail = rider.FlipBailed, jumps = jumpCount, misses,
            lastLaunch = System.Math.Round(lastLaunch.x, 2), lastLaunchY = System.Math.Round(lastLaunch.y, 2),
            lastVX = System.Math.Round(lastVX, 2), lastLead = System.Math.Round(lastDepth, 2), lastKind, lastInputs = jumpDetails.GetRange(Mathf.Max(0,jumpDetails.Count-4),Mathf.Min(4,jumpDetails.Count)), captures });
    }
    catch (System.Exception e)
    {
        results.Add(new { stage, error = e.GetBaseException().ToString() });
    }
    finally
    {
        Cinemachine.CinemachineCore.UniformDeltaTimeOverride = oldCineDelta;
        RenderTexture.active = previous;
        UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
        UnityEngine.Object.DestroyImmediate(rt);
    }
}
return results;

}
}

