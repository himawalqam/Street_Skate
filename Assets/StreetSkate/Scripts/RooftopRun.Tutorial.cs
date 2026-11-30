using System;
using UnityEngine;
using Control = StreetSkate.RooftopSkater.Control;

namespace StreetSkate
{
    public sealed partial class RooftopRun
    {
        private enum Lesson { None, StreetLineCatch, Duct, BrakeBridge }

        private const float TutorialHoldSeconds = 0.22f;
        private Lesson pendingTutorial;
        private Lesson activeTutorial;
        private RooftopCrouchDuct tutorialDuct;
        private RooftopBrakeBridge tutorialBridge;
        private float tutorialHold;
        private float tutorialPreviousScale;
        private bool tutorialNeedsRelease;

        private void PrepareFirstPlayTutorial()
        {
            Lesson lesson = stageIndex switch
            {
                0 when streetLines.Length > 0 => Lesson.StreetLineCatch,
                2 => Lesson.Duct,
                10 => Lesson.BrakeBridge,
                _ => Lesson.None
            };
            if (lesson == Lesson.None || campaign == null || !campaign.TryRecordFirstPlay(stageIndex)) return;

            if (lesson == Lesson.Duct)
                tutorialDuct = (RooftopCrouchDuct)Array.Find(routeMechanisms, mechanism => mechanism is RooftopCrouchDuct);
            if (lesson == Lesson.BrakeBridge)
                tutorialBridge = (RooftopBrakeBridge)Array.Find(routeMechanisms, mechanism => mechanism is RooftopBrakeBridge);
            pendingTutorial = lesson;
        }

        private bool UpdateTutorial()
        {
            if (activeTutorial != Lesson.None)
            {
                if (!hud.isActiveAndEnabled)
                {
                    EndTutorial();
                    return false;
                }

                AdvanceTutorial();
                return true;
            }

            if (pendingTutorial == Lesson.None || state != RunState.Riding || hud.MapOpen || Time.timeScale <= 0f ||
                !Application.isFocused || rider.HitBarrier || rider.FlipBailed || rider.LoopFallImpact ||
                !ReachedTutorial()) return false;

            var (title, instruction, control) = pendingTutorial switch
            {
                Lesson.StreetLineCatch => ("空中挂钩", "再次按住跳跃键挂钩。", Control.Jump),
                Lesson.Duct => ("低顶管道", "按住跳跃键蹲下，滑出管道后再松手。", Control.Jump),
                _ => ("刹车桥", "按住刹车停在橙色感应条上。绿灯亮起后加速，跳上桥再跳到对面。", Control.Left)
            };
            if (!hud.ShowTutorial(title, instruction, control)) return false;

            activeTutorial = pendingTutorial;
            pendingTutorial = Lesson.None;
            tutorialHold = 0f;
            tutorialNeedsRelease = activeTutorial == Lesson.StreetLineCatch && rider.TutorialJumpHeld;
            tutorialPreviousScale = Time.timeScale;
            rider.TutorialInputPaused = true;
            Time.timeScale = 0f;
            PauseHazards(true);
            return true;
        }

        private void AdvanceTutorial()
        {
            if (!Application.isFocused)
            {
                tutorialHold = 0f;
                return;
            }

            bool held = activeTutorial == Lesson.BrakeBridge ? rider.TutorialBrakeHeld : rider.TutorialJumpHeld;
            bool complete = HoldTutorialInput(held, Time.unscaledDeltaTime);
            hud.SetTutorialProgress(tutorialHold / TutorialHoldSeconds);
            if (!complete) return;

            Lesson completed = activeTutorial;
            EndTutorial();
            rider.ReadControls(freshJumpPress: completed == Lesson.StreetLineCatch);
        }

        private bool HoldTutorialInput(bool held, float deltaTime)
        {
            if (tutorialNeedsRelease)
            {
                if (!held) tutorialNeedsRelease = false;
                return false;
            }

            tutorialHold = held ? tutorialHold + deltaTime : 0f;
            return tutorialHold >= TutorialHoldSeconds;
        }

        private void EndTutorial()
        {
            if (activeTutorial == Lesson.None) return;

            activeTutorial = Lesson.None;
            Time.timeScale = tutorialPreviousScale;
            if (state == RunState.Riding && !loading && isActiveAndEnabled && !hud.MapOpen) PauseHazards(false);
            if (rider != null) rider.TutorialInputPaused = false;
            if (hud != null) hud.HideTutorial();
        }

        private bool ReachedTutorial()
        {
            if (rider.OnStreetLine || rider.IsGuided) return false;
            if (pendingTutorial == Lesson.BrakeBridge) return tutorialBridge != null && tutorialBridge.IsOnBrakePad;
            if (rider.HorizontalSpeed < 1.5f) return false;

            Vector2 board = rider.TrackPosition;
            if (pendingTutorial == Lesson.StreetLineCatch)
                return rider.IsOllieAirborne && FindCatchableStreetLine(board) == 0;

            if (!rider.IsOnDeck || tutorialDuct == null) return false;
            Vector2 delta = (Vector2)tutorialDuct.transform.position - board;
            return delta.x >= 1.2f && delta.x <= 4.8f && Mathf.Abs(delta.y) <= 1.7f;
        }
    }
}
