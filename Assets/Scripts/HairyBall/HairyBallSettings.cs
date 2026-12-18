// 털난 공 한 판의 값(털 수와 크기, 붓, 아이코스피어 세분, 영점 찾기 깊이)을 한 에셋에 모은다.
// 씬의 스크립트들은 이 값을 읽기만 한다. 길이와 붓 반지름은 구 반지름 1을 기준으로 한다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    [CreateAssetMenu(fileName = "HairyBallSettings", menuName = "BeforeJam/Hairy Ball Settings")]
    public class HairyBallSettings : ScriptableObject
    {
        [Header("털")]
        [Tooltip("털 수. 너무 느슨 1000(털 사이로 몸통이 비어 보인다), 너무 빡빡 4000(털끼리 뭉쳐 털결이 안 보이고 다시 셈이 무겁다), 중간 2000.")]
        [Min(1)] public int hairCount = 2000;
        [Min(0f)] public float hairLength = 0.12f;
        [Tooltip("털 리본 너비(구 반지름 1 기준). 픽셀화 격자 한 칸보다 굵어야 보인다(정면 카메라 거리 4, FOV 40도에서 0.025는 144칸에 0.9칸, 320칸에 2칸쯤). 너무 느슨 0.01(144칸에서 0.37칸이라 안 보인다), 너무 빡빡 0.05(털이 겹쳐 덩어리로 보인다), 중간 0.025.")]
        [Min(0f)] public float hairWidth = 0.025f;

        [Header("털이 뾰족하게 솟는 지점")]
        [Tooltip("벡터 길이(평균 길이에 대한 비율)가 이보다 짧을수록 털 끝이 법선 쪽으로 일어선다. 0이면 눕기만 한다. 너무 느슨 0.8(털이 뾰족하게 솟는 지점에서 먼 털까지 서서 공이 뻣뻣해 보인다), 너무 빡빡 0.15(그 지점 바로 위 털만 서서 거의 안 보인다), 중간 0.4.")]
        [Range(0f, 2f)] public float standUpLength = 0.4f;
        [Tooltip("털이 뾰족하게 솟는 지점(털난 공 정리의 0, 지수가 0이 아닌 영점) 둘레 이 각도(도) 안의 털을 더 굵고 높게 세운다. 0이면 세우지 않는다. 너무 느슨 12(20가닥 넘게 서서 덩어리로 보인다), 너무 빡빡 4(두세 가닥뿐이라 잘 안 보인다), 중간 7(털 2000개에서 5~10가닥).")]
        [Range(0f, 30f)] public float swirlRadiusDegrees = 7f;
        [Tooltip("털이 뾰족하게 솟는 지점 둘레 털 너비 배율. 너무 느슨 4(솟는 털이 넓적한 판처럼 뭉개진다), 너무 빡빡 1.5(둘레 털과 굵기가 거의 같아 구별되지 않는다), 중간 2.5.")]
        [Min(1f)] public float swirlWidthScale = 2.5f;
        [Tooltip("털이 뾰족하게 솟는 지점 둘레 털 높이(길이) 배율. 너무 느슨 2.5(솟는 털이 공 밖으로 길게 삐져나온다), 너무 빡빡 1.3(다른 털과 높이가 비슷해 솟아 보이지 않는다), 중간 1.8.")]
        [Min(1f)] public float swirlHeightScale = 1.8f;
        [Tooltip("털이 뾰족하게 솟는 지점 둘레 털 끝을 그 지점 위 한 점(꼭짓점) 쪽으로 모으는 몫 0~1. 둘레 털이 꼭짓점으로 모여 원뿔 다발이 된다. 0이면 법선 쪽으로 서기만 한다. 너무 느슨 0.25(둘레 털이 거의 곧게 서서 다발이 아니라 솔처럼 보인다), 너무 빡빡 1(털끝이 한 점에 겹쳐 바늘 하나처럼 가늘어지고 둘레 털이 눕듯 기운다), 중간 0.6.")]
        [Range(0f, 1f)] public float spikeConverge = 0.6f;
        [Tooltip("털이 뾰족하게 솟는 지점(털난 공 정리의 0) 둘레 이 각도(도) 안의 털 끝을 그 지점 위 꼭짓점 쪽으로 모아 다발 안을 채운다. 그 지점 둘레의 선 털이 정면에서 점으로만 보여 생기는 어두운 빈자리를 메운다. swirlRadiusDegrees보다 넓게 둔다. 너무 느슨 40(공의 넓은 판 털이 한 점으로 쏠려 털결이 안 보인다), 너무 빡빡 12(둘레의 선 털이 그대로 남아 정면에서 어두운 빈자리가 보인다), 중간 24.")]
        [Range(0f, 60f)] public float spikeGatherDegrees = 24f;
        [Tooltip("털이 뾰족하게 솟는 지점 바로 위에 바깥쪽 축으로 곧게 솟는 털의 길이 배율. 둘레 털 높이(hairLength x swirlHeightScale)에 곱한다. 너무 느슨 1.1(둘레 털과 높이가 비슷해 끝이 솟아 보이지 않는다), 너무 빡빡 2.2(바늘처럼 공 밖으로 길게 튀어나온다), 중간 1.4.")]
        [Min(1f)] public float spikeLengthScale = 1.4f;

        [Header("붓 (구 반지름 1 기준, 각거리 라디안)")]
        [Min(0.01f)] public float brushRadius = 0.35f;
        [Range(0f, 1f)] public float brushStrength = 0.6f;

        [Header("털이 뾰족하게 솟는 지점 끌기")]
        [Tooltip("빗질을 털이 뾰족하게 솟는 지점(지수가 0이 아닌 영점)에서 이 각도(도) 안에서 시작하면 그 지점을 잡고 빗질 쪽으로 끈다. 0이면 잡지 않는다. 너무 느슨 25(그 지점 근처 어디를 빗어도 잡혀 보통 빗질을 하기 어렵다), 너무 빡빡 5(그 지점을 정확히 눌러야 잡힌다), 중간 12.")]
        [Range(0f, 60f)] public float grabRadius = 12f;
        [Tooltip("잡은 지점이 빗질을 따라가는 세기 0~1. 그 지점 둘레 장을 빗질 쪽으로 옮겨 싣는 몫이다. 너무 느슨 0.3(그 지점이 손을 잘 따라오지 않는다), 너무 빡빡 1(둘레 털이 통째로 옮겨 붙어 빗는 느낌이 없다), 중간 0.7.")]
        [Range(0f, 1f)] public float grabStrength = 0.7f;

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
        [Tooltip("꼬리 목표 반경 안에서 빗질과 끌기의 효과를 줄이는 몫 0~1. 들어온 털이 뾰족하게 솟는 지점이 쉽게 빠져나가지 않게 한다. 너무 느슨 0.2(살짝 빗어도 빠져나간다), 너무 빡빡 0.95(목표 안 털이 거의 안 움직여 둘째 지점을 넣을 때 막힌 듯하다), 중간 0.6.")]
        [Range(0f, 1f)] public float goalHoldFactor = 0.6f;
        [Tooltip("정리가 끝났을 때 꼬리 둘레 털 길이에 곱하는 배율. 진척에 따라 1에서 이 값으로 늘어난다.")]
        [Min(1f)] public float tailBulge = 2f;
        [Tooltip("털이 부푸는 꼬리 둘레의 각도(도). 꼬리에서 멀수록 덜 부푼다.")]
        [Range(1f, 180f)] public float tailRadiusDegrees = 35f;
    }
}
