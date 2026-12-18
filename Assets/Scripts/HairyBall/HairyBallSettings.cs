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
    }
}
