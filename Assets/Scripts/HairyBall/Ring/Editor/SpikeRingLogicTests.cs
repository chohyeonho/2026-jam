// SpikeRingLogic(털이 모여 뾰족하게 솟는 지점 가운데 가장 털이 모인 한 곳의 동그라미 자리 셈)의 EditMode 확인.
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace BeforeJam.HairyBall.Tests
{
    public class SpikeRingLogicTests
    {
        static readonly Vector3 Center = new Vector3(1f, 2f, 3f);
        static readonly Vector3 CameraPosition = new Vector3(1f, 2f, -1f); // 공 앞(-z 쪽) 거리 4
        const float Radius = 1f;
        const int PickByLogic = -2;

        // picked를 주지 않으면 장 없이(모인 정도가 모두 0) 고른다: 지수가 0이 아닌 첫 지점이다.
        static List<SpikeRing> Rings(List<Zero> zeros, bool cleared = false, int grabbed = -1, bool orthographic = false, int picked = PickByLogic)
        {
            if (picked == PickByLogic) picked = PickOf(zeros, null, false, Vector3.zero);
            var rings = new List<SpikeRing>();
            SpikeRingLogic.Visible(zeros, Center, Quaternion.identity, Radius, CameraPosition, Vector3.forward, orthographic, cleared, grabbed, picked, rings);
            return rings;
        }

        static int PickOf(List<Zero> zeros, Func<Vector3, Vector3> field, bool hasCurrent, Vector3 current)
        {
            var gathering = new List<float>();
            SpikeRingLogic.Gathering(zeros, field, gathering);
            var facing = new List<float>();
            SpikeRingLogic.Facing(zeros, Center, Quaternion.identity, Radius, CameraPosition, Vector3.forward, false, facing);
            return SpikeRingLogic.Pick(zeros, gathering, hasCurrent, current, facing);
        }

        [Test]
        public void SpikeRing_TiedGatheringPicksTheFrontPoint()
        {
            Vector3 front = FrontAt(0f), back = FrontAt(180f);
            var zeros = new List<Zero> { new Zero(back, 1), new Zero(front, 1) };
            // 처음 장면: 둘 다 0. 목록에서 먼저인 뒤쪽이 아니라 앞에서 보이는 지점을 고른다.
            int picked = PickOf(zeros, null, false, Vector3.zero);
            Assert.AreEqual(1, picked);
            var rings = Rings(zeros, false, -1, false, picked);
            Assert.AreEqual(1, rings.Count);
            Assert.AreEqual(1, rings[0].zero);
            // 빗는 중: 앞쪽이 -0.02, 뒤쪽이 0이어도 비김 여유(0.1) 안이라 앞쪽이다.
            Assert.AreEqual(1, PickOf(zeros, Field(front, -0.02f, back, 0f), false, Vector3.zero));
            // 뒤쪽 지점을 고른 채였어도 비기는 앞쪽 지점이 있으면 앞쪽으로 옮긴다.
            Assert.AreEqual(1, PickOf(zeros, null, true, back));
            Assert.AreEqual(1, PickOf(zeros, Field(front, -0.02f, back, 0f), true, back));
            // 비기는 앞쪽 지점이 여럿이면 카메라를 가장 정면으로 보는 것이다.
            var many = new List<Zero> { new Zero(back, 1), new Zero(FrontAt(40f), 1), new Zero(FrontAt(10f), -1), new Zero(FrontAt(-30f), 0) };
            Assert.AreEqual(2, PickOf(many, null, false, Vector3.zero));
            // facing이 없으면 앞에서 보이는 지점이 없는 것으로 보고 가장 큰(같으면 먼저인) 지점이다. 지수 0(음의 무한대)은 후보가 아니다.
            var gathering = new List<float>();
            SpikeRingLogic.Gathering(many, null, gathering);
            Assert.AreEqual(0, SpikeRingLogic.Pick(many, gathering, false, Vector3.zero, null));
            Assert.AreEqual(-1, SpikeRingLogic.Pick(new List<Zero> { new Zero(front, 0) }, new List<float> { float.NegativeInfinity }, false, Vector3.zero, new List<float> { 1f }));
        }

        [Test]
        public void SpikeRing_BackPointClearlyMoreGatheredShowsNone()
        {
            Vector3 front = FrontAt(0f), back = FrontAt(180f);
            var zeros = new List<Zero> { new Zero(back, 1), new Zero(front, 1) };
            Assert.AreEqual(0.1f, SpikeRingLogic.TieMargin, 1e-6f);
            // 뒤쪽이 0.1 넘게 더 모였다: 뒤쪽을 고르고 동그라미는 없다.
            int picked = PickOf(zeros, Field(front, 0.3f, back, 0.45f), false, Vector3.zero);
            Assert.AreEqual(0, picked);
            Assert.AreEqual(0, Rings(zeros, false, -1, false, picked).Count);
            // 차이가 0.1 안이면 앞쪽을 고르고 동그라미 하나다.
            picked = PickOf(zeros, Field(front, 0.3f, back, 0.35f), false, Vector3.zero);
            Assert.AreEqual(1, picked);
            Assert.AreEqual(1, Rings(zeros, false, -1, false, picked).Count);
        }

        static Vector3 FrontAt(float degreesFromFront)
        {
            return Quaternion.AngleAxis(degreesFromFront, Vector3.up) * Vector3.back;
        }

        // 가짜 장: 방향 d에서 더 가까운 지점(a 또는 b) 둘레로, 그 지점을 향하는 성분이 ga(또는 gb)이고 나머지는 맴도는 길이 1의 털결.
        static Func<Vector3, Vector3> Field(Vector3 a, float ga, Vector3 b, float gb)
        {
            return d =>
            {
                d = d.normalized;
                bool nearA = Vector3.Angle(d, a) <= Vector3.Angle(d, b);
                Vector3 p = (nearA ? a : b).normalized;
                float g = nearA ? ga : gb;
                Vector3 toward = (p - d * Vector3.Dot(p, d)).normalized;
                Vector3 around = Vector3.Cross(d, toward);
                return toward * g + around * Mathf.Sqrt(Mathf.Max(0f, 1f - g * g));
            };
        }

        [Test]
        public void SpikeRing_OnlyOneRingForManyPoints()
        {
            var zeros = new List<Zero> { new Zero(FrontAt(-30f), 0), new Zero(FrontAt(0f), 1), new Zero(FrontAt(30f), 1), new Zero(FrontAt(-50f), -1) };
            var rings = Rings(zeros);
            Assert.AreEqual(1, rings.Count);
            Assert.AreEqual(1, rings[0].zero); // 지수 0인 자리는 고르지 않는다
            for (int picked = 0; picked < zeros.Count; picked++)
                Assert.LessOrEqual(Rings(zeros, false, -1, false, picked).Count, 1);
            Assert.AreEqual(0, Rings(zeros, false, -1, false, 0).Count);  // 지수 0
            Assert.AreEqual(0, Rings(zeros, false, -1, false, -1).Count); // 고른 지점 없음
        }

        [Test]
        public void SpikeRing_GatheringMeasuresGrainTowardThePoint()
        {
            Vector3 a = FrontAt(0f), b = FrontAt(40f);
            Assert.AreEqual(1f, SpikeRingLogic.GatheringAt(a, Field(a, 1f, b, 0f)), 1e-3f);   // 모두 지점 쪽
            Assert.AreEqual(0f, SpikeRingLogic.GatheringAt(b, Field(a, 1f, b, 0f)), 1e-3f);   // 맴돌기만
            Assert.AreEqual(-1f, SpikeRingLogic.GatheringAt(a, Field(a, -1f, b, 0f)), 1e-3f); // 모두 멀어진다
            Assert.AreEqual(0.4f, SpikeRingLogic.GatheringAt(b, Field(a, 1f, b, 0.4f)), 1e-3f);
            Assert.AreEqual(0f, SpikeRingLogic.GatheringAt(a, null), 1e-6f);
        }

        [Test]
        public void SpikeRing_MoreGatheredPointIsPicked()
        {
            Vector3 a = FrontAt(0f), b = FrontAt(40f);
            var zeros = new List<Zero> { new Zero(a, 1), new Zero(b, 1) };
            Assert.AreEqual(1, PickOf(zeros, Field(a, 0.3f, b, 0.9f), false, Vector3.zero));
            Assert.AreEqual(0, PickOf(zeros, Field(a, 0.9f, b, 0.3f), false, Vector3.zero));
            var rings = Rings(zeros, false, -1, false, PickOf(zeros, Field(a, 0.3f, b, 0.9f), false, Vector3.zero));
            Assert.AreEqual(1, rings.Count);
            Assert.AreEqual(1, rings[0].zero);
        }

        [Test]
        public void SpikeRing_SmallLeadDoesNotSwitchButClearLeadDoes()
        {
            Vector3 a = FrontAt(0f), b = FrontAt(40f);
            var zeros = new List<Zero> { new Zero(a, 1), new Zero(b, 1) };
            Vector3 current = FrontAt(3f); // 지난 프레임에 고른 자리. 지점이 조금 움직였어도 같은 지점으로 본다.
            // 0.6을 고른 채면 문턱은 0.6 x 1.25 + 0.05 = 0.8이다.
            Assert.AreEqual(0.8f, SpikeRingLogic.SwitchThreshold(0.6f), 1e-5f);
            // 둘 다 앞에서 보인다. 차이 0.15는 비김 여유(0.1) 밖이라 비김 규칙이 끼지 않는다.
            Assert.AreEqual(0, PickOf(zeros, Field(a, 0.6f, b, 0.75f), true, current));  // 근소한 차이: 그대로
            Assert.AreEqual(1, PickOf(zeros, Field(a, 0.6f, b, 0.95f), true, current)); // 뚜렷한 차이: 옮긴다
            Assert.AreEqual(1, PickOf(zeros, Field(a, 0.6f, b, 0.75f), false, current)); // 고른 것이 없었으면 가장 큰 쪽
            // 지금 고른 지점이 사라졌으면(가까운 지점이 없으면) 가장 큰 쪽을 새로 고른다.
            Assert.AreEqual(1, PickOf(zeros, Field(a, 0.6f, b, 0.75f), true, FrontAt(-90f)));
        }

        [Test]
        public void SpikeRing_MostGatheredOnBackSideShowsNone()
        {
            Vector3 front = FrontAt(0f), back = FrontAt(180f);
            var zeros = new List<Zero> { new Zero(front, 1), new Zero(back, 1) };
            int picked = PickOf(zeros, Field(front, 0.3f, back, 0.9f), false, Vector3.zero);
            Assert.AreEqual(1, picked); // 뒤쪽 지점도 후보에 든다
            Assert.AreEqual(0, Rings(zeros, false, -1, false, picked).Count); // 앞쪽 지점으로 바꾸지 않는다
        }

        [Test]
        public void SpikeRing_FollowsThePoint()
        {
            var zeros = new List<Zero> { new Zero(FrontAt(10f), 1) };
            var before = Rings(zeros);
            Assert.AreEqual(1, before.Count);
            Vector3 expected = Center + FrontAt(10f) * (Radius * (1f + SpikeRingLogic.Lift));
            Assert.Less(Vector3.Distance(expected, before[0].world), 1e-4f);

            zeros[0] = new Zero(FrontAt(30f), 1);
            var after = Rings(zeros);
            Vector3 moved = Center + FrontAt(30f) * (Radius * (1f + SpikeRingLogic.Lift));
            Assert.Less(Vector3.Distance(moved, after[0].world), 1e-4f);
            Assert.Greater(Vector3.Distance(before[0].world, after[0].world), 0.3f);
        }

        [Test]
        public void SpikeRing_FollowsBallRotationAndRadius()
        {
            var zeros = new List<Zero> { new Zero(Vector3.right, 1) };
            var rings = new List<SpikeRing>();
            Quaternion turn = Quaternion.AngleAxis(90f, Vector3.up); // 로컬 +x가 월드 -z(카메라 쪽)로 온다
            SpikeRingLogic.Visible(zeros, Center, turn, 2f, new Vector3(1f, 2f, -5f), Vector3.forward, false, false, -1, 0, rings);
            Assert.AreEqual(1, rings.Count);
            Vector3 expected = Center + Vector3.back * (2f * (1f + SpikeRingLogic.Lift));
            Assert.Less(Vector3.Distance(expected, rings[0].world), 1e-4f);
        }

        [Test]
        public void SpikeRing_BackSidePointIsDropped()
        {
            var zeros = new List<Zero> { new Zero(FrontAt(0f), 1), new Zero(FrontAt(180f), 1), new Zero(FrontAt(120f), -1) };
            Assert.AreEqual(1, Rings(zeros, false, -1, false, 0).Count);
            Assert.AreEqual(0, Rings(zeros, false, -1, false, 1).Count);
            Assert.AreEqual(0, Rings(zeros, false, -1, false, 2).Count);
        }

        [Test]
        public void SpikeRing_EdgeMarginDropsPointsNearTheRim()
        {
            // 정사영에서는 법선과 카메라 쪽의 각이 곧 앞에서 잰 각이다. 여유 5도라 85도 안쪽만 보인다.
            var zeros = new List<Zero> { new Zero(FrontAt(80f), 1), new Zero(FrontAt(88f), 1) };
            Assert.AreEqual(1, Rings(zeros, false, -1, true, 0).Count);
            Assert.AreEqual(0, Rings(zeros, false, -1, true, 1).Count);
        }

        [Test]
        public void SpikeRing_ClearedShowsNone()
        {
            var zeros = new List<Zero> { new Zero(FrontAt(0f), 1), new Zero(FrontAt(20f), 1) };
            Assert.AreEqual(1, Rings(zeros).Count);
            Assert.AreEqual(0, Rings(zeros, true).Count);
        }

        [Test]
        public void SpikeRing_GrabbedPointIsScaledUp()
        {
            var zeros = new List<Zero> { new Zero(FrontAt(0f), 1), new Zero(FrontAt(40f), 1) };
            Assert.AreEqual(-1, SpikeRingLogic.GrabbedIndex(zeros, false, FrontAt(38f)));
            int grabbed = SpikeRingLogic.GrabbedIndex(zeros, true, FrontAt(38f));
            Assert.AreEqual(1, grabbed);
            var onGrabbed = Rings(zeros, false, grabbed, false, 1); // 고른 지점을 잡고 끈다
            Assert.AreEqual(1, onGrabbed.Count);
            Assert.AreEqual(1.15f, onGrabbed[0].scale, 1e-6f);
            var onOther = Rings(zeros, false, grabbed, false, 0);   // 잡은 지점이 고른 지점이 아니다
            Assert.AreEqual(1, onOther.Count);
            Assert.AreEqual(1f, onOther[0].scale, 1e-6f);
        }

        [Test]
        public void SpikeRing_PictureIsHollowRingWithOutline()
        {
            int c = (SpikeRingLogic.TextureSize - 1) / 2;
            Assert.AreEqual(0, SpikeRingLogic.RingPixel(c, c));      // 속은 투명
            Assert.AreEqual(0, SpikeRingLogic.RingPixel(c + 6, c));  // 속
            Assert.AreEqual(1, SpikeRingLogic.RingPixel(c + 7, c));  // 안쪽 외곽선
            Assert.AreEqual(2, SpikeRingLogic.RingPixel(c + 8, c));  // 흰 고리
            Assert.AreEqual(2, SpikeRingLogic.RingPixel(c + 9, c));
            Assert.AreEqual(1, SpikeRingLogic.RingPixel(c + 10, c)); // 바깥 외곽선
            Assert.AreEqual(0, SpikeRingLogic.RingPixel(c + 11, c)); // 가장자리
            Assert.AreEqual(0.4f, SpikeRingLogic.QuadSize(1f) * SpikeRingLogic.RingPixels / SpikeRingLogic.TextureSize, 1e-5f);
        }
    }
}
