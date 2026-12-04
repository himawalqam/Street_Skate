using UnityEditor;
using UnityEngine;

namespace StreetSkate.Editor
{
    internal sealed partial class CampaignTrackCourse
    {
        private void ScaffoldLine()
        {
            RooftopAct("跨黄栏上脚手架。矮檐短跳，第二层要蓄力才够高。", 24f, 2f);
            Flat(16f);
            FinaleHurdle(0.69f);
            RoofJump(6.2f, 0.9f, 14f, charged: false);
            RaisedScaffold(3.5f, descending: false);
            RoofJump(7.75f, 2.2f, 21.5f);

            RooftopAct("看吊舱的顶沿。第一台升到和屋顶差不多高时起跳，再换到右移的吊舱。", 43f, 5f, checkpoint: true);
            Flat(16f);
            HoistRelay(9.4f, 6.5f, 10.3f, 2.5f, 12f,
                new LiftSpan(9.2f, 3.25f, 4.8f, 0.14f, -0.6f, 0.65f),
                new LiftSpan(8.6f, 4.15f, 5.5f, 0.55f, 1.4f, 2.2f));
            RoofJump(5.55f, 1.65f, 19.45f, charged: false);

            RooftopAct("走高处可沿金杆过跨。走屋面就逐段跨沟，接最后一段上坡。", 38f, 4f, branch: 15f);
            Flat(12f);
            Vector2 firstCatwalk = cursor;
            RoofJump(8.85f, 1.15f, 18.8f);
            RoofJump(6.6f, 0.95f, 13.85f, charged: false);
            Rail("Scaffold upper diagonal", firstCatwalk + new Vector2(-6f, 1.25f),
                firstCatwalk + new Vector2(18f, 2.15f), firstCatwalk.y, applyStageLift: false);
            RaisedScaffold(3.25f, descending: false);
            RoofJump(8.45f, 1.75f, 23.45f);

            RooftopAct("沿三根杆向上换层。短蓄力抓杆，出第三根杆再跨到高屋顶。", 41f, 6f, checkpoint: true);
            QuietFlat(11f);
            RailRelay(3.2f, 9.2f, 14f,
                new RailSpan(5f, 16.4f, 1.05f, 1.35f),
                new RailSpan(23f, 34.2f, 2.25f, 2.8f),
                new RailSpan(41f, 53.2f, 3.35f, 3.8f));
            FinaleHurdle(0.87f);
            RoofJump(7.85f, 2.15f, 25.3f);

            RooftopAct("吊舱一低一高。先短跳落低舱中段，等高舱抬近时换舱。", 48f, 3f);
            RaisedScaffold(3.65f, descending: true);
            HoistRelay(9.6f, 7.15f, 11.5f, 1.3f, 12f,
                new LiftSpan(8.7f, 3.4f, 5.1f, 0.18f, 1.15f, -1f),
                new LiftSpan(9.65f, 4.35f, 5.8f, 0.76f, -1.15f, 1.7f),
                new LiftSpan(8.95f, 4.05f, 5.3f, 0.42f, 1.0f, 0.95f));
            RoofJump(9.2f, -2.15f, 16.4f, charged: false);

            RooftopAct("下坡涨速，过一块裂板后踩稳下坡屋面。短跳越黄栏，再跳回高架。", 38f, -2f, checkpoint: true);
            RaisedScaffold(4.2f, descending: true);
            CrackedRoofs(9.15f, 11f, new CrackedSpan(8f, 10.2f, -0.8f, 0.52f));
            FinaleHurdle(0.89f);
            RoofJump(8.75f, 1.5f, 24.7f);
            RoofJump(7.05f, 0.8f, 16.5f, charged: false);

            RooftopAct("斜吊舱接两根长杆。落回屋面后顺坡推蹬，从抬起的坡口长跳。", 45f, 5f);
            QuietFlat(12f);
            HoistRelay(10.1f, 7.1f, 10.15f, 1.8f, 14f,
                new LiftSpan(9.2f, 4.2f, 4.9f, 0.34f, -1.0f, 1.45f),
                new LiftSpan(9.15f, 4.7f, 5.6f, 0.13f, 1.6f, 2.5f));
            RailRelay(1.35f, 11f, 13f,
                new RailSpan(7.1f, 19.5f, 0.65f, 1.95f),
                new RailSpan(27f, 38.3f, 2.45f, 1.9f));
            ArcLaunch(10f, 2.4f, 12.2f, 2.55f, cursor.x + 38f, 7.8f, releaseLead: 0.6f);

            RooftopAct("终段还有两座高檐。先跳矮差接着补速，第二跳等蓄力灯变绿。", 34f, 3f, checkpoint: true);
            RaisedScaffold(3.2f, descending: false);
            RoofJump(7.45f, 0.9f, 19.05f, charged: false);
            FinaleHurdle(0.92f);
            QuietFlat(6f);
            RoofJump(8.45f, 1.85f, 26.75f);
            RoofJump(10.05f, -2.75f, 17.6f, charged: false);

            RooftopAct("穿过两处带黄栏的外架。矮跨后先落稳，再为更高的屋檐蓄力。", 41f, 2.2f);
            QuietFlat(9f);
            FinaleHurdle(0.82f);
            RoofJump(6.1f, -0.75f, 10.65f, charged: false);
            FinaleHurdle(0.95f);
            RoofJump(9.65f, 1.05f, 13f);

            RooftopAct("顶层脚手架只剩三段窄面。先短跳上架，再借斜台下落，最后落上较高的检修坪。", 52f, 4f);
            QuietFlat(8f);
            RoofJump(5.55f, 1.75f, 14.35f, charged: false);
            RoofJump(11.85f, -2.25f, 17.35f, slope: -1.6f);
            FinaleHurdle(0.9f);
            RoofJump(7.25f, 0.8f, 13.15f, charged: false);
            RoofJump(8.7f, 1.65f, 24.75f);
        }

        private void ShiftChange()
        {
            RooftopAct("裂板踩上就开始计时。先让板落到前半段，橙光闪动时已经该准备下一跳。", 29f, 1f);
            Flat(18f);
            CrackedRoofs(7.85f, 14f,
                new CrackedSpan(7.6f, 8.3f, -0.35f, 0.62f),
                new CrackedSpan(7.8f, 9.1f, 0.6f, 0.58f));
            RoofJump(8.2f, 1.65f, 21.95f);
            FinaleHurdle(0.8f);

            RooftopAct("裂板越跳越高。慢一点落到第一块，第二和第三块用连贯的短跳保持节奏。", 42f, 3f, checkpoint: true);
            QuietFlat(11f);
            CrackedRoofs(9.15f, 16f,
                new CrackedSpan(7.5f, 7.7f, 0.55f, 0.56f),
                new CrackedSpan(7.15f, 8.2f, 0.65f, 0.52f),
                new CrackedSpan(7.3f, 8.65f, 1.1f, 0.49f));
            RoofJump(8.55f, -1.2f, 13.15f, charged: false);
            RoofJump(9.6f, 0.8f, 21.65f);

            RooftopAct("下坡后先翻过巡检车。第二片断面是向下的裂板，落得越靠前余量越大。", 62f, -3f);
            Slope(20f, -4.5f);
            PatrolBay(4.5f, 4.4f, 0.62f, 10f);
            CrackedRoofs(10.95f, 14f,
                new CrackedSpan(8.5f, 9f, -1.15f, 0.55f),
                new CrackedSpan(7.9f, 8.7f, -1.05f, 0.50f),
                new CrackedSpan(8.3f, 10.15f, -0.75f, 0.48f));
            RoofJump(9f, 1.35f, 20.75f);

            RooftopAct("前方第一块裂板撑得更短，经过时准备尽快起跳。", 42f, 2f, checkpoint: true);
            QuietFlat(18f);
            QuietFlat(18f);
            CrackedRoofs(8.4f, 14f,
                new CrackedSpan(7.1f, 8.85f, 0.85f, 0.48f),
                new CrackedSpan(7.6f, 7.9f, -0.9f, 0.46f),
                new CrackedSpan(7.0f, 9.5f, 0.05f, 0.48f));
            FinaleHurdle(0.91f);
            RoofJump(9.2f, -1.5f, 16.75f, charged: false);

            RooftopAct("落在窄台后马上改用长跳，接着踩移动吊舱。等吊舱靠近出口才跳回屋面。", 49f, 3f);
            QuietFlat(10f);
            RoofJump(6.4f, 1.1f, 11.8f, charged: false);
            RoofJump(10.6f, -0.55f, 19.35f);
            HoistRelay(9.6f, 6.2f, 12.4f, 0.7f, 12f,
                new LiftSpan(9f, 3.4f, 4.6f, 0.63f, 1.35f, 0.6f),
                new LiftSpan(8.5f, 4.15f, 5.5f, 0.23f, -1.25f, 1.7f));
            RoofJump(8.85f, 1.35f, 22.35f);

            RooftopAct("四块裂板先下后上。短跳逐块接，最后一块闪橙后马上飞上出料屋面。", 48f, 0f, checkpoint: true);
            QuietFlat(14f);
            CrackedRoofs(9.4f, 14f,
                new CrackedSpan(7.75f, 8.5f, -0.75f, 0.50f),
                new CrackedSpan(7.2f, 8.4f, -0.45f, 0.46f),
                new CrackedSpan(7.15f, 8.95f, 0.65f, 0.44f),
                new CrackedSpan(7.3f, 8.35f, 1.15f, 0.47f));
            RoofJump(6.4f, 1.2f, 14.5f, charged: false);
            RoofJump(9.45f, 0.95f, 23f);
            FinaleHurdle(0.86f);

            RooftopAct("先从上挑坡跳过卷帘屋脊，再落到最后一组裂板。不要在裂板上停。", 57f, 5f);
            QuietFlat(10f);
            ArcLaunch(9.6f, 2.45f, 12f, 2.7f, cursor.x + 37.4f, 8f, releaseLead: 0.55f);
            CrackedRoofs(10.95f, 13f,
                new CrackedSpan(8.25f, 8.45f, -1.4f, 0.47f),
                new CrackedSpan(7.25f, 8.55f, 1.05f, 0.45f),
                new CrackedSpan(7.8f, 10.95f, -1.7f, 0.46f));
            RoofJump(9.6f, 0.95f, 24.9f);

            RooftopAct("第一片长跳，第二片贴地过栏。最后两块裂板之后就是安全屋顶。", 35f, 2f, checkpoint: true);
            QuietFlat(11f);
            RoofJump(8.8f, 1.5f, 21.1f);
            FinaleHurdle(0.94f);
            QuietFlat(4f);
            CrackedRoofs(10.6f, 13f,
                new CrackedSpan(7.8f, 9f, 0.65f, 0.46f),
                new CrackedSpan(7.6f, 10.45f, -1.35f, 0.45f));
            RoofJump(11.8f, -1.8f, 19.65f);
        }

        private void Waterfront()
        {
            RooftopAct("海堤巡检车会掉头。不要在它向你开来时太早跳，等车接近再抬板。", 32f, 1f);
            PatrolBay(4.6f, 4.8f, 0.14f, 9f);
            RoofJump(8.55f, -0.75f, 14.25f, charged: false);
            PatrolBay(5.4f, 4.2f, 0.58f);
            PatrolBay(5.65f, 4.85f, 0.23f, 8f);
            RoofJump(11.95f, -2.2f, 19.65f);

            RooftopAct("坡底不是安全区。第一台迎面来，第二台在高处掉头，连续读两次车头。", 58f, -2.8f, checkpoint: true);
            Slope(16f, -3.1f);
            PatrolBay(6.25f, 4.65f, 0.63f);
            Slope(15f, 2.8f);
            PatrolBay(5.7f, 3.95f, 0.11f, 8f);
            RoofJump(9.5f, 0.75f, 18.3f);
            PatrolBay(4.8f, 5.35f, 0.37f, 6f);

            RooftopAct("屋面变窄。用短跳跨高台，落下后读巡检车，再一次长跳跨排水道。", 33f, 1.8f);
            QuietFlat(9f);
            RoofJump(5.95f, 1.45f, 14.1f, charged: false);
            RoofJump(8.75f, -1.6f, 11.85f, charged: false);
            PatrolBay(5.65f, 4.4f, 0.81f, 9f);
            RoofJump(12.25f, -2.5f, 18.3f);
            PatrolBay(5.85f, 4.25f, 0.46f, 9f);

            RooftopAct("离开巡检车的轨迹再蓄力。先过海堤低槽，再落回和车道同高的平台。", 48f, -4f, checkpoint: true);
            PatrolBay(6.15f, 4.85f, 0.19f, 9f);
            Slope(16f, -5.15f);
            ArcLaunch(8f, 1.75f, 11.45f, 0.75f, cursor.x + 35.25f, 7.1f, releaseLead: 0.62f);
            PatrolBay(6.05f, 4.2f, 0.61f);
            RoofJump(8.55f, 1.5f, 16f);
            Slope(15f, 2.8f);
            PatrolBay(5.3f, 3.95f, 0.36f, 9f);

            RooftopAct("两台车分守碗池两侧。先在碗口看第一台车，下到池底借落差提速度，出碗再看第二台。", 51f, 0.8f);
            PatrolBay(5.8f, 4f, 0.14f, 3.2f);
            // 三台车之间原本是 21.45 m 纯平路面（本关最长的一段无地形滑行）。
            // 改成一段落差碗：池底把速度提起来，出碗正好接第二台车。
            // 长度 7.6 + 6.25 + 7.6 = 21.45 m，端点高度不变。
            Vector2 bayRim = cursor;
            ArcSlope(7.6f, -3.1f);
            Flat(6.25f, track: true);
            ArcSlope(7.6f, 3.1f);
            Plate(bayRim - Vector2.right * 1.4f);
            Plate(cursor);
            FrameTerrain(bayRim.x - 6f, cursor.x + 4f, bayRim.y - 4.3f, bayRim.y + 3.3f, 7.55f, 0.23f);
            PatrolBay(5.9f, 4.25f, 0.78f, 10f);
            RoofJump(9.35f, 1.15f, 23.15f);
            RoofJump(8.35f, -0.9f, 12.85f, charged: false);
            PatrolBay(4.75f, 4.8f, 0.42f, 9f);

            RooftopAct("上坡前先留出一次短跳避车，接着滑落堤面，再长跳去往码头雨棚。", 48f, 3f, checkpoint: true);
            PatrolBay(6f, 4.15f, 0.32f);
            Slope(16f, 4.8f);
            RoofJump(8.4f, 1.7f, 20.05f);
            PatrolBay(5.15f, 3.95f, 0.66f, 7f);
            RoofJump(10.05f, -2.2f, 21.15f, charged: false, slope: -1.35f);
            RoofJump(9.55f, 0.9f, 23.55f);

            RooftopAct("码头两端都有快速巡检车。先越近车，再从缺口落进第二条车道，保持能刹住的速度。", 50f, 1f);
            PatrolBay(6.8f, 4.6f, 0.33f, 8.25f);
            RoofJump(11.85f, -2.1f, 17.95f);
            PatrolBay(6.3f, 3.95f, 0.67f, 4.1f);
            PatrolBay(6.6f, 4.95f, 0.42f, 9f);
            RoofJump(7.9f, -0.6f, 12.9f, charged: false);
            RoofJump(9.45f, 1.1f, 23.9f);

            RooftopAct("两台车分守不同高度的堤岸。跳过末车后，在双箭头开始蓄力跨出海口。", 56f, 2f, checkpoint: true);
            PatrolBay(6.85f, 4.45f, 0.61f, 13f);
            RoofJump(8.75f, -0.85f, 14.6f, charged: false);
            PatrolBay(6.95f, 4.05f, 0.26f, 12f);
            Slope(15f, -3.2f);
            ArcLaunch(9.9f, 2.5f, 11.85f, 2.3f, cursor.x + 37.55f, 7.8f, releaseLead: 0.62f);

            RooftopAct("海堤末级有落差。越过回头车后落向下一级，再跨上出口时别错过最后一道黄栏。", 51f, 0.5f);
            PatrolBay(5.6f, 3.95f, 0.67f, 8f);
            RoofJump(9.2f, -2.2f, 12.95f, charged: false, slope: -0.9f);
            PatrolBay(6.2f, 4.5f, 0.41f, 8f);
            RoofJump(9.2f, 1.3f, 24.6f);
            FinaleHurdle(0.91f);
        }

        private void Breakwater()
        {
            RooftopAct("双标线前按住跳跃压低身位。滑出管道后继续按住，贴着屋檐箭头松手。", 33f, 1f);
            DuctExit(18f, 11.45f, -1.6f, 16.75f);
            DuctExit(10.4f, 9.7f, 0.65f, 18.6f);
            RoofJump(8.75f, -0.9f, 17.2f, charged: false);

            RooftopAct("顺着下坡钻进三段管道。每次落稳后重新按住，下一次跳只在出管后松开。", 58f, -2.4f, checkpoint: true);
            Slope(17f, -3.25f);
            DuctExit(12.65f, 10.65f, -0.4f, 16.5f);
            DuctExit(11.4f, 9.35f, 1.1f, 18.95f);
            DuctExit(9.5f, 11.1f, -1.3f, 16.25f);

            RooftopAct("下层潮槽能贴地通过。要保速可抢上方金杆，汇合后仍要落地钻管。", 48f, -5.6f, branch: 11f);
            QuietFlat(6f);
            Vector2 rim = cursor;
            Bowl(4.15f, 20f, 8f, 20f, exitRaise: 0.7f);
            Rail("Seawall upper bank", rim + new Vector2(5.5f, 1.24f),
                cursor + new Vector2(-3.5f, 1.05f), rim.y - 4f, applyStageLift: false);
            QuietFlat(11f);
            DuctExit(16.4f, 9.65f, 0.95f, 20.8f);
            RoofJump(8.75f, -1.75f, 14.15f, charged: false);

            RooftopAct("出口外沿先落到下坡窄台，起跳准备越下一道堤缝。见到管道前要先落稳。", 55f, -1.4f, checkpoint: true);
            DuctExit(14.8f, 11.9f, -1.8f, 16.2f);
            RoofJump(9.2f, -1.7f, 14.5f, charged: false, slope: -0.85f);
            DuctExit(13f, 10.9f, -0.4f, 21.7f);
            FinaleHurdle(0.91f);

            RooftopAct("通过低顶管道后留出起跳空间，接着越过巡检车和两段堤缝。", 54f, 0f);
            DuctExit(9.8f, 10.1f, 0.4f, 16.7f);
            DuctExit(13.8f, 11.3f, -1.35f, 14.15f, openRoof: true, dip: 14f);
            PatrolBay(5.5f, 4.25f, 0.43f, 8.6f);
            DuctExit(19.5f, 9.95f, 0.8f, 19.25f, openRoof: true, dip: 16f);

            RooftopAct("先下跳，再抬板去往高檐。连续两处短管，稍早落地才有余量重新按住。", 51f, 2.5f, checkpoint: true);
            RoofJump(9.2f, -2.05f, 14.05f, charged: false);
            RoofJump(8.55f, 1.8f, 20.15f);
            DuctExit(9.4f, 10f, 0.8f, 18.7f);
            DuctExit(10.2f, 9.5f, 1.25f, 21.55f);
            RoofJump(11.95f, -2.65f, 15.35f);

            RooftopAct("先跨过开阔堤缝，再连续短跳过裂板。回到屋面后压低穿过长管。", 44f, 0.5f);
            DuctExit(17.2f, 10f, 0.65f, 22.6f, openRoof: true, dip: 15f);
            CrackedRoofs(9.1f, 11f,
                new CrackedSpan(8.45f, 8.7f, -0.45f, 0.51f),
                new CrackedSpan(7.7f, 10.4f, -1.05f, 0.49f));
            DuctExit(21.9f, 9.3f, 1.3f, 22.95f);

            RooftopAct("末段双管各接一次长跳。潮槽会加速，下坡后补一次短跳，落稳再进第二条管。", 48f, -2.2f, checkpoint: true);
            Slope(19f, -4.1f);
            DuctExit(18.1f, 11.65f, -1.15f, 18.9f, dip: 15f);
            RoofJump(8.55f, -1.3f, 15.05f, charged: false);
            DuctExit(21f, 10.1f, 0.75f, 21.75f, dip: 16f);
            RoofJump(9.4f, 1.05f, 24.2f);

            RooftopAct("沿最后三层海堤上升。逐段落在长屋面，在末端断口前把蓄力条拉到绿区。", 36f, 3f);
            QuietFlat(8.5f);
            RoofJump(9f, 1.25f, 17.6f);
            RoofJump(8.55f, 1.65f, 20.35f);
            DuctExit(12.1f, 10.1f, 0.8f, 21.3f);
        }

        private void ContainerRoofs()
        {
            RooftopAct("在橙色感应条上刹停，等绿灯。松开刹车后立刻推蹬，跳上桥再跳离。", 38f, 1f);
            SwitchBridge(9.6f, 16.8f, 10.8f, 5.65f, 15f);
            RoofJump(6.4f, 1.34f, 15.35f, charged: false);
            Slope(16f, 3.1f);
            RoofJump(11.55f, -1.75f, 21.2f);

            RooftopAct("第二座桥落在短屋面。先短跳出卸货坪，再循标线刹停触发第三座桥。", 46f, 1f, checkpoint: true);
            SwitchBridge(10.25f, 17.2f, 11.2f, 5.4f, 10.5f);
            RoofJump(7.05f, 0.8f, 16.2f, charged: false);
            SwitchBridge(10.4f, 17f, 11.2f, 5.28f, 14f);

            RooftopAct("货柜层高交错。上层要长跳，顺坡下切可吃到金牌，最后才进入第四座桥。", 49f, 4f, branch: 11f);
            Slope(17.2f, 4.9f);
            RoofJump(8.3f, 2.1f, 23.7f);
            RoofJump(10.05f, -3.35f, 18.5f, charged: false, slope: -2.3f);
            SwitchBridge(10.95f, 17.5f, 11.2f, 5.32f, 13f);
            RoofJump(8.9f, 1.45f, 21.7f);

            RooftopAct("过第一桥之后不要继续冲。三条短檐后紧接新开关，提前收速度并在橙条上刹停。", 54f, 0.5f, checkpoint: true);
            SwitchBridge(10.6f, 18f, 11.2f, 5.16f, 12f);
            RoofJump(6.6f, 1.2f, 14.8f, charged: false);
            RoofJump(9.4f, -2.4f, 15.75f, charged: false);
            RoofJump(6.8f, 0.85f, 12.9f, charged: false);
            SwitchBridge(10.7f, 17.8f, 11.2f, 5.09f, 15f);

            RooftopAct("落到货柜吊舱偏前的位置。离开吊舱先过黄栏，再刹停开启坡下的桥。", 49f, 3f);
            QuietFlat(12f);
            HoistRelay(9.25f, 6.6f, 10.6f, 0.65f, 12f,
                new LiftSpan(8.7f, 3.3f, 4.7f, 0.14f, 1.1f, 1.2f),
                new LiftSpan(9.2f, 4.1f, 5.2f, 0.66f, -1.15f, -0.4f));
            FinaleHurdle(0.94f);
            Slope(16f, -3.4f);
            SwitchBridge(10.95f, 18.35f, 11.2f, 5.05f, 13.75f);

            RooftopAct("两座限时桥是独立回路。每次都要刹停看绿灯，就位后再连续起跳。", 58f, 0f, checkpoint: true);
            SwitchBridge(10.95f, 18.2f, 11.2f, 5.03f, 10.2f);
            RoofJump(8.35f, -0.65f, 16.65f, charged: false);
            SwitchBridge(10.95f, 18.8f, 11.2f, 5.08f, 15f);
            RoofJump(9.35f, 1.25f, 25.6f);

            RooftopAct("货物通道的巡检车会往返。越车后读双标线，刹住才能抢过最宽的桥。", 51f, 1.2f);
            PatrolBay(6.1f, 4.3f, 0.66f, 8f);
            RoofJump(11.55f, -1.8f, 18.4f);
            SwitchBridge(10.95f, 19.1f, 11.2f, 5.15f, 13f);
            RoofJump(6.2f, 1.6f, 17.55f, charged: false);
            RoofJump(8.95f, 1.5f, 24.75f);

            RooftopAct("顶层最后两座桥。跳离桥面时别回头，下坡后按双标线重新刹停。", 54f, 2f, checkpoint: true);
            SwitchBridge(10.95f, 18.8f, 11.2f, 5.03f, 13.8f);
            Slope(18f, -4.55f);
            RoofJump(8.75f, -0.95f, 16.25f, charged: false);
            SwitchBridge(10.95f, 19.2f, 11.2f, 5.14f, 15.75f);

            RooftopAct("进卸货塔前还有高低两跳。先跳上高屋面蓄速，再瞄准最远的落点。", 41f, 3f);
            RoofJump(8.45f, 1.8f, 20.05f);
            RoofJump(9f, -1.4f, 14.35f, charged: false);
            ArcLaunch(10f, 2.15f, 12.1f, 1.9f, cursor.x + 37.9f, 8.1f, releaseLead: 0.55f);
        }

        private void HarborCircuit()
        {
            RooftopAct("踩着坡口箭头跳进青色气流。风会把滑板向前上方推，远处斜屋面接落地。", 34f, 6f);
            QuietFlat(20f);
            VentRoof(32f, 0.85f, 21f);
            RoofJump(6.2f, 1.25f, 14.05f, charged: false);
            VentRoof(36.3f, -2.25f, 20f);

            RooftopAct("两口风井都持续送风。对准青色箭头，从矮屋顶边缘起跳。", 48f, 4f, checkpoint: true);
            Slope(18f, -3f);
            VentRoof(38f, 1.2f, 16.8f);
            RoofJump(8.55f, -0.95f, 17.4f, charged: false);
            VentRoof(39.4f, 1.3f, 20f);

            RooftopAct("越过堤墙先稳住板，从低一层送风口跳向高处。过栏后就是第二道风口。", 50f, 7f);
            ArcLaunch(9.4f, 2.1f, 12f, 1.9f, cursor.x + 37.2f, 8f);
            VentRoof(37.6f, 2.75f, 20f);
            FinaleHurdle(0.92f);
            QuietFlat(8f);
            VentRoof(39.1f, -1.8f, 16.25f);

            RooftopAct("低位恢复线下沉最快。上层检修杆可以保住速度，两条线汇合后进下一口风井。", 45f, -4f,
                checkpoint: true, branch: 6f);
            QuietFlat(9f);
            Vector2 rim = cursor;
            Bowl(4.9f, 22f, 6f, 23f, exitRaise: 0.65f);
            Rail("Harbor exhaust service line", rim + new Vector2(7f, 1.65f),
                cursor + new Vector2(-4f, 1.74f), rim.y - 4f, applyStageLift: false);
            QuietFlat(15f);
            VentRoof(42.15f, 0.8f, 17f);
            RoofJump(9f, -1.4f, 17.45f, charged: false);

            RooftopAct("连续三口风井接高低屋顶。每次落稳后重新蓄速，从下一段屋顶边缘起跳。", 59f, 7f);
            QuietFlat(13f);
            // 这三口风的落地区包含 x=1125.7 的挂钩跨楼插入点，必须保持平屋面，
            // 否则街道插入找不到落脚面（Stage 12 has no flat rooftop）。因此不改地形，
            // 只把周期与抬升错开，避免三口风读起来完全一样。
            VentRoof(39.8f, 2.15f, 16f, period: 4.6f, active: 2.35f);
            VentRoof(40.6f, -2f, 17.2f, period: 5.3f, active: 2.7f);
            VentRoof(41.25f, 1.35f, 18.2f, period: 4.1f, active: 2.2f);

            RooftopAct("下堤后警示线后是低管，出管松手跨短沟。再从青色风口飞上长斜台。", 56f, -3f, checkpoint: true);
            Slope(24f, -5.7f);
            DuctExit(16f, 10.8f, -0.75f, 16.05f);
            VentRoof(43.1f, 2.85f, 19.2f);
            RoofJump(11.75f, -2.15f, 18.7f);
            VentRoof(40.4f, 1.25f, 17f);

            RooftopAct("两道送风口之间隔着一段短屋面。落稳后控制速度，从屋顶边缘再起跳。", 47f, 8f);
            QuietFlat(13f);
            VentRoof(43.7f, 0.65f, 14.2f);
            // 这一段的落地区要承接 x=1125.7 的挂钩跨楼插入，不能改成地形，
            // 否则街道插入点找不到平屋面（Stage 12 has no flat rooftop）。
            VentRoof(42.9f, -0.7f, 16.6f);
            RoofJump(6.8f, 0.8f, 14.5f, charged: false);
            VentRoof(43.3f, -1.4f, 17.4f);

            RooftopAct("顺堤下滑进入外港风塔。先飞到近岸补速，再借下一口风越过港池。", 64f, 6f, checkpoint: true);
            Slope(23f, -3.5f);
            VentRoof(44.15f, 1.65f, 19.5f);
            RoofJump(9.55f, 0.85f, 23.2f);
            VentRoof(45f, 1.55f, 24f);

            RooftopAct("最后一口风会把你送上港灯平台。离开风井后还有一矮一高两处断口。", 53f, 7f);
            QuietFlat(8.5f);
            VentRoof(41.9f, 1.85f, 18.45f);
            RoofJump(8.35f, -1.05f, 13.05f, charged: false);
            RoofJump(8.9f, 1.6f, 24.85f);
        }

        private void AmberLine()
        {
            RooftopAct("黄灯是磨杆感应点，按顺序踩亮。第一根不要飞过去，落在前半段。", 29f, 2f);
            QuietFlat(17f);
            PoweredRelay(0.9f, 8.8f, 0.22f,
                new RailSpan(5.4f, 19f, 1.25f, 1.15f),
                new RailSpan(25.6f, 38.05f, 1.4f, 1.65f));
            RoofJump(10.55f, -0.75f, 18.9f);
            QuietFlat(12f);
            PoweredRelay(1.6f, 9.5f, 0.24f,
                new RailSpan(6.1f, 19.05f, 0.9f, 0.55f),
                new RailSpan(26.1f, 37.5f, 1.05f, 1.9f));

            RooftopAct("这组三杆先下再上。灯变绿才离杆，第二杆较低，轻点起跳。", 46f, 4f, checkpoint: true);
            QuietFlat(14f);
            PoweredRelay(0.9f, 10.75f, 0.25f,
                new RailSpan(5.9f, 17.7f, 1.05f, 1.72f),
                new RailSpan(25f, 36.9f, 0.45f, 0.35f),
                new RailSpan(44.65f, 57.2f, 1.35f, 2.2f));
            RoofJump(9f, 1.3f, 21.25f);
            RoofJump(9.2f, -2.2f, 17.85f, charged: false);

            RooftopAct("下坡后先用低档起跳，四根短杆要逐根点亮。最后一根往下切，别早离杆。", 63f, 2.7f);
            Slope(21f, -4.2f);
            QuietFlat(10f);
            PoweredRelay(-1.15f, 10.6f, 0.26f,
                new RailSpan(6.4f, 18.8f, 0.9f, 1.42f),
                new RailSpan(26.1f, 38.6f, 1.75f, 1.55f),
                new RailSpan(45.9f, 57.3f, 2.2f, 1.65f),
                new RailSpan(65.3f, 78.4f, 0.7f, 0.08f));
            FinaleHurdle(0.92f);
            RoofJump(8.95f, 1.4f, 20.35f);

            RooftopAct("两次独立供电，灯组各管一道门。先从下切杆跳去短屋顶，再进上升的双杆。", 54f, 3.2f,
                checkpoint: true);
            QuietFlat(13f);
            PoweredRelay(-1.75f, 10.7f, 0.27f,
                new RailSpan(6f, 19.45f, 1.4f, 0.82f),
                new RailSpan(27.55f, 41.6f, 1.15f, 0.05f));
            RoofJump(9.1f, 1.35f, 22.85f);
            PoweredRelay(1.5f, 10.55f, 0.28f,
                new RailSpan(6.95f, 20.15f, 1.1f, 1.75f),
                new RailSpan(27.9f, 40.6f, 2.05f, 2.7f));

            RooftopAct("高架中转有一块弹板。落回屋顶要收速度，留出时间磨亮下一组接点。", 49f, 8f);
            QuietFlat(16f);
            SpringRelay(8.8f, 19f, new SpringSpan(7.1f, 30.5f, 0.6f, 19.3f, 25.2f));
            QuietFlat(12.6f);
            PoweredRelay(0.7f, 11.4f, 0.29f,
                new RailSpan(6.75f, 20.25f, 1.55f, 1.1f),
                new RailSpan(28.1f, 41.95f, 0.65f, 0.15f),
                new RailSpan(50f, 63.3f, 1.05f, 1.42f));

            RooftopAct("从坡底进窄架。第一根杆的坡度小，带着速度落上第二根；见绿灯再跳到第三根。", 60f, 4f,
                checkpoint: true);
            Slope(17.25f, -3.1f);
            QuietFlat(12.4f);
            PoweredRelay(1.5f, 10.8f, 0.30f,
                new RailSpan(7.1f, 20.65f, 0.85f, 1.05f),
                new RailSpan(28.5f, 41.4f, 1.5f, 2.05f),
                new RailSpan(48.9f, 62.7f, 2.15f, 2.8f));
            RoofJump(8.35f, -0.85f, 14.8f, charged: false);
            RoofJump(9.15f, 1.4f, 24.3f);

            RooftopAct("低矮黄栏后接长杆，下切接逆坡。最后这道门的灯要全部变绿。", 50f, 2.8f);
            QuietFlat(8f);
            FinaleHurdle(0.94f);
            QuietFlat(10f);
            PoweredRelay(1.08f, 11.2f, 0.31f,
                new RailSpan(6.45f, 20.9f, 1.4f, 0.65f),
                new RailSpan(28.6f, 42.3f, 0.55f, 0.85f),
                new RailSpan(50.3f, 64.85f, 1.65f, 2.3f));
            RoofJump(11.6f, -1.65f, 26.2f);

            RooftopAct("终端是四联供电杆。最后两根间隙最大，先落稳等灯亮，再靠近杆末起跳。", 64f, 4f, checkpoint: true);
            QuietFlat(17f);
            PoweredRelay(1.65f, 12f, 0.32f,
                new RailSpan(6.8f, 20.55f, 0.8f, 1.15f),
                new RailSpan(28.6f, 42.65f, 1.85f, 2.35f),
                new RailSpan(51.2f, 65.85f, 1.7f, 2.55f),
                new RailSpan(74.95f, 88.7f, 2.8f, 3.15f));
            RoofJump(11.2f, -1.1f, 20.3f);
            RoofJump(8.95f, 1.6f, 26.25f);
        }

        private void SunsetRelay()
        {
            RooftopAct("瞄准有弹簧的第一块板。落到板上会自动发射，不用再按跳跃。", 43f, 6f);
            QuietFlat(18f);
            SpringRelay(9.2f, 18f, new SpringSpan(7.4f, 29.4f, 0.95f, 18.9f, 24.75f));
            RoofJump(6.2f, 1.35f, 18.25f, charged: false);
            SpringRelay(10.3f, 17f, new SpringSpan(6.65f, 31.25f, -0.7f, 19.55f, 25.8f));

            RooftopAct("这次弹板接弹板。第一块把你抛向下一块，第二块送往低层，落回屋面后收速。", 60f, 8f,
                checkpoint: true);
            QuietFlat(13.25f);
            SpringRelay(9.8f, 19f,
                new SpringSpan(7.4f, 29.5f, 0.65f, 18.95f, 23.9f),
                new SpringSpan(6.75f, 33.55f, 1.4f, 20.3f, 25.35f));
            RoofJump(9.05f, 1.35f, 22.4f);
            FinaleHurdle(0.91f);

            RooftopAct("屋面向下，弹板向上。控制接近速度，把短跳落到弹板前沿，高抛后越过仓房。", 61f, 8f);
            Slope(18.5f, -3.8f);
            QuietFlat(9f);
            SpringRelay(11f, 17f, new SpringSpan(6.5f, 31.85f, -2.35f, 19.75f, 26.5f));
            RoofJump(8.55f, -1.35f, 13.65f, charged: false);
            SpringRelay(10.8f, 16.8f,
                new SpringSpan(6.75f, 31.5f, -1.25f, 19.6f, 25f),
                new SpringSpan(7.1f, 35.45f, 2.1f, 20.9f, 25.5f));

            RooftopAct("三连弹板，高、低、再高。落板就会连跳，回到普通屋面才重新按跳跃。", 75f, 9.5f,
                checkpoint: true);
            QuietFlat(15.2f);
            SpringRelay(10.75f, 18f,
                new SpringSpan(7.6f, 28.2f, -1.45f, 18.5f, 24.9f),
                new SpringSpan(7.6f, 33.0f, 2.1f, 20.1f, 24f),
                new SpringSpan(6.9f, 34.8f, -0.8f, 20.7f, 26.6f));
            RoofJump(11.85f, -1.8f, 23.25f);

            RooftopAct("先用暖风越沟，再落到两块弹板间的低屋面。落稳收一点速，再跳向第二组。", 54f, 9f);
            QuietFlat(11.7f);
            VentRoof(38.5f, 1.45f, 19.25f, period: 4.9f, active: 2.35f);
            SpringRelay(11.2f, 15.6f, new SpringSpan(6.7f, 33.4f, -1.3f, 20.25f, 26.5f));
            RoofJump(7.25f, 0.65f, 14.75f, charged: false);
            SpringRelay(10.15f, 21f, new SpringSpan(6.5f, 36.75f, 1.75f, 21.35f, 25.7f));

            RooftopAct("弹板落地后马上进低棚。收住速度，落稳就按住跳跃，等看见出管箭头才松手。", 51f, 5f,
                checkpoint: true);
            QuietFlat(15f);
            SpringRelay(11.2f, 14.3f, new SpringSpan(6.6f, 36.7f, 2.5f, 21.35f, 25.4f));
            DuctExit(15.6f, 9.35f, 1.35f, 23.55f);
            SpringRelay(10.95f, 18f,
                new SpringSpan(7.2f, 31.75f, -0.85f, 19.7f, 25.05f),
                new SpringSpan(7.2f, 36.75f, 1.3f, 21.35f, 26.2f));

            RooftopAct("高檐短跳接跨沟，再到两块错层弹板。越过第二块后瞄准远端斜坡。", 62f, 8f);
            Slope(17.6f, 4.15f);
            RoofJump(6.8f, 1.35f, 16.65f, charged: false);
            RoofJump(12.25f, -2.45f, 21.25f);
            SpringRelay(11.2f, 19f,
                new SpringSpan(7.2f, 32.25f, -1.35f, 19.85f, 25.6f),
                new SpringSpan(7.4f, 39.4f, 1.9f, 22.2f, 26.45f));

            RooftopAct("短跳过窄檐，利用两块抛板逐层拉高。最后一块弹簧下面是空的，落偏会直接掉下去。", 68f, 10f);
            QuietFlat(11f);
            RoofJump(7.25f, 0.8f, 14.7f, charged: false);
            SpringRelay(11.2f, 18f,
                new SpringSpan(7.15f, 32.25f, -1.55f, 19.85f, 25.7f),
                new SpringSpan(7.65f, 39.7f, 0.8f, 22.3f, 26.95f));
            RoofJump(9.1f, 1.35f, 24.4f);

            RooftopAct("最后三块弹板越来越远。把进场跳落在第一块正中，保持板面平稳等最后一次大抛。", 76f, 10.5f,
                checkpoint: true);
            QuietFlat(17.5f);
            SpringRelay(11.2f, 22.4f,
                new SpringSpan(7.4f, 32.65f, 0.75f, 20f, 24.55f),
                new SpringSpan(7.5f, 35.6f, -1.15f, 20.95f, 26.25f),
                new SpringSpan(7.6f, 42f, 2.5f, 23.1f, 26.45f));
            ArcLaunch(10.45f, 2.6f, 11.9f, 2.2f, cursor.x + 38.15f, 8.2f, releaseLead: 0.55f);
        }

        private void LongShadows()
        {
            RooftopAct("验招灯要识别完整后空翻。最后箭头松手起跳，腾空后点一次刹车，保持板面落在对街。", 42f, 5f);
            TrickLanding(24.6f, 10.8f, 2.55f, 13.15f, 1.75f, 3.6f, 9.5f);
            RoofJump(6.8f, 1.15f, 17.55f, charged: false);
            RoofJump(8.65f, 1.7f, 24.45f);
            FinaleHurdle(0.9f);

            RooftopAct("短栏后从高檐下切。再向上挑坡蓄力，进入第二个验招落区前完成后空翻。", 62f, 3f,
                checkpoint: true);
            Slope(21f, -4.2f);
            RoofJump(9f, -1.95f, 15.4f, charged: false);
            TrickLanding(17.35f, 10.6f, 2.6f, 13.55f, 2.2f, 3.1f, 8.3f);
            RoofJump(9f, 1.35f, 21.65f);
            DuctExit(11.5f, 11.45f, -1.2f, 19.6f);

            RooftopAct("先磨过双杆，再到高坡验招。下落时对准双标线之前的短屋顶。", 57f, 6f);
            QuietFlat(14f);
            RailRelay(1.15f, 9.7f, 14f,
                new RailSpan(6.35f, 19.75f, 0.9f, 1.45f),
                new RailSpan(27.5f, 40.65f, 1.3f, 2.1f));
            TrickLanding(15.75f, 10.7f, 2.55f, 13.5f, 1.65f, 2.85f, 7.85f);
            RoofJump(11.6f, -1.4f, 22.45f);

            RooftopAct("连过两个验招台。第一跳低落，第二跳落差更小，空中只点一下刹车。", 58f, 7f, checkpoint: true);
            TrickLanding(19.9f, 9.4f, 2.5f, 13.8f, 3.2f, 2.95f, 8.75f);
            TrickLanding(20.25f, 11.2f, 2.8f, 13.25f, 1.3f, 2.75f, 7.35f);
            RoofJump(6.4f, 1.35f, 17.3f, charged: false);
            RoofJump(11.5f, -1.4f, 21.1f);

            RooftopAct("先用弹板越过送货道。落稳再蓄力，接着在裂板上连两跳，验招坡在最后。", 69f, 8f);
            QuietFlat(15f);
            SpringRelay(10.9f, 19.5f, new SpringSpan(7.1f, 35.7f, 1.3f, 21f, 25.95f));
            CrackedRoofs(10.6f, 13.4f,
                new CrackedSpan(7.55f, 9f, 0.5f, 0.47f),
                new CrackedSpan(7.65f, 10.45f, -1.15f, 0.45f));
            TrickLanding(17.15f, 10.55f, 2.75f, 13.9f, 2.5f, 2.65f, 6.9f);

            RooftopAct("顺下坡跳进送风口，回到屋面收速。验招坡口只有最后两米认起跳。", 69f, 6f, checkpoint: true);
            Slope(22f, -4f);
            VentRoof(42f, 2f, 18.6f, period: 4.8f, active: 2.15f);
            RoofJump(11.2f, -1.2f, 19.45f);
            TrickLanding(19.05f, 10.85f, 2.75f, 13.8f, 2.15f, 2.35f, 6.8f);
            FinaleHurdle(0.96f);

            RooftopAct("这里先短后长，落在第一个验招区后别跳过双标线。过线才准备第二次翻。", 64f, 7f);
            QuietFlat(8f);
            RoofJump(6.8f, 1.3f, 16.85f, charged: false);
            TrickLanding(18.1f, 9.85f, 2.45f, 14.1f, 2.8f, 2.35f, 7.6f);
            TrickLanding(22.25f, 10.85f, 2.8f, 13.85f, 2.2f, 2.2f, 6.4f);
            RoofJump(11.4f, -1.4f, 19.95f);

            RooftopAct("进塔前先连续换吊舱。落地后再稳定推蹬，下一根验招箭头贴在坡口末端。", 57f, 7.5f,
                checkpoint: true);
            QuietFlat(14.3f);
            HoistRelay(10.1f, 7f, 11.35f, 1.7f, 13.7f,
                new LiftSpan(9.3f, 3.65f, 5.1f, 0.48f, 1.1f, 0.6f),
                new LiftSpan(8.85f, 4.5f, 5.7f, 0.2f, -1.45f, 1.45f));
            TrickLanding(19.65f, 10.4f, 2.65f, 13.85f, 1.85f, 2.2f, 6.5f);
            RoofJump(8.8f, 1.65f, 26.9f);

            RooftopAct("两条屋檐依次抬高。第一跳摆正板面再落地，第二条才开放后空翻判定。", 56f, 5f);
            RoofJump(6.6f, 1.25f, 15.05f, charged: false);
            RoofJump(8.65f, 1.65f, 22.4f);
            TrickLanding(19.95f, 10.5f, 2.8f, 13.9f, 2.45f, 2.2f, 6.45f);
            RoofJump(11.25f, -1.2f, 20.95f);

            RooftopAct("最后一个验招台控制发射坡。后空翻落稳亮绿，沿箭头持续推蹬飞到终点。", 67f, 9f, checkpoint: true);
            RoofJump(7.45f, 0.8f, 18.25f, charged: false);
            RooftopStuntBeacon beacon = TrickLanding(22.4f, 11.25f, 2.9f, 14.1f, 2.35f, 2.1f, 6.2f);
            QuietFlat(12.4f);
            AssistedCrossing(17.85f, 8.3f, 60.5f, 8.85f, cursor.x + 96.7f, 28.55f,
                releaseInset: 0.85f, cameraTop: 14.2f, stuntBeacon: beacon);
        }

        private void RooftopAct(string cue, float focusX, float focusY, bool checkpoint = false, float branch = -1f)
        {
            Segment(cue, true, new Vector2(focusX, focusY), branch, checkpoint: false);
            if (checkpoint) AddCheckpoint(cursor);
        }

        private void RoofJump(float gap, float rise, float runway, bool charged = true, float slope = 0f,
            bool readyCharged = false)
        {
            Vector2 lip = cursor;
            Vector2 landing = lip + new Vector2(gap, rise);
            if (gap >= 13f || rise > 1.25f)
            {
                FrameTerrain(lip.x - 8f, landing.x + 6f, Mathf.Min(lip.y, landing.y) - 1f,
                    Mathf.Max(lip.y, landing.y) + 5.6f, 7.4f, 0.25f);
            }

            GapTo(landing, runway, exitRise: slope, slopedLanding: true, tagHeight: charged ? 2.2f : 0.85f,
                deckName: "Rideable deck - Rooftop transfer");
        }

        private void RaisedScaffold(float rise, bool descending)
        {
            Vector2 start = cursor;
            float change = descending ? -rise : rise;
            Slope(16f, change);
            Vector2 end = cursor;
            Color32 galvanizedSteel = new Color32(120, 158, 171, 255);
            UpperDeck("Scaffold catwalk", start + new Vector2(2f, 1.35f), end + new Vector2(5f, 1.64f),
                galvanizedSteel);
            Flat(7f);
        }

        private void HoistRelay(float entryGap, float between, float exitGap, float rise, float runway, params LiftSpan[] spans)
        {
            float length = entryGap + exitGap + (spans.Length - 1) * between;
            foreach (LiftSpan span in spans)
            {
                length += span.Width;
            }

            SuspendedLiftCrossing(entryGap, between, exitGap, cursor.x + length + runway, rise, spans);
        }

        private void RailRelay(float rise, float exitGap, float runway, params RailSpan[] spans)
        {
            float length = spans[spans.Length - 1].End.x + exitGap;
            RailCrossing(rise, length, cursor.x + length + runway, spans);
        }

        private void PoweredRelay(float rise, float exitGap, float contact, params RailSpan[] spans)
        {
            int firstContact = TransferRails.Count;
            RailRelay(rise, exitGap, 9f, spans);
            GrindInterlock(cursor, contact, firstContact);
            QuietFlat(14f);
        }

        private void PatrolBay(float travel, float period, float phase, float runout = 5f)
        {
            QuietFlat(travel + 6f);
            MaintenanceTrolley(cursor, travel, period, phase);
            QuietFlat(travel + runout);
        }

        // 通道出口必须留出起跳跑道：旧值 1.55m 会让玩家刚出低空通道就撞上必须起跳的断口。
        private const float DuctExitRunway = 9.5f;

        /// <summary>
        /// 低顶通道 → 出管跑道 → 起跳。
        /// `dip` &gt; 0 时，在出管跑道上挖一个落差碗（长度与端点高度都不变），
        /// 用于把「一条长管 + 一段超长平跑道」改成有地形的段落。
        /// </summary>
        private void DuctExit(float length, float gap, float rise, float runway, bool openRoof = false, float dip = 0f)
        {
            AddFlat(9f);
            if (!openRoof) CrouchDuct(cursor, length);
            float body = length + DuctExitRunway;
            if (dip >= 12f && dip < body - 5f)
            {
                AddFlat(body - dip);
                BuildRangeBowl(dip);
            }
            else
            {
                AddFlat(body);
            }

            RoofJump(gap, rise, runway);
        }

        private void SwitchBridge(float entryGap, float bridge, float exitGap, float window, float runout)
        {
            QuietFlat(22f);
            BrakeBridgeCrossing(cursor.x + entryGap + bridge + exitGap + runout, entryGap, bridge, exitGap, window);
        }

        private void VentRoof(float gap, float rise, float runway, float period = 0f, float active = 2.55f)
        {
            float end = cursor.x + gap + runway;
            if (stageIndex == 11)
            {
                // Keep the harbor route length and give the landing deck more of the flight corridor.
                gap = Mathf.Min(37f, gap);
                rise = Mathf.Min(1.15f, rise);
            }
            WindCrossing(end, gap, -rise, period, active);
        }

        private void SpringRelay(float entryGap, float runout, params SpringSpan[] spans)
        {
            float length = entryGap;
            foreach (SpringSpan span in spans)
            {
                length += span.Width + span.Exit.x;
            }

            SpringCrossing(cursor.x + length + runout, entryGap, spans);
        }

        private RooftopStuntBeacon TrickLanding(float approach, float ramp, float rampRise, float gap, float drop,
            float takeoffWidth, float scoringWidth)
        {
            QuietFlat(approach);
            Vector2 rampStart = cursor;
            Vector2 lip = rampStart + new Vector2(ramp, rampRise);
            float landingX = lip.x + gap;
            const float landingInset = 0.15f;
            float endMarker = landingX + scoringWidth + 4.5f;
            ArcLaunch(ramp, rampRise, gap, drop, endMarker + 3.5f, 7.9f,
                "Rideable deck - Stunt landing", releaseLead: 0.65f);
            Plate(new Vector2(landingX + 0.35f, cursor.y));
            Plate(new Vector2(landingX + scoringWidth, cursor.y));
            return StuntBeacon(rampStart + Vector2.right * 1.8f,
                new Vector2(lip.x - takeoffWidth, lip.x + 0.75f),
                new Vector2(landingX - landingInset, landingX + scoringWidth), endMarker);
        }

        private int suspendedLiftCount;

        private readonly struct LiftSpan
        {
            public readonly float Width;
            public readonly float Travel;
            public readonly float Period;
            public readonly float Phase;
            public readonly float HorizontalTravel;
            public readonly float HeightOffset;

            public LiftSpan(float width, float travel, float period, float phase, float horizontalTravel, float heightOffset)
            {
                Width = width;
                Travel = travel;
                Period = period;
                Phase = phase;
                HorizontalTravel = horizontalTravel;
                HeightOffset = heightOffset;
            }
        }

        private void SuspendedLiftCrossing(float firstGap, float innerGap, float lastGap, float exitX, float landingRise,
            params LiftSpan[] spans)
        {
            Vector2 lip = cursor;
            Sprite motor = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/StreetSkate/Art/Scaffold Hoist Motor.png");
            var finish = lip;
            for (int index = 0; index < spans.Length; index++)
            {
                LiftSpan span = spans[index];
                float startX = finish.x + (index == 0 ? firstGap : innerGap);
                float center = startX + span.Width * 0.5f;
                float dockY = lip.y - 0.55f - span.Travel * 0.5f + span.HeightOffset;
                var lift = MovingPlatform(new Vector2(center, dockY), span.Width, span.Travel, span.Period, span.Phase,
                    oneWay: true, name: $"Suspended lift {++suspendedLiftCount}", horizontalTravel: span.HorizontalTravel);
                DrawLiftTowers(lift, span, motor);
                Vector2 start = new Vector2(startX, lip.y + span.HeightOffset + 0.25f);
                AddCrossingTags(finish, start, 0.72f);
                finish = start + Vector2.right * span.Width;
            }

            Vector2 landing = new Vector2(finish.x + lastGap, lip.y + landingRise);
            AddCrossingTags(finish, landing, 0.82f);
            float low = lip.y;
            float high = lip.y;
            foreach (LiftSpan span in spans)
            {
                low = Mathf.Min(low, lip.y + span.HeightOffset - span.Travel * 0.5f);
                high = Mathf.Max(high, lip.y + span.HeightOffset + span.Travel * 0.5f);
            }
            FrameTerrain(lip.x - 12f, landing.x + 5f, Mathf.Min(low, landing.y) - 1.5f, high + 4.9f, 9.2f, 0.27f);
            FlushDeck("Rideable deck - Lift approach");
            hazardEdges.Add(lip);
            mainJumpEdges.Add(lip);
            RecordLanding(landing);
            ResumeDeck(landing, exitX - landing.x, 0f);
        }

        private void DrawLiftTowers(RooftopLift lift, LiftSpan span, Sprite motor)
        {
            Vector2 dock = lift.transform.localPosition;
            float inset = span.Width * 0.36f;
            float top = span.Travel + 2.75f;
            var steel = new Color32(90, 129, 152, 255);
            float horizontalTravel = span.HorizontalTravel;
            Vector2 peak = dock + new Vector2(horizontalTravel, top);
            structure.Beam(dock + new Vector2(-inset, -4f), peak - Vector2.right * inset, 0.19f, steel);
            structure.Beam(dock + new Vector2(inset, -4f), peak + Vector2.right * inset, 0.19f, steel);
            structure.Beam(peak - Vector2.right * (inset + 0.45f), peak + Vector2.right * (inset + 0.45f), 0.27f, steel);
            if (motor == null) return;

            Transform mount = new GameObject("Lift motor").transform;
            mount.SetParent(lift.transform, false);
            mount.localPosition = Vector2.down * 1.14f;
            FitArtwork(mount, motor, new Vector2(span.Width + 0.25f, 2.8f), 3);
        }

        private readonly struct RailSpan
        {
            public readonly Vector2 Start;
            public readonly Vector2 End;

            public RailSpan(float x0, float x1, float y0, float y1)
            {
                Start = new Vector2(x0, y0);
                End = new Vector2(x1, y1);
            }
        }

        private int transferRailCount;

        private void RailCrossing(float landingRise, float length, float exitX, params RailSpan[] spans)
        {
            Vector2 lip = cursor;
            for (int index = 0; index < spans.Length; index++)
            {
                RailSpan span = spans[index];
                Surface rail = Rail($"Transfer rail {++transferRailCount}", lip + span.Start, lip + span.End, lip.y - 4.35f,
                    applyStageLift: false);
                TransferRails.Add(rail.Collider);
            }

            Vector2 landing = lip + new Vector2(length, landingRise);
            FrameTerrain(lip.x - 10f, landing.x + 7f, lip.y - 1.8f, lip.y + 6f, 9.25f, 0.27f);
            GapTo(landing, exitX - landing.x, tagHeight: 0.5f, deckName: "Rideable deck - Rail crossing approach");
        }

        private void AssistedCrossing(float width, float rise, float gap, float drop, float exitX, float horizontalSpeed,
            float releaseInset = 0f, float cameraTop = 11.5f, RooftopStuntBeacon stuntBeacon = null)
        {
            Vector2 start = cursor;
            const float slope = 0.87f;
            Profile(width, t => t * t * (rise * (3f - 2f * t) + width * slope * (t - 1f)), 0.15f);
            Vector2 lip = cursor;
            EdgeCollider2D surface = FlushDeck("Wallride run-in and lip - Long launch");
            Vector2 release = lip - new Vector2(releaseInset, releaseInset * slope);
            AddWallTrack(surface, start - Vector2.right * 7f, release, 19.5f,
                new Vector2(horizontalSpeed, horizontalSpeed * 0.91f), 12.5f, stuntBeacon);
            hazardEdges.Add(lip);
            Vector2 landing = lip + new Vector2(gap, -drop);
            RecordLanding(landing);
            Tags.Add(lip + new Vector2(gap * 0.27f, 6.85f));
            Tags.Add(lip + new Vector2(gap * 0.49f, 8.25f));
            Tags.Add(lip + new Vector2(gap * 0.74f, 3.8f));
            FrameTerrain(start.x - 9f, landing.x + 10f, landing.y - 0.75f, lip.y + cameraTop, 11.55f, 0.29f);
            ResumeDeck(landing, exitX - landing.x, 0f);
        }
    }
}
