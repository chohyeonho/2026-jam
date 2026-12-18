// 털을 모을 곳(꼬리 자리, 동그라미)이 얼굴의 정반대편인지 보는 EditMode 테스트. asmdef 없이 Editor 폴더의 기본 편집기 어셈블리에 둔다.
using BeforeJam.HairyBall;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class TailOppositeFaceTests
{
    static readonly string[] SettingsPaths =
    {
        "Assets/ScriptableObjects/HairyBall/HairyBallSettings.asset", // HairyBallSandbox
        "Assets/ScriptableObjects/HairyBall/BallCatSettings.asset",   // BallCatSandbox
    };

    static HairyBallSettings Load(string path)
    {
        var settings = AssetDatabase.LoadAssetAtPath<HairyBallSettings>(path);
        Assert.IsNotNull(settings, path);
        return settings;
    }

    [Test]
    public void TailOppositeFace_FaceLooksAtStartCamera()
    {
        Vector3 face = BallFaceLogic.FaceDirection;
        Assert.AreEqual(1f, face.magnitude, 1e-4f);
        // 얼굴은 처음에 카메라가 보는 앞면(로컬 -z) 가운데 둘레다.
        Assert.Less(Vector3.Angle(face, Vector3.back), 10f);
        Assert.AreEqual(0f, face.x, 1e-5f);
    }

    [Test]
    public void TailOppositeFace_TailIsExactlyOppositeFace_BothSettings()
    {
        Vector3 face = BallFaceLogic.FaceDirection;
        Assert.AreEqual(-1f, Vector3.Dot(face, BallFaceLogic.TailDirection), 1e-5f);
        Assert.AreEqual(-1f, Vector3.Dot(face, HairyBallGoal.TailOf(null)), 1e-5f);
        foreach (string path in SettingsPaths)
        {
            HairyBallSettings settings = Load(path);
            Assert.IsTrue(settings.tailOppositeFace, path);
            Vector3 tail = HairyBallGoal.TailOf(settings);
            Assert.AreEqual(1f, tail.magnitude, 1e-4f, path);
            Assert.AreEqual(-1f, Vector3.Dot(face, tail), 1e-5f, path);
        }
    }

    [Test]
    public void TailOppositeFace_TailIsOutsideFaceZoneAndFaceIsNotRaised()
    {
        foreach (string path in SettingsPaths)
        {
            Vector3 tail = HairyBallGoal.TailOf(Load(path));
            Assert.AreEqual(0f, BallFaceLogic.RaiseDegrees(tail), 1e-5f, path);
            BallFaceLogic.Zone(tail, out Vector3 center, out float radius);
            Assert.IsFalse(ArrowGuideLogic.InZone(tail, center, radius), path);
            Assert.Greater(Vector3.Angle(tail, center), radius, path);
            // 얼굴 구역의 가운데가 곧 얼굴 방향이다.
            Assert.Less(Vector3.Angle(center, BallFaceLogic.FaceDirection), 0.01f, path);
        }
    }

    [Test]
    public void TailOppositeFace_StartFieldZerosAreOutsideGoal_BothSettings()
    {
        // 처음 장 Cross(축, 법선)의 털이 뾰족하게 솟는 지점은 fieldAxis의 두 끝이다. 둘 다 목표 반경 밖이라 처음부터 끝난 것으로 보이지 않는다.
        foreach (string path in SettingsPaths)
        {
            HairyBallSettings settings = Load(path);
            Vector3 tail = HairyBallGoal.TailOf(settings);
            Vector3 axis = settings.fieldAxis.normalized;
            Assert.Greater(Vector3.Angle(axis, tail), settings.goalRadiusDegrees + 20f, path);
            Assert.Greater(Vector3.Angle(-axis, tail), settings.goalRadiusDegrees + 20f, path);
        }
    }

    [Test]
    public void TailOppositeFace_SwitchedOffReadsTailDirection()
    {
        // 얼굴 겹이 없는 고양이 씬(HairSurface)은 복사본에서 끄고 제 꼬리 방향을 쓴다.
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        try
        {
            Assert.IsTrue(settings.tailOppositeFace);
            settings.tailDirection = Vector3.right * 2f;
            Assert.Less(Vector3.Angle(HairyBallGoal.TailOf(settings), BallFaceLogic.TailDirection), 0.01f);
            settings.tailOppositeFace = false;
            Assert.Less(Vector3.Angle(HairyBallGoal.TailOf(settings), Vector3.right), 0.01f);
        }
        finally
        {
            Object.DestroyImmediate(settings);
        }
    }
}
