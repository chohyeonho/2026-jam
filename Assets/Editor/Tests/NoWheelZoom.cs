// 마우스 휠로 가까이, 멀리 하는 입력은 없다(현호님 2026-12-19 08:42 '휠은 조작법에서 빼. 입력에서 빼'):
// 휠 값을 넣고 카메라(OrbitCamera)를 몇 번 움직여도 공과의 거리가 처음 값 4.55 그대로다.
// 휠 확대에 쓰던 값(zoomSpeed, minDistance, maxDistance)도 없고, 조작 안내 글과 두 씬의 안내 줄에 '휠'이 없다.
using System.IO;
using System.Reflection;
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public class NoWheelZoom
{
    const float StartDistance = 4.55f;

    static void Step(OrbitCamera orbit)
    {
        MethodInfo late = typeof(OrbitCamera).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(late, "OrbitCamera.LateUpdate가 없다");
        late.Invoke(orbit, null);
    }

    [Test]
    public void Wheel_DoesNotChangeTheCameraDistance()
    {
        var ball = new GameObject("NoWheelZoomBall");
        var cameraHost = new GameObject("NoWheelZoomCamera");
        Mouse mouse = null;
        try
        {
            var orbit = cameraHost.AddComponent<OrbitCamera>();
            orbit.Target = ball.transform;
            Step(orbit);
            float before = Vector3.Distance(cameraHost.transform.position, ball.transform.position);
            Assert.AreEqual(CatGrowLogic.Distance(StartDistance, orbit.GrowScale), before, 1e-4f, "처음 거리가 4.55가 아니다");

            mouse = InputSystem.AddDevice<Mouse>();
            mouse.MakeCurrent();
            foreach (float wheel in new[] { 120f, 1200f, -1200f, -120f })
            {
                InputState.Change(mouse.scroll, new Vector2(0f, wheel));
                Assert.AreEqual(wheel, Mouse.current.scroll.ReadValue().y, 1e-3f, "휠 값이 들어가지 않았다");
                for (int i = 0; i < 5; i++) Step(orbit);
                float after = Vector3.Distance(cameraHost.transform.position, ball.transform.position);
                Assert.AreEqual(before, after, 1e-4f, $"휠 {wheel}에 거리가 바뀌었다");
            }
        }
        finally
        {
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            Object.DestroyImmediate(cameraHost);
            Object.DestroyImmediate(ball);
        }
    }

    [Test]
    public void OrbitCamera_HasNoZoomValues()
    {
        foreach (string name in new[] { "zoomSpeed", "minDistance", "maxDistance" })
            Assert.IsNull(typeof(OrbitCamera).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), $"OrbitCamera에 {name}이 남아 있다");
    }

    [Test]
    public void ControlsText_HasNoWheel()
    {
        StringAssert.DoesNotContain("휠", TailPullLayer.ControlsText);
        foreach (string scene in new[] { "HairyBallSandbox.unity", "BallCatSandbox.unity" })
        {
            string text = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes", scene));
            StringAssert.DoesNotContain("\\uD720", text, $"{scene}의 글에 '휠'이 남아 있다");
            StringAssert.DoesNotContain("휠", text, $"{scene}의 글에 '휠'이 남아 있다");
            StringAssert.DoesNotContain("zoomSpeed", text, $"{scene}에 zoomSpeed가 남아 있다");
        }
    }
}
