// SpikeRingLogic(털이 모여 뾰족하게 솟는 지점의 동그라미 자리 셈)의 EditMode 확인.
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

        static List<SpikeRing> Rings(List<Zero> zeros, bool cleared = false, int grabbed = -1, bool orthographic = false)
        {
            var rings = new List<SpikeRing>();
            SpikeRingLogic.Visible(zeros, Center, Quaternion.identity, Radius, CameraPosition, Vector3.forward, orthographic, cleared, grabbed, rings);
            return rings;
        }

        static Vector3 FrontAt(float degreesFromFront)
        {
            return Quaternion.AngleAxis(degreesFromFront, Vector3.up) * Vector3.back;
        }

        [Test]
        public void SpikeRing_OnePerNonZeroIndexPoint()
        {
            var zeros = new List<Zero> { new Zero(FrontAt(0f), 1), new Zero(FrontAt(30f), 1), new Zero(FrontAt(-30f), 0), new Zero(FrontAt(-50f), -1) };
            var rings = Rings(zeros);
            Assert.AreEqual(3, rings.Count);
            Assert.AreEqual(0, rings[0].zero);
            Assert.AreEqual(1, rings[1].zero);
            Assert.AreEqual(3, rings[2].zero);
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
            SpikeRingLogic.Visible(zeros, Center, turn, 2f, new Vector3(1f, 2f, -5f), Vector3.forward, false, false, -1, rings);
            Assert.AreEqual(1, rings.Count);
            Vector3 expected = Center + Vector3.back * (2f * (1f + SpikeRingLogic.Lift));
            Assert.Less(Vector3.Distance(expected, rings[0].world), 1e-4f);
        }

        [Test]
        public void SpikeRing_BackSidePointIsDropped()
        {
            var zeros = new List<Zero> { new Zero(FrontAt(0f), 1), new Zero(FrontAt(180f), 1), new Zero(FrontAt(120f), -1) };
            var rings = Rings(zeros);
            Assert.AreEqual(1, rings.Count);
            Assert.AreEqual(0, rings[0].zero);
        }

        [Test]
        public void SpikeRing_EdgeMarginDropsPointsNearTheRim()
        {
            // 정사영에서는 법선과 카메라 쪽의 각이 곧 앞에서 잰 각이다. 여유 5도라 85도 안쪽만 보인다.
            var zeros = new List<Zero> { new Zero(FrontAt(80f), 1), new Zero(FrontAt(88f), 1) };
            var rings = Rings(zeros, false, -1, true);
            Assert.AreEqual(1, rings.Count);
            Assert.AreEqual(0, rings[0].zero);
        }

        [Test]
        public void SpikeRing_ClearedShowsNone()
        {
            var zeros = new List<Zero> { new Zero(FrontAt(0f), 1), new Zero(FrontAt(20f), 1) };
            Assert.AreEqual(2, Rings(zeros).Count);
            Assert.AreEqual(0, Rings(zeros, true).Count);
        }

        [Test]
        public void SpikeRing_GrabbedPointIsScaledUp()
        {
            var zeros = new List<Zero> { new Zero(FrontAt(0f), 1), new Zero(FrontAt(40f), 1) };
            Assert.AreEqual(-1, SpikeRingLogic.GrabbedIndex(zeros, false, FrontAt(38f)));
            int grabbed = SpikeRingLogic.GrabbedIndex(zeros, true, FrontAt(38f));
            Assert.AreEqual(1, grabbed);
            var rings = Rings(zeros, false, grabbed);
            Assert.AreEqual(1f, rings[0].scale, 1e-6f);
            Assert.AreEqual(1.15f, rings[1].scale, 1e-6f);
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
