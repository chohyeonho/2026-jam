// 방 그림 배경 판을 털 방향대로 일그러뜨리는 값을 매 프레임 배경 재질에 넘긴다.
// 공 둘레(화면 각도에 고정한 24곳, 윤곽 바로 안쪽)에서 SphereField의 털 방향을 읽어 화면에 투영하고,
// 털이 솟는 지점(없으면 털 방향이 화면에서 가장 긴 둘레 두 곳)을 집는 점으로 삼아, 공의 화면 자리와 반지름, 세기와 함께 넘긴다.
// 미는 셈은 BallBackdrop.shader가 하고, 같은 식이 BackdropWarpLogic에 있다. 배경 판의 재질만 바뀌고 공, 털, 얼굴, 빗, 글자는 그대로다.
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    [DefaultExecutionOrder(1000)] // 빗질과 영점 찾기가 끝난 뒤에 읽어, 빗은 그 프레임에 배경이 따라 일그러진다
    public class BallBackdropWarp : MonoBehaviour
    {
        /// <summary>윤곽에서 보이는 쪽으로 들인 몫. 0이면 윤곽 바로 위라 털이 화면에서 거의 안 보이는 방향만 읽힌다.</summary>
        public const float RimInset = 0.12f;
        /// <summary>집는 점을 두는 자리(공 반지름 배). 윤곽 바로 바깥이다.</summary>
        public const float PinchRadius = 1.15f;

        // 집는 점 둘의 엇갈려 미는 칸 수, 털 방향 쪽 퍼짐, 옆쪽 퍼짐(칸). 그 점으로 조이지 않는다(조이면 방이 공 쪽으로 오그라든다).
        static readonly Vector4[] PinchShapes = { new Vector4(30f, 22f, 36f, 0f), new Vector4(22f, 26f, 40f, 0f) };

        static readonly int BallId = Shader.PropertyToID("_WarpBall");
        static readonly int ParamsId = Shader.PropertyToID("_WarpParams");
        static readonly int UvToCellId = Shader.PropertyToID("_WarpUvToCell");
        static readonly int RimId = Shader.PropertyToID("_WarpRim");
        static readonly int PinchId = Shader.PropertyToID("_WarpPinch");
        static readonly int PinchShapeId = Shader.PropertyToID("_WarpPinchShape");
        static readonly int ExtraId = Shader.PropertyToID("_WarpExtra");
        static readonly int ShiftId = Shader.PropertyToID("_WarpShift");
        /// <summary>픽셀 처리 셰이더가 읽는 전역 값: 배경뿐인 칸에서 팔레트로 맞춘 색을 섞는 몫 0~1.</summary>
        public const string TintProperty = "_HairyBackdropTint";
        static readonly int TintId = Shader.PropertyToID(TintProperty);

        BallBackdrop backdrop;
        SphereField field;
        ZeroFinder finder;
        HairyBallGoal goal;
        HairyBallSettings settings;
        Camera viewCamera;
        WarpLevel warpLevel;

        readonly Vector4[] rim = new Vector4[BackdropWarpLogic.RimCount];
        readonly Vector4[] pinch = new Vector4[BackdropWarpLogic.PinchCount];
        readonly Vector4[] pinchShape = new Vector4[BackdropWarpLogic.PinchCount];
        // 집는 점의 부드럽게 따라가는 값: 공 중심에서의 자리(공 반지름 배), 방향, 켜진 몫.
        readonly Vector2[] shownOffset = new Vector2[BackdropWarpLogic.PinchCount];
        readonly Vector2[] shownDirection = new Vector2[BackdropWarpLogic.PinchCount];
        readonly float[] shownWeight = new float[BackdropWarpLogic.PinchCount];
        readonly float[] chosenAngles = new float[BackdropWarpLogic.PinchCount];
        bool pinchStarted;
        bool levelStarted;

        /// <summary>지금 보이는 세기 0~1. 꺼져 있으면 0.</summary>
        public float Level { get; private set; }

        public void Init(BallBackdrop backdrop, SphereField field, ZeroFinder finder, HairyBallGoal goal, HairyBallSettings settings, Camera viewCamera)
        {
            this.backdrop = backdrop;
            this.field = field;
            this.finder = finder;
            this.goal = goal;
            this.settings = settings;
            this.viewCamera = viewCamera;
        }

        /// <summary>공간의 왜곡 정도 층을 잇는다. 배경의 세기는 이제 그 층을 읽지 않고 진행도에 거꾸로 건다(WantedLevel).</summary>
        public void UseWarpLevel(WarpLevel warpLevel)
        {
            this.warpLevel = warpLevel;
        }

        /// <summary>세기를 공간의 왜곡 정도 층에서 읽는지. 층이 있고 warpHealthEnabled가 켜져 있을 때다.</summary>
        public bool ReadsWarpLevel => settings != null && settings.warpHealthEnabled && warpLevel != null;

        // 세기를 얻는 곳은 여기 하나다.
        // 진행도에 거꾸로 건다(BackdropWarpLogic.ReverseLevel): 진행률 0%에서 1(가장 일그러지고 가장 짙은 보라), 빗어서 오를수록 줄어 100%에서 0(반듯한 원래 방, 원래 색).
        // 진행률이 내려가면 그만큼 다시 일그러진다. 공간의 왜곡 정도 층(WarpLevel)의 값은 배경에 쓰지 않는다(그 층은 체력 쪽에만 쓰인다).
        float WantedLevel()
        {
            if (settings == null || !settings.backdropWarpEnabled || goal == null) return 0f;
            return BackdropWarpLogic.ReverseLevel(goal.Achievement);
        }

        // 이 판이 사라지면 다른 화면의 배경 색이 물들지 않게 값을 0으로 돌린다.
        void OnDisable() => Shader.SetGlobalFloat(TintId, 0f);

        void LateUpdate() => Push(Time.deltaTime);

        /// <summary>둘레 표본과 집는 점을 다시 읽어 배경 재질에 넘긴다. LateUpdate가 부른다.</summary>
        public void Push(float deltaSeconds)
        {
            Material material = backdrop != null ? backdrop.Material : null;
            if (material == null) return;
            Camera cam = viewCamera != null ? viewCamera : Camera.main;
            // 진행률을 부드럽게 따라간다. 첫 프레임에는 곧바로 그 값이다(0%에서 이미 가장 일그러진 채로 시작한다).
            float wanted = WantedLevel();
            Level = levelStarted ? BackdropWarpLogic.Follow(Level, wanted, deltaSeconds) : wanted;
            levelStarted = true;
            // 배경 색이 팔레트 쪽으로 넘어가는 몫: 일그러짐과 같은 값(Level)을 따라 함께 세지고 함께 풀린다. 픽셀 처리(HairyBallPixelCells)가 읽는다.
            bool tints = settings != null && settings.backdropTintByWarp && settings.backdropKeepsColor;
            Shader.SetGlobalFloat(TintId, tints ? Mathf.Clamp01(Level) * Mathf.Clamp01(settings.backdropTintMax) : 0f);
            if (Level < 0.001f || field == null || !field.IsReady || cam == null)
            {
                material.SetVector(BallId, Vector4.zero);
                material.SetVectorArray(RimId, rim);
                material.SetVectorArray(PinchId, pinch);
                material.SetVectorArray(PinchShapeId, pinchShape);
                return;
            }

            float cellsHigh = BackdropWarpLogic.CellsHigh;
            Transform camT = cam.transform;
            Vector3 right = camT.right, up = camT.up, forward = camT.forward;

            // 배경 판의 그림 좌표(0~1)를 화면 칸으로 옮기는 식: 칸 = uv * xy + zw.
            Transform plate = backdrop.transform;
            Vector3 plateRel = plate.position - camT.position;
            float plateDepth = Mathf.Max(Vector3.Dot(plateRel, forward), 0.0001f);
            float plateCells = cellsHigh / ViewHeight(cam, plateDepth);
            Vector3 plateSize = plate.localScale;
            var uvToCell = new Vector4(
                plateSize.x * plateCells,
                plateSize.y * plateCells,
                (Vector3.Dot(plateRel, right) - 0.5f * plateSize.x) * plateCells + 0.5f * cellsHigh * cam.aspect,
                (Vector3.Dot(plateRel, up) - 0.5f * plateSize.y) * plateCells + 0.5f * cellsHigh);

            // 공의 화면 자리와 반지름(칸).
            Transform ball = field.transform;
            Vector3 center = ball.position;
            Vector3 ballRel = center - camT.position;
            float ballDepth = Mathf.Max(Vector3.Dot(ballRel, forward), 0.0001f);
            float ballCells = cellsHigh / ViewHeight(cam, ballDepth);
            var ballCenter = new Vector2(
                Vector3.Dot(ballRel, right) * ballCells + 0.5f * cellsHigh * cam.aspect,
                Vector3.Dot(ballRel, up) * ballCells + 0.5f * cellsHigh);
            float worldRadius = Mathf.Abs(ball.lossyScale.x);
            float ballRadius = worldRadius * ballCells;

            // 둘레 표본: 자리는 화면 각도에 고정하고, 읽는 털 방향만 공을 따라 이어서 바뀐다.
            Vector3 toCamera = cam.orthographic ? -forward : (camT.position - center).normalized;
            float distance = cam.orthographic ? float.PositiveInfinity : Mathf.Max((camT.position - center).magnitude, 0.0001f);
            float cos = Mathf.Clamp01(worldRadius / distance + RimInset);
            float sin = Mathf.Sqrt(Mathf.Max(0f, 1f - cos * cos));
            float mean = Mathf.Max(field.MeanLength(), 1e-6f);
            int count = BackdropWarpLogic.RimCount;
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2f / count;
                Vector3 normal = (toCamera * cos + (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * sin).normalized;
                Vector3 hair = ball.TransformDirection(field.Evaluate(ball.InverseTransformDirection(normal)));
                var onScreen = new Vector2(Vector3.Dot(hair, right), Vector3.Dot(hair, up)) / mean;
                rim[i] = Vector2.ClampMagnitude(onScreen, 1f);
            }

            PickPinches(ball, toCamera, right, up, deltaSeconds);
            float scale = Mathf.Max(0f, settings.backdropWarpPinchScale);
            for (int i = 0; i < pinch.Length; i++)
            {
                Vector2 position = ballCenter + shownOffset[i] * ballRadius;
                Vector2 direction = shownDirection[i].sqrMagnitude > 1e-8f ? shownDirection[i].normalized : Vector2.right;
                pinch[i] = new Vector4(position.x, position.y, direction.x, direction.y);
                Vector4 shape = PinchShapes[i];
                pinchShape[i] = new Vector4(shape.x * scale * shownWeight[i], shape.y, shape.z, 0f);
            }

            // 잡음을 느리게 옮겨 일그러짐이 꿈틀거린다. 꺼 두면 화면에 고정된다.
            float drift = settings.backdropWarpWobble ? Time.time * Mathf.Max(0f, settings.backdropWarpWobbleSpeed) : 0f;
            material.SetVector(ExtraId, new Vector4(
                Mathf.Clamp01(settings.backdropWarpFarShare),
                Mathf.Max(0f, settings.backdropWarpNoiseShare),
                settings.backdropWarpTurnDegrees * Mathf.Deg2Rad,
                0f));
            material.SetVector(ShiftId, new Vector4(drift, drift * 0.7f, 0f, 0f));

            // 미는 세기는 왜곡 값의 제곱근이다(BackdropWarpLogic.Strength): 꼭대기에서도 가구가 읽힌다.
            material.SetVector(BallId, new Vector4(ballCenter.x, ballCenter.y, ballRadius, BackdropWarpLogic.Strength(Level)));
            material.SetVector(ParamsId, new Vector4(
                settings.backdropWarpHairCells,
                settings.backdropWarpReachInner,
                Mathf.Max(settings.backdropWarpReachOuter, settings.backdropWarpReachInner + 0.01f),
                Mathf.Max(settings.backdropWarpNoiseCells, 1f)));
            material.SetVector(UvToCellId, uvToCell);
            material.SetVectorArray(RimId, rim);
            material.SetVectorArray(PinchId, pinch);
            material.SetVectorArray(PinchShapeId, pinchShape);
        }

        static float ViewHeight(Camera cam, float depth)
        {
            float height = cam.orthographic ? cam.orthographicSize * 2f : 2f * depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            return Mathf.Max(height, 0.0001f);
        }

        // 집는 점 둘을 고른다: 털이 솟는 지점(지수가 0이 아닌 영점)의 화면 각도가 먼저고, 모자라면 털 방향이 화면에서 가장 긴 둘레 표본으로 채운다.
        // 고른 자리와 방향은 부드럽게 따라가 화면이 튀지 않는다.
        void PickPinches(Transform ball, Vector3 toCamera, Vector3 right, Vector3 up, float deltaSeconds)
        {
            int chosen = 0;
            int total = BackdropWarpLogic.PinchCount;
            float k = pinchStarted ? 1f - Mathf.Exp(-Mathf.Max(deltaSeconds, 0f) / BackdropWarpLogic.FollowSeconds) : 1f;

            IReadOnlyList<Zero> zeros = finder != null ? finder.Zeros : null;
            if (zeros != null)
            {
                // 카메라 쪽을 가장 많이 향한 것부터 고른다.
                float lastFacing = float.PositiveInfinity;
                while (chosen < total)
                {
                    int best = -1;
                    float bestFacing = float.NegativeInfinity;
                    float bestAngle = 0f;
                    for (int i = 0; i < zeros.Count; i++)
                    {
                        if (zeros[i].index == 0) continue;
                        Vector3 n = ball.TransformDirection(zeros[i].position).normalized;
                        float facing = Vector3.Dot(n, toCamera);
                        if (facing >= lastFacing || facing <= bestFacing) continue;
                        var s = new Vector2(Vector3.Dot(n, right), Vector3.Dot(n, up));
                        if (s.sqrMagnitude < 0.0025f) continue;
                        float angle = Mathf.Atan2(s.y, s.x);
                        if (!FarFromChosen(angle, chosen)) continue;
                        best = i;
                        bestFacing = facing;
                        bestAngle = angle;
                    }
                    if (best < 0) break;
                    lastFacing = bestFacing;
                    SetPinch(chosen++, bestAngle, k);
                }
            }

            while (chosen < total)
            {
                int best = -1;
                float bestLength = 1e-6f;
                for (int i = 0; i < rim.Length; i++)
                {
                    float length = ((Vector2)rim[i]).sqrMagnitude;
                    if (length <= bestLength) continue;
                    if (!FarFromChosen(i * Mathf.PI * 2f / rim.Length, chosen)) continue;
                    best = i;
                    bestLength = length;
                }
                if (best < 0) break;
                SetPinch(chosen++, best * Mathf.PI * 2f / rim.Length, k);
            }

            for (int i = chosen; i < total; i++) shownWeight[i] = Mathf.Lerp(shownWeight[i], 0f, k);
            pinchStarted = true;
        }

        // 이미 고른 집는 점들과 화면 각도로 60도 넘게 떨어졌는지.
        bool FarFromChosen(float angle, int chosen)
        {
            for (int i = 0; i < chosen; i++)
                if (Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, chosenAngles[i] * Mathf.Rad2Deg)) <= 60f) return false;
            return true;
        }

        void SetPinch(int slot, float angle, float k)
        {
            chosenAngles[slot] = angle;
            var radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 direction = BackdropWarpLogic.RimDirection(rim, radial);
            direction = direction.sqrMagnitude > 1e-6f ? direction.normalized : radial;
            shownOffset[slot] = Vector2.Lerp(shownOffset[slot], radial * PinchRadius, k);
            shownDirection[slot] = Vector2.Lerp(shownDirection[slot], direction, k);
            shownWeight[slot] = Mathf.Lerp(shownWeight[slot], 1f, k);
        }
    }
}
