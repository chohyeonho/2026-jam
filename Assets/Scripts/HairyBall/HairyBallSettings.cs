// 털난 공 한 판의 값(털 수와 크기, 붓, 아이코스피어 세분, 영점 찾기 깊이)을 한 에셋에 모은다.
// 씬의 스크립트들은 이 값을 읽기만 한다. 길이와 붓 반지름은 구 반지름 1을 기준으로 한다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    [CreateAssetMenu(fileName = "HairyBallSettings", menuName = "BeforeJam/Hairy Ball Settings")]
    public class HairyBallSettings : ScriptableObject
    {
        [Header("털")]
        [Min(1)] public int hairCount = 1500;
        [Min(0f)] public float hairLength = 0.12f;
        [Min(0f)] public float hairWidth = 0.01f;

        [Header("붓 (구 반지름 1 기준, 각거리 라디안)")]
        [Min(0.01f)] public float brushRadius = 0.35f;
        [Range(0f, 1f)] public float brushStrength = 0.6f;

        [Header("벡터장")]
        [Range(0, 6)] public int icosphereSubdivisions = 3;
        [Tooltip("처음 장 Cross(축, 법선)의 축. 아이코스피어 꼭짓점이나 모서리 위에 영점이 오지 않게 기울인다.")]
        public Vector3 fieldAxis = new Vector3(0.3f, 1f, 0.2f).normalized;

        [Header("영점 찾기")]
        [Min(1)] public int boundarySamplesPerEdge = 4;
        [Range(0, 8)] public int refineDepth = 4;
        [Tooltip("정점 벡터 평균 길이에 대한 비율. 이보다 짧은 샘플이 둘레에 있으면 그 조각을 더 나눠 본다.")]
        [Min(0f)] public float smallVectorThreshold = 0.05f;

        [Header("꼬리 목표")]
        [Tooltip("꼬리 자리. 구 중심에서 본 방향(장의 로컬 좌표). 처음 장의 영점(fieldAxis 두 끝)과 겹치지 않게 둔다.")]
        public Vector3 tailDirection = new Vector3(0f, -0.2f, -1f).normalized;
        [Tooltip("영점이 꼬리 방향에서 이 각도(도) 안에 들면 닿은 것으로 본다. 모든 영점이 닿으면 정리 끝이다.")]
        [Range(1f, 90f)] public float goalRadiusDegrees = 15f;
        [Tooltip("정리가 끝났을 때 꼬리 둘레 털 길이에 곱하는 배율. 진척에 따라 1에서 이 값으로 늘어난다.")]
        [Min(1f)] public float tailBulge = 2f;
        [Tooltip("털이 부푸는 꼬리 둘레의 각도(도). 꼬리에서 멀수록 덜 부푼다.")]
        [Range(1f, 180f)] public float tailRadiusDegrees = 35f;
    }
}
