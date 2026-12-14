using System.Collections.Generic;
using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopRun
    {
        private enum TutorialStep { Waiting, Prompt, Complete }

        private const float HookTutorialAirTime = 0.28f;
        private const float HookTutorialHeight = 0.9f;
        private const float TutorialFadeTime = 0.22f;
        private const float DuctTutorialLead = 4f;
        private const string HookTutorialText = "按住跳跃 · 挂住前方挂点";
        private const string DuctTutorialText = "按住跳跃蹲下 · 滑出低顶通道后再松手";
        private const string BrakeTutorialText = "按住刹车 · 等绿灯亮起、桥面展开";
        private const string BrakeTutorialSeenKey = "StreetSkate.Tutorial.BrakeBridge";
        private readonly List<BoxCollider2D> tutorialHurdles = new List<BoxCollider2D>();
        private RooftopCrouchDuct tutorialDuct;
        private RooftopBrakeBridge tutorialBrakeBridge;
        private TutorialStep tutorialStep;
        private bool tutorialPaused;
        private bool tutorialButtonVisible;
        private bool tutorialNeedsControlRelease;
        private float tutorialTimeScale;
        private float tutorialStartedAt;

        private bool IsFirstHookTutorial => stageIndex == 0 && campaign != null && rider.UsesTrackControls;

        private bool CanPromptHookTutorial => tutorialStep == TutorialStep.Waiting && IsFirstHookTutorial &&
            rider.IsOllieClearOfTakeoff(HookTutorialAirTime, HookTutorialHeight);

        private bool TryPauseAtBrakeBridge(Vector2 position)
        {
            if (tutorialBrakeBridge == null || tutorialStep != TutorialStep.Waiting ||
                !tutorialBrakeBridge.isActiveAndEnabled || !rider.IsOnDeck || rider.IsGuided || rider.OnStreetLine)
                return false;

            Vector2 start = tutorialBrakeBridge.BrakePadStart;
            float end = start.x + tutorialBrakeBridge.BrakePadWidth;
            const float inset = 0.35f;
            float nextX = position.x + Mathf.Max(0f, rider.HorizontalSpeed) * Time.fixedDeltaTime;
            if (position.x > end || nextX < start.x + inset || Mathf.Abs(position.y - start.y) >= 0.6f)
                return false;

            // Route sampling runs before the physics step moves the board across the pad.
            float stopX = Mathf.Clamp(position.x, start.x + inset, end - inset);
            rider.StopOnTutorialPad(stopX);
            hud.SetTelemetry(0f, Mathf.Max(trackProgress, Mathf.InverseLerp(spawn.position.x, finish.position.x, stopX)),
                false, false, 0f, BrakeTutorialText);
            PauseForTutorial();
            return true;
        }

        private bool UpdateTutorial(Vector2 position)
        {
            if (tutorialStep == TutorialStep.Prompt) return WaitForTutorialInput();
            if (tutorialStep != TutorialStep.Waiting || campaign == null || !rider.UsesTrackControls) return false;
            if (!CanPromptDuctTutorial(position) && (!CanPromptHookTutorial || FindCatchableStreetLine(position) != 0))
                return false;

            PauseForTutorial();
            return true;
        }

        private bool CanPromptDuctTutorial(Vector2 position)
        {
            if (tutorialDuct == null || !tutorialDuct.isActiveAndEnabled || !rider.IsOnDeck ||
                rider.HorizontalSpeed <= 0f || rider.IsGuided || rider.OnStreetLine) return false;

            Vector2 entrance = tutorialDuct.transform.position;
            float distance = entrance.x - position.x;
            return distance > 0f && distance <= DuctTutorialLead && Mathf.Abs(position.y - entrance.y) <= 1.2f;
        }

        private bool WaitForTutorialInput()
        {
            if (!tutorialPaused)
            {
                PauseForTutorial();
                return true;
            }

            bool held = tutorialBrakeBridge != null ? rider.IsHoldingBrake : rider.IsHoldingJump;
            if (!tutorialButtonVisible)
            {
                float progress = Mathf.Clamp01((Time.unscaledTime - tutorialStartedAt) / TutorialFadeTime);
                hud.SetTutorialReveal(progress);
                if (progress >= 1f)
                {
                    tutorialButtonVisible = true;
                    tutorialNeedsControlRelease = held;
                    if (tutorialBrakeBridge != null && held)
                        hud.SetTutorialPrompt("松开刹车后重新按住 · 等绿灯亮起");
                }
                return true;
            }

            if (tutorialNeedsControlRelease)
            {
                if (!held)
                {
                    tutorialNeedsControlRelease = false;
                    if (tutorialBrakeBridge != null) hud.SetTutorialPrompt(BrakeTutorialText);
                }
                return true;
            }
            if (!held) return true;

            if (tutorialBrakeBridge != null)
            {
                RooftopPreferences.SetInt(BrakeTutorialSeenKey, 1);
                RooftopPreferences.Save();
            }
            else if (tutorialDuct != null) rider.BeginDuctTutorialCharge();
            tutorialStep = TutorialStep.Complete;
            ReleaseTutorialPause();
            return false;
        }

        private void PauseForTutorial()
        {
            if (tutorialPaused) return;

            tutorialStep = TutorialStep.Prompt;
            tutorialButtonVisible = false;
            tutorialStartedAt = Time.unscaledTime;
            tutorialTimeScale = Time.timeScale;
            tutorialPaused = true;
            if (tutorialBrakeBridge != null) rider.SetBrakeTutorialPaused(true);
            // Freeze physics while the regular controls remain available.
            Time.timeScale = 0f;
            if (tutorialBrakeBridge != null) hud.ShowTutorial(BrakeTutorialText, RooftopSkater.Control.Left);
            else hud.ShowTutorial(tutorialDuct != null ? DuctTutorialText : HookTutorialText);
        }

        private void ReleaseTutorialPause()
        {
            if (!tutorialPaused) return;

            tutorialPaused = false;
            if (tutorialBrakeBridge != null) rider.SetBrakeTutorialPaused(false);
            if (Mathf.Approximately(Time.timeScale, 0f)) Time.timeScale = tutorialTimeScale;
            if (hud != null) hud.HideTutorial();
        }

        private void InitializeRouteGuide()
        {
            if (campaign == null || spawn.parent == null) return;

            if (stageIndex == 1 && rider.UsesTrackControls)
            {
                foreach (RooftopMechanism mechanism in routeMechanisms)
                {
                    if (mechanism is RooftopCrouchDuct duct &&
                        (tutorialDuct == null || duct.transform.position.x < tutorialDuct.transform.position.x))
                        tutorialDuct = duct;
                }
            }

            if (stageIndex == 4 && rider.UsesTrackControls && RooftopPreferences.GetInt(BrakeTutorialSeenKey, 0) == 0)
            {
                foreach (RooftopMechanism mechanism in routeMechanisms)
                {
                    if (mechanism is RooftopBrakeBridge bridge &&
                        (tutorialBrakeBridge == null || bridge.BrakePadStart.x < tutorialBrakeBridge.BrakePadStart.x))
                        tutorialBrakeBridge = bridge;
                }
            }

            foreach (BoxCollider2D obstacle in spawn.parent.GetComponentsInChildren<BoxCollider2D>())
            {
                if (obstacle.name == "Low yellow hurdle") tutorialHurdles.Add(obstacle);
            }
        }

        private string RouteGuide(Vector2 position)
        {
            if (campaign == null) return null;

            string action = StreetLineGuide(position) ?? GantryGuide(position);
            if (action != null) return action;

            foreach (RooftopMechanism mechanism in routeMechanisms)
            {
                if (mechanism == null || !mechanism.isActiveAndEnabled) continue;

                action = MechanismGuide(mechanism, position, stageIndex < 4);
                if (action != null) return action;
            }

            foreach (RooftopLift lift in lifts)
            {
                if (lift != null && lift.isActiveAndEnabled && NearGuide(position, lift.transform.position, 14f, 2f, 7f))
                {
                    return stageIndex == 1 ? "矮升降台 · 可借平台落脚，也可跳到对面宽屋顶" :
                        "升降台 · 等平台接近屋沿高度，再起跳";
                }
            }

            foreach (BoxCollider2D hurdle in tutorialHurdles)
            {
                if (!hurdle.isActiveAndEnabled) continue;

                Bounds bounds = hurdle.bounds;
                if (NearGuide(position, new Vector2(bounds.min.x, bounds.min.y), 8f, 0.5f))
                    return "黄色路障 · 按住跳跃蓄力，接近时松手越过";
            }

            return rider.TrackGuide;
        }

        private string StreetLineGuide(Vector2 position)
        {
            if (ridingStreetLine >= 0)
            {
                if (rider.CanReleaseInto(streetLines[ridingStreetLine])) return "挂点亮绿 · 松开跳跃，飞向接板区";

                return rider.IsHoldingBrake ? "正在放长绳线 · 松开刹车收线" : "保持按住跳跃 · 等挂点亮绿";
            }

            int index = FindStreetLine(position, 13f);
            if (index < 0) return null;

            if (FindCatchableStreetLine(position) == index) return "挂点已就绪 · 再次按住跳跃挂线";

            string approachGuide = streetLines[index].ApproachGuide;
            return string.IsNullOrEmpty(approachGuide) ? "前方甩线 · 屋檐前起跳，离地后再长按跳跃" : approachGuide;
        }

        private string GantryGuide(Vector2 position)
        {
            if (!HasGantryChallenge || gantryComplete || position.x < gantryEntryRail.bounds.min.x - 8f ||
                position.x > gantryLanding.bounds.max.x || position.y < gantryBridge.bounds.min.y - 3f) return null;

            if (position.x < gantryBridge.bounds.min.x - 3f) return "吊梁接力 · 起跳接上金色滑杆";
            if (position.x >= gantryExitRail.bounds.min.x) return "吊梁接力 · 杆尾轻跳，顺坡回主线";
            if (gantryProgress == GantryProgress.Balance) return "平衡完成 · 松开平衡，从桥尾轻跳上杆";

            return rider.IsManual ? "平衡滑行 · 保持到分数亮起" : "落上吊梁前按住平衡";
        }

        private static string MechanismGuide(RooftopMechanism mechanism, Vector2 position, bool introductory)
        {
            Vector2 point = mechanism.transform.position;
            return mechanism switch
            {
                RooftopCrouchDuct duct when NearGuide(position, point, 12f, duct.Length) =>
                    "低顶管道 · 按住跳跃蹲下，滑出后再松手",
                RooftopBrakeBridge bridge when NearGuide(position, bridge.BrakePadStart, 14f, bridge.BrakePadWidth) =>
                    bridge.IsOpen ? "刹车桥已展开 · 加速跳上桥，再跳到对面" : "刹车桥 · 按住刹车停在橙色感应条上",
                RooftopKineticStrip strip when NearGuide(position, point, 10f, strip.Length) =>
                    strip.RequiresCharge ? "蓄能踏板 · 按住跳跃滑过踏板，再松手起跳" : "滚轮加速带 · 保持加速，滑过滚轮",
                RooftopGrindInterlock interlock when !interlock.IsOpen &&
                    NearGuide(position, interlock.NextContactStart, 13f, 4f, 4f) =>
                    introductory ? "磨杆供电 · 上层磨杆开闸，下层可以直接通过" :
                        "磨杆供电 · 跳上金杆，磨行直到触点亮起",
                RooftopMaintenanceTrolley trolley when
                    NearGuide(position, trolley.Dock, 14f + trolley.PatrolDistance, trolley.PatrolDistance) =>
                    "巡逻车 · 提前蓄力，接近时松手跳过",
                RooftopBreakawayDeck deck when NearGuide(position, deck.DeckEnd, 9f, 0.5f, 3f) =>
                    "裂缝板 · 滑过会塌，在板尾前起跳",
                RooftopSpringPlate spring when NearGuide(position, spring.PlateStart, 14f, 2f, 5f) =>
                    "弹射板 · 起跳对准弹板，落上去自动弹起",
                RooftopLandingSwitch landing when NearGuide(position, landing.PadCenter, 12f, 2f, 5f) =>
                    "落点开关 · 落在踏板右半边，抬起屋顶",
                RooftopUpdraft vent when NearGuide(position, point, 14f, 4f, 12f) =>
                    vent.IsActive ? "上升气流 · 起跳进入气流，借力飞高" : "上升气流 · 等风扇启动再起跳",
                RooftopStuntBeacon beacon => beacon.RouteGuide(position),
                _ => null
            };
        }

        private string RelayGuide(Vector2 position)
        {
            if (!relayEnabled || !NearGuide(position, NextRelayMarker.position, 16f, 1f, 4f)) return null;

            return relay.Charge switch
            {
                2 => "信标已充满 · 滑过信标领取奖励",
                1 => "信标 1/2 · 再完成一种不同的动作",
                _ => "信标 0/2 · 完成两种不同的动作充能"
            };
        }

        private static bool NearGuide(Vector2 board, Vector2 target, float lead, float past, float height = 2.5f)
        {
            Vector2 delta = target - board;
            return delta.x >= -past && delta.x <= lead && Mathf.Abs(delta.y) <= height;
        }
    }
}
