// SpikeRingLogic(털을 모을 곳에 고정한 동그라미의 자리 셈)의 EditMode 확인.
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

        static List<SpikeRing> Rings(Vector3 spot, Quaternion rotation, bool orthographic = false, float radius = Radius)
        {
            var rings = new List<SpikeRing>();
            SpikeRingLogic.Visible(spot, Center, rotation, radius, CameraPosition, Vector3.forward, orthographic, rings);
            return rings;
        }

        static List<SpikeRing> Rings(Vector3 spot)
        {
            return Rings(spot, Quaternion.identity);
        }

        static Vector3 FrontAt(float degreesFromFront)
        {
            return Quaternion.AngleAxis(degreesFromFront, Vector3.up) * Vector3.back;
        }

        [Test]
        public void SpikeRing_SitsAtTheGoalDirection()
        {
            Vector3 spot = FrontAt(10f);
            var rings = Rings(spot);
            Assert.AreEqual(1, rings.Count);
            Assert.Less(Vector3.Distance(spot, rings[0].local), 1e-5f);
            Vector3 expected = Center + spot * (Radius * (1f + SpikeRingLogic.Lift));
            Assert.Less(Vector3.Distance(expected, rings[0].world), 1e-4f);
            // 방향의 길이는 상관없다.
            var scaled = Rings(spot * 3f);
            Assert.AreEqual(1, scaled.Count);
            Assert.Less(Vector3.Distance(rings[0].world, scaled[0].world), 1e-4f);
            Assert.Less(Vector3.Distance(spot, scaled[0].local), 1e-5f);
            // 방향이 없으면 동그라미도 없다.
            Assert.AreEqual(0, Rings(Vector3.zero).Count);
        }

        [Test]
        public void SpikeRing_LocalDirectionStaysWhenTheBallTurns()
        {
            Vector3 spot = FrontAt(10f);
            var before = Rings(spot);
            Quaternion turn = Quaternion.AngleAxis(30f, Vector3.up);
            var after = Rings(spot, turn);
            Assert.AreEqual(1, before.Count);
            Assert.AreEqual(1, after.Count);
            // 로컬 방향은 그대로이고, 월드 자리는 공과 함께 돈다.
            Assert.Less(Vector3.Distance(spot, after[0].local), 1e-5f);
            Assert.Less(Vector3.Distance(before[0].local, after[0].local), 1e-5f);
            Vector3 moved = Center + (turn * spot) * (Radius * (1f + SpikeRingLogic.Lift));
            Assert.Less(Vector3.Distance(moved, after[0].world), 1e-4f);
            Assert.Greater(Vector3.Distance(before[0].world, after[0].world), 0.3f);

            // 로컬 +x가 월드 -z(카메라 쪽)로 오게 돌리고 반지름을 2로 한다.
            Quaternion quarter = Quaternion.AngleAxis(90f, Vector3.up);
            var rings = new List<SpikeRing>();
            SpikeRingLogic.Visible(Vector3.right, Center, quarter, 2f, new Vector3(1f, 2f, -5f), Vector3.forward, false, rings);
            Assert.AreEqual(1, rings.Count);
            Assert.Less(Vector3.Distance(Vector3.right, rings[0].local), 1e-5f);
            Vector3 expected = Center + Vector3.back * (2f * (1f + SpikeRingLogic.Lift));
            Assert.Less(Vector3.Distance(expected, rings[0].world), 1e-4f);
        }

        [Test]
        public void SpikeRing_FrontGoalShowsAndBackGoalHides()
        {
            Assert.AreEqual(1, Rings(FrontAt(0f)).Count);
            Assert.AreEqual(1, Rings(FrontAt(60f)).Count);
            Assert.AreEqual(0, Rings(FrontAt(120f)).Count);
            Assert.AreEqual(0, Rings(FrontAt(180f)).Count);
            // 공을 반 바퀴 돌리면 앞쪽이던 자리는 숨고 뒤쪽이던 자리는 보인다. 다시 돌리면 돌아온다.
            Quaternion half = Quaternion.AngleAxis(180f, Vector3.up);
            Assert.AreEqual(0, Rings(FrontAt(0f), half).Count);
            Assert.AreEqual(1, Rings(FrontAt(180f), half).Count);
            Assert.AreEqual(1, Rings(FrontAt(0f), half * half).Count);
        }

        [Test]
        public void SpikeRing_EdgeMarginHidesGoalNearTheRim()
        {
            // 정사영에서는 법선과 카메라 쪽의 각이 곧 앞에서 잰 각이다. 여유 5도라 85도 안쪽만 보인다.
            Assert.AreEqual(1, Rings(FrontAt(80f), Quaternion.identity, true).Count);
            Assert.AreEqual(0, Rings(FrontAt(88f), Quaternion.identity, true).Count);
        }

        [Test]
        public void SpikeRing_HoleFitsTheTailRoot()
        {
            // 꼬리 뿌리 지름(공 반지름 1 기준 tailRadius x 2)보다 고리 속 지름이 조금(1.3배쯤) 크다.
            float rootDiameter = 2f * BallCatLook.Ball.tailRadius;
            float holeDiameter = SpikeRingLogic.QuadSize(1f) * SpikeRingLogic.HolePixels / SpikeRingLogic.TextureSize;
            Assert.AreEqual(2f * SpikeRingLogic.HoleDiameterPerBall, holeDiameter, 1e-5f);
            Assert.AreEqual(0.208f, SpikeRingLogic.HoleDiameterPerBall, 1e-6f);
            Assert.Greater(holeDiameter, rootDiameter * 1.2f);
            Assert.Less(holeDiameter, rootDiameter * 1.4f);
            // 반지름에 비례한다.
            Assert.AreEqual(2f * SpikeRingLogic.QuadSize(1f), SpikeRingLogic.QuadSize(2f), 1e-5f);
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
            Assert.AreEqual(13, SpikeRingLogic.HolePixels);          // 속 지름: 가운데에서 양쪽 6.5픽셀
        }
    }
}
