using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopRun
    {
        // Keep the existing PlayerPrefs bit positions for the two remaining lessons.
        private enum Lesson { None, Duct = 5, StreetLineCatch = 10 }

        private const string TutorialProgressKey = "StreetSkate.MechanismTutorials.1";
        private const float TutorialHoldSeconds = 0.22f;
        private int seenTutorials;
        private Lesson activeTutorial;
        private float tutorialHold;
        private float tutorialPreviousScale;
        private bool tutorialNeedsRelease;

        private void InitializeTutorials()
        {
            seenTutorials = PlayerPrefs.GetInt(TutorialProgressKey, 0);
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

            if (state != RunState.Riding || hud.MapOpen || Time.timeScale <= 0f || !Application.isFocused ||
                rider.HitBarrier || rider.FlipBailed || rider.LoopFallImpact || rider.HorizontalSpeed < 1.5f) return false;

            Lesson lesson = FindTutorial(rider.TrackPosition);
            if (lesson == Lesson.None) return false;

            bool catching = lesson == Lesson.StreetLineCatch;
            string title = catching ? "空中挂钩" : "低顶管道";
            string instruction = catching
                ? "再次按住跳跃键挂钩。"
                : "按住跳跃键蹲下，滑出管道后再松手。";
            if (!hud.ShowTutorial(title, instruction)) return false;

            activeTutorial = lesson;
            tutorialHold = 0f;
            tutorialNeedsRelease = catching && rider.TutorialJumpHeld;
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

            bool complete = HoldTutorialJump(rider.TutorialJumpHeld, Time.unscaledDeltaTime);
            hud.SetTutorialProgress(tutorialHold / TutorialHoldSeconds);
            if (!complete) return;

            Lesson completed = activeTutorial;
            RememberTutorial(completed);
            EndTutorial();
            rider.ReadControls(freshJumpPress: completed == Lesson.StreetLineCatch);
        }

        private bool HoldTutorialJump(bool held, float deltaTime)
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

        private bool NeedsTutorial(Lesson lesson) => (seenTutorials & (1 << (int)lesson)) == 0;

        private void RememberTutorial(Lesson lesson)
        {
            if (!NeedsTutorial(lesson)) return;

            seenTutorials |= 1 << (int)lesson;
            PlayerPrefs.SetInt(TutorialProgressKey, seenTutorials);
            PlayerPrefs.Save();
        }

        private Lesson FindTutorial(Vector2 board)
        {
            if (rider.OnStreetLine || rider.IsGuided) return Lesson.None;

            if (NeedsTutorial(Lesson.StreetLineCatch) && rider.IsOllieAirborne && FindCatchableStreetLine(board) >= 0)
                return Lesson.StreetLineCatch;

            if (!rider.IsOnDeck || !NeedsTutorial(Lesson.Duct)) return Lesson.None;

            foreach (RooftopMechanism mechanism in routeMechanisms)
            {
                if (mechanism is RooftopCrouchDuct duct && duct != null &&
                    ApproachingDuct(board, duct.transform.position)) return Lesson.Duct;
            }

            return Lesson.None;
        }

        private static bool ApproachingDuct(Vector2 board, Vector2 target)
        {
            float distance = target.x - board.x;
            return distance >= 1.2f && distance <= 4.8f && Mathf.Abs(target.y - board.y) <= 1.7f;
        }
    }
}
