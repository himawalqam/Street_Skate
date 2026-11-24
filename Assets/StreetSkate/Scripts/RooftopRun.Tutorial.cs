using UnityEngine;
using Control = StreetSkate.RooftopSkater.Control;

namespace StreetSkate
{
    public sealed partial class RooftopRun
    {
        private enum Lesson
        {
            None, Ollie, Counterweight, Gate, ChargeTreadle, Duct, BrakeBridge, Grind, Manual,
            StreetLineTakeoff, StreetLineCatch, StreetLineRelease, StampTakeoff, Stamp, Backflip,
            Trolley, Breakaway, Spring, Lift
        }

        private enum Gesture { Hold, Press, Release }

        private readonly struct TutorialPrompt
        {
            internal readonly string Title;
            internal readonly string Instruction;
            internal readonly Control Control;
            internal readonly Gesture Gesture;

            internal TutorialPrompt(string title, string instruction, Control control, Gesture gesture = Gesture.Hold)
            {
                Title = title;
                Instruction = instruction;
                Control = control;
                Gesture = gesture;
            }
        }

        private const string TutorialProgressKey = "StreetSkate.MechanismTutorials.1";
        private const float TutorialHoldSeconds = 0.22f;
        private int seenTutorials;
        private Lesson activeTutorial;
        private TutorialPrompt tutorialPrompt;
        private float tutorialHold;
        private float tutorialPreviousScale;
        private bool tutorialNeedsRelease;
        private Vector2? firstHurdle;

        private void InitializeTutorials()
        {
            seenTutorials = PlayerPrefs.GetInt(TutorialProgressKey, 0);
            if (stageIndex != 0 || spawn.parent == null) return;

            foreach (BoxCollider2D hurdle in spawn.parent.GetComponentsInChildren<BoxCollider2D>())
            {
                if (hurdle.name != "Low yellow hurdle") continue;

                Vector2 floor = new Vector2(hurdle.bounds.min.x, hurdle.bounds.min.y);
                if (!firstHurdle.HasValue || floor.x < firstHurdle.Value.x) firstHurdle = floor;
            }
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

            tutorialPrompt = GetTutorialPrompt(lesson);
            if (!hud.ShowTutorial(tutorialPrompt.Title, tutorialPrompt.Instruction, tutorialPrompt.Control)) return false;

            activeTutorial = lesson;
            tutorialHold = 0f;
            tutorialNeedsRelease = tutorialPrompt.Gesture == Gesture.Press && rider.TutorialControlHeld(tutorialPrompt.Control);
            tutorialPreviousScale = Time.timeScale;
            rider.TutorialInputPaused = true;
            Time.timeScale = 0f;
            return true;
        }

        private void AdvanceTutorial()
        {
            if (!Application.isFocused)
            {
                tutorialHold = 0f;
                return;
            }

            bool held = rider.TutorialControlHeld(tutorialPrompt.Control);
            if (tutorialNeedsRelease)
            {
                if (!held) tutorialNeedsRelease = false;
                hud.SetTutorialProgress(0f);
                return;
            }

            if (tutorialPrompt.Gesture == Gesture.Hold)
                tutorialHold = held ? tutorialHold + Time.unscaledDeltaTime : 0f;

            bool complete = tutorialPrompt.Gesture switch
            {
                Gesture.Hold => tutorialHold >= TutorialHoldSeconds,
                Gesture.Press => held,
                _ => !held
            };
            hud.SetTutorialProgress(tutorialHold / TutorialHoldSeconds);
            if (!complete) return;

            seenTutorials |= 1 << (int)activeTutorial;
            PlayerPrefs.SetInt(TutorialProgressKey, seenTutorials);
            PlayerPrefs.Save();
            EndTutorial();
            rider.ReadControls();
        }

        private void EndTutorial()
        {
            if (activeTutorial == Lesson.None) return;

            activeTutorial = Lesson.None;
            Time.timeScale = tutorialPreviousScale;
            if (rider != null) rider.TutorialInputPaused = false;
            if (hud != null) hud.HideTutorial();
        }

        private bool NeedsTutorial(Lesson lesson) => (seenTutorials & (1 << (int)lesson)) == 0;

        private Lesson FindTutorial(Vector2 board)
        {
            if (ridingStreetLine >= 0 && NeedsTutorial(Lesson.StreetLineRelease) &&
                rider.TutorialControlHeld(Control.Jump) && rider.CanReleaseInto(streetLines[ridingStreetLine]))
                return Lesson.StreetLineRelease;
            if (rider.OnStreetLine || rider.IsGuided) return Lesson.None;

            int lineIndex = FindStreetLine(board, 15f);
            if (lineIndex >= 0)
            {
                RooftopStreetLineCrossing line = streetLines[lineIndex];
                if (NeedsTutorial(Lesson.StreetLineCatch) && rider.CanCatchStreetLine &&
                    rider.HorizontalSpeed >= 2.6f && line.InReach(board) && HasClearStreetLine(line.Pivot))
                    return Lesson.StreetLineCatch;
                if (NeedsTutorial(Lesson.StreetLineTakeoff) && rider.IsOnDeck && Approaching(board, line.Takeoff, 5f, 2f))
                    return Lesson.StreetLineTakeoff;
            }

            if (NeedsTutorial(Lesson.Ollie) && rider.IsOnDeck && firstHurdle.HasValue &&
                Approaching(board, firstHurdle.Value, 4.8f, 1.5f)) return Lesson.Ollie;

            if (NeedsTutorial(Lesson.Manual) && gantryProgress == GantryProgress.Entry &&
                Approaching(board, gantryBridge.bounds.min, 2.3f, -0.6f)) return Lesson.Manual;

            foreach (RooftopMechanism mechanism in routeMechanisms)
            {
                Lesson lesson = MechanismTutorial(mechanism, board);
                if (lesson != Lesson.None) return lesson;
            }

            if (!rider.IsOnDeck) return Lesson.None;

            if (NeedsTutorial(Lesson.Gate))
                foreach (RooftopGate gate in gates)
                    if (gate != null && !gate.CanPass && Approaching(board, gate.transform.position, 10f, 4f)) return Lesson.Gate;

            if (NeedsTutorial(Lesson.Lift))
                foreach (RooftopLift lift in lifts)
                    if (lift != null && Approaching(board, lift.transform.position, 12f, 7f, 4f)) return Lesson.Lift;

            return Lesson.None;
        }

        private Lesson MechanismTutorial(RooftopMechanism mechanism, Vector2 board)
        {
            if (mechanism == null) return Lesson.None;
            if (mechanism is RooftopStampBridge stamp && NeedsTutorial(Lesson.Stamp) && stamp.CanTeachStamp)
                return Lesson.Stamp;
            if (mechanism is RooftopStuntBeacon beacon && NeedsTutorial(Lesson.Backflip) && beacon.CanTeachBackflip &&
                !rider.IsOnDeck && !rider.IsGrinding) return Lesson.Backflip;
            if (!rider.IsOnDeck) return Lesson.None;

            Vector2 point = mechanism.transform.position;
            switch (mechanism)
            {
                case RooftopCounterweightRamp _ when NeedsTutorial(Lesson.Counterweight) && Approaching(board, point, 6f, 3f):
                    return Lesson.Counterweight;
                case RooftopKineticStrip strip when strip.RequiresCharge && NeedsTutorial(Lesson.ChargeTreadle) &&
                    Approaching(board, point, 4f, 1.2f):
                    return Lesson.ChargeTreadle;
                case RooftopCrouchDuct _ when NeedsTutorial(Lesson.Duct) && Approaching(board, point, 4.8f, 1.2f):
                    return Lesson.Duct;
                case RooftopBrakeBridge bridge when NeedsTutorial(Lesson.BrakeBridge) &&
                    Approaching(board, bridge.TutorialPadStart, 2.1f, -1.5f):
                    return Lesson.BrakeBridge;
                case RooftopGrindInterlock interlock when NeedsTutorial(Lesson.Grind) &&
                    Approaching(board, interlock.TutorialFirstRail, 7f, 2f, 3.8f):
                    return Lesson.Grind;
                case RooftopStampBridge stampApproach when NeedsTutorial(Lesson.StampTakeoff) &&
                    Approaching(board, stampApproach.TutorialTakeoff, 5f, 2f):
                    return Lesson.StampTakeoff;
                case RooftopMaintenanceTrolley _ when NeedsTutorial(Lesson.Trolley) && Approaching(board, point, 10f, 5f):
                    return Lesson.Trolley;
                case RooftopBreakawayDeck deck when NeedsTutorial(Lesson.Breakaway) && deck.CanTeachExit &&
                    Approaching(board, deck.TutorialDeckEnd, 3.6f, 0.3f):
                    return Lesson.Breakaway;
                case RooftopSpringPlate spring when NeedsTutorial(Lesson.Spring) &&
                    Approaching(board, spring.TutorialPlate, 14f, 8f, 4f):
                    return Lesson.Spring;
                default:
                    return Lesson.None;
            }
        }

        private static bool Approaching(Vector2 board, Vector2 target, float lead, float latest, float height = 1.7f)
        {
            float distance = target.x - board.x;
            return distance >= latest && distance <= lead && Mathf.Abs(target.y - board.y) <= height;
        }

        private static TutorialPrompt GetTutorialPrompt(Lesson lesson)
        {
            return lesson switch
            {
                Lesson.Ollie => new TutorialPrompt("越过黄栏", "按住跳跃。恢复后，到起跳箭头处松手。", Control.Jump),
                Lesson.Counterweight => new TutorialPrompt("配重坡", "按住跳跃，越过矮箱后落在踏板上。", Control.Jump),
                Lesson.Gate => new TutorialPrompt("节奏闸门", "按住刹车减速，等绿灯亮再通过。", Control.Left),
                Lesson.ChargeTreadle => new TutorialPrompt("蓄能踏板", "保持按住跳跃，压过踏板再松手，借推力收高处金标。", Control.Jump),
                Lesson.Duct => new TutorialPrompt("低顶管道", "按住跳跃压低身体，完全滑出管道后再松手。", Control.Jump),
                Lesson.BrakeBridge => new TutorialPrompt("刹车短桥", "按住刹车，停在黄框里。桥面展开后再加速。", Control.Left),
                Lesson.Grind => new TutorialPrompt("磨杆供电", "按住跳跃蓄力，松手上杆，保持磨行直到触点亮起。", Control.Jump),
                Lesson.Manual => new TutorialPrompt("吊梁平衡", "按住平衡，落上横梁时继续保持。", Control.Manual),
                Lesson.StreetLineTakeoff => new TutorialPrompt("甩线起跳", "按住跳跃。恢复后，在屋檐前松手离地。", Control.Jump),
                Lesson.StreetLineCatch => new TutorialPrompt("挂上街线", "再次按住跳跃，挂上线后继续保持。", Control.Jump, Gesture.Press),
                Lesson.StreetLineRelease => new TutorialPrompt("向接板区飞出", "挂点已亮，松开跳跃。", Control.Jump, Gesture.Release),
                Lesson.StampTakeoff => new TutorialPrompt("街贴铺路", "按住跳跃。恢复后，在脚印前先短跳离地。", Control.Jump),
                Lesson.Stamp => new TutorialPrompt("空中踏印", "现在再按一次跳跃，展开下面的滑道。", Control.Jump, Gesture.Press),
                Lesson.Backflip => new TutorialPrompt("花式信标", "在空中按刹车做后空翻，落在验招线内。", Control.Left, Gesture.Press),
                Lesson.Trolley => new TutorialPrompt("巡逻车", "按住跳跃，接近巡逻车时松手越过。", Control.Jump),
                Lesson.Breakaway => new TutorialPrompt("裂缝板", "按住跳跃，在板尾前松手跳向下一块。", Control.Jump),
                Lesson.Spring => new TutorialPrompt("弹射接力", "按住跳跃，松手后把落点对准第一块弹板。", Control.Jump),
                Lesson.Lift => new TutorialPrompt("升降接板", "按住跳跃，等升降台接近屋沿高度再松手。", Control.Jump),
                _ => default
            };
        }
    }
}
