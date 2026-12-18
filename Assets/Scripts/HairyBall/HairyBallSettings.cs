// 털난 공 한 판의 값(털 수와 크기, 붓, 아이코스피어 세분, 영점 찾기 깊이)을 한 에셋에 모은다.
// 씬의 스크립트들은 이 값을 읽기만 한다. 길이와 붓 반지름은 구 반지름 1을 기준으로 한다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    [CreateAssetMenu(fileName = "HairyBallSettings", menuName = "BeforeJam/Hairy Ball Settings")]
    public class HairyBallSettings : ScriptableObject
    {
        [Header("털 (털결 다발 층)")]
        [Tooltip("털 다발 수. 다발 하나는 가닥 몇 개가 한 뿌리에서 벡터장 쪽으로 눕는 작은 곡선 묶음이다. 너무 느슨 900(다발 사이로 몸이 비어 보인다), 너무 빡빡 3000(다발끼리 덮여 털결이 안 보이고 다시 셈이 무겁다), 중간 1500.")]
        [Min(1)] public int hairCount = 1500;
        [Tooltip("다발 하나의 가닥 수. 너무 느슨 2(다발이 막대 두 개로 보인다), 너무 빡빡 7(가닥이 뭉쳐 넓적한 판), 중간 4.")]
        [Range(1, 8)] public int strandsPerBundle = 4;
        [Tooltip("가닥 기본 길이(구 반지름 1 기준). 144칸 격자에서 0.16은 4~5칸이다. 너무 느슨 0.1(다발 사이로 몸이 비어 보인다), 너무 빡빡 0.26(털이 겹겹이 덮여 털결이 안 읽힌다), 중간 0.16.")]
        [Min(0f)] public float hairLength = 0.16f;
        [Tooltip("가닥 뿌리 너비(구 반지름 1 기준). 끝으로 갈수록 가늘어진다. 정면 카메라 거리 4, FOV 40도에서 144칸 격자 한 칸은 약 0.036이고 다발 전체 너비(가닥 사이 x (가닥 수-1) + 이 값)가 약 3칸이다. 너무 느슨 0.012(가닥이 끊겨 보인다), 너무 빡빡 0.04(가닥끼리 붙어 막대), 중간 0.022.")]
        [Min(0f)] public float hairWidth = 0.022f;
        [Tooltip("다발 안 가닥 사이 간격(구 반지름 1 기준). 너무 느슨 0.045(가닥이 흩어져 다발로 안 보인다), 너무 빡빡 0.012(가닥이 한 막대로 붙는다), 중간 0.026.")]
        [Min(0f)] public float bundleSpread = 0.026f;
        [Tooltip("가닥 끝이 옆으로 휘는 몫(가닥 길이에 대한 비율). 다발이 같은 쪽으로 휘어 털결이 곡선으로 흐른다. 너무 느슨 0(곧은 막대), 너무 빡빡 0.8(갈고리처럼 말린다), 중간 0.3.")]
        [Range(0f, 1f)] public float strandCurl = 0.3f;

        [Header("솟는 털 (털이 뾰족하게 솟는 지점의 긴 가닥 층)")]
        [Tooltip("지수가 0이 아닌 영점마다 한 점에서 솟는, 둘레 털보다 길고 어두운(#301F32) 가닥 수. 너무 느슨 3(한두 가닥 삐친 털로 보인다), 너무 빡빡 10(검은 덤불), 중간 6.")]
        [Range(0, 12)] public int spikeStrandCount = 6;
        [Tooltip("솟는 가닥 길이 배율(가닥 기본 길이에 곱한다). 솟는 털은 둘레 털보다 길다. 곱한 길이는 0.13(HairSpikeLogic.MaxLength)을 넘지 않고, 가닥 기본 길이의 1.25배보다 짧아지지도 않는다. 너무 느슨 1.2(둘레 털에 묻힌다), 너무 빡빡 3(한도에 걸려 더 길어지지 않는다), 중간 1.7(가닥 기본 길이 0.075에서 0.13쯤).")]
        [Min(1f)] public float spikeLengthScale = 1.7f;
        [Tooltip("솟는 가닥이 바깥쪽 축에서 벌어지는 몫. 너무 느슨 0.9(부채처럼 누워 솟아 보이지 않는다), 너무 빡빡 0.12(가닥이 겹쳐 바늘 하나), 중간 0.45.")]
        [Range(0f, 1.5f)] public float spikeFan = 0.45f;
        [Tooltip("솟는 가닥 뿌리 너비(구 반지름 1 기준). 너무 느슨 0.018(144칸에서 반 칸이라 끊긴다), 너무 빡빡 0.06(검은 판), 중간 0.035(약 한 칸).")]
        [Min(0f)] public float spikeWidth = 0.035f;
        [Tooltip("털이 뾰족하게 솟는 지점 둘레(swirlRadiusDegrees 안) 털의 색 띠를 어두운 쪽(#A13F50, #653149)으로 미는 값. 그 지점 한가운데에서 이 값만큼, 반경 끝에서 0만큼 민다. 0.12쯤이 한 띠다. 너무 느슨 0.05(둘레 털과 색이 같아 솟는 자리가 안 읽힌다), 너무 빡빡 0.5(밝은 쪽에서도 가장 어두운 색 얼룩), 중간 0.3(두 띠 반쯤).")]
        [Range(0f, 0.6f)] public float spikeDarken = 0.3f;

        [Header("털 모습 재질")]
        [Tooltip("공 몸(Body)에 실행 때 입히는 바탕 털 재질(빛 띠 다섯 색과 작은 점, 짧은 획). 비우면 장면의 재질을 그대로 둔다.")]
        public Material bodyMaterial;
        [Tooltip("털 가닥 재질(정점 값으로 빛 띠를 고른다). 비우면 HairRenderer의 hairMaterial을 쓴다.")]
        public Material furMaterial;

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

        [Header("붓 (구 반지름 1 기준, 각거리 라디안)")]
        [Min(0.01f)] public float brushRadius = 0.35f;
        [Range(0f, 1f)] public float brushStrength = 0.6f;

        [Header("털이 뾰족하게 솟는 지점 끌기")]
        [Tooltip("빗질을 털이 뾰족하게 솟는 지점(지수가 0이 아닌 영점)에서 이 각도(도) 안에서 시작하면 그 지점을 잡고 빗질 쪽으로 끈다. 0이면 잡지 않는다. 너무 느슨 25(그 지점 근처 어디를 빗어도 잡혀 보통 빗질을 하기 어렵다), 너무 빡빡 5(그 지점을 정확히 눌러야 잡힌다), 중간 12.")]
        [Range(0f, 60f)] public float grabRadius = 12f;
        [Tooltip("잡은 지점이 빗질을 따라가는 몫 0~1. 빗질 한 번에 손이 옮긴 각도의 이만큼 그 지점과 둘레 장이 옮겨 간다. 너무 느슨 0.3(그 지점이 손을 잘 따라오지 않는다), 너무 빡빡 1(둘레 털이 손에 통째로 붙어 빗는 느낌이 없다), 중간 0.7.")]
        [Range(0f, 1f)] public float grabStrength = 0.7f;
        [Tooltip("끌 때 새 자리 벡터를 다 빼는 가운데의 크기. 붓 반지름에 대한 몫 0~0.95. 그 바깥 고리는 빼는 몫이 0까지 줄어든다. 너무 느슨 0.1(가운데가 아이코스피어 한 칸보다 작아 잡은 지점이 손을 덜 따라온다), 너무 빡빡 0.9(고리가 얇아 붓 가장자리 털이 꺾이고 곁의 다른 지점까지 끌려간다), 중간 0.5.")]
        [Range(0f, 0.95f)] public float grabCoreFraction = 0.5f;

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

        [Header("털 방향대로 휘는 배경")]
        [Tooltip("공 뒤 배경 무늬를 켠다. 끄면 무늬를 그리지 않는다.")]
        public bool warpEnabled = true;
        [Tooltip("휨의 세기. 달성도가 1일 때 공 윤곽 바로 곁의 무늬가 털 방향으로 밀리는 거리(공 반지름 배)다. 달성도 0에서는 이 값의 4분의 1이다. 너무 느슨 0.1(휜 것이 잘 안 보인다), 너무 빡빡 0.8(줄이 접혀 겹치고 눈이 어지럽다), 중간 0.35.")]
        [Range(0f, 1f)] public float warpStrength = 0.35f;
        [Tooltip("닿는 거리. 공 윤곽에서 이만큼(공 반지름 배) 떨어진 곳부터는 무늬가 휘지 않는다. 너무 느슨 0.5(윤곽 곁 좁은 띠만 휜다), 너무 빡빡 3.5(화면 전체가 움직여 어지럽다), 중간 1.6.")]
        [Range(0f, 4f)] public float warpReach = 1.6f;
        [Tooltip("무늬 종류. Digits는 숫자 0과 1의 줄, Grid는 격자 선이다.")]
        public HairWarpPattern warpPattern = HairWarpPattern.Digits;
        [Tooltip("무늬 한 칸의 가로 크기(픽셀 처리 240칸 기준 칸 수). 숫자는 세로가 이 값의 1.5배이고 획 굵기는 이 값의 5분의 1칸이다. 너무 느슨 20(숫자가 열두 개뿐이라 줄로 안 읽힌다), 너무 빡빡 5(획이 한 칸이라 휠 때 깜박이고 털 읽기를 해친다), 중간 10(획 두 칸, 한 줄에 스물네 글자).")]
        [Range(4, 32)] public int warpCellSize = 10;
        [Tooltip("무늬 색. 배경(101325, 1A2035)보다 조금 밝은 남색으로 은은하게 둔다. 바닥 선(2B334D)보다는 어둡다.")]
        public Color warpColor = new Color(0.145f, 0.18f, 0.29f, 1f);
    }
}
