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
        [Tooltip("튀어나온 곳마다 한 뿌리에서 솟는 올 수. 긴 올 하나와 양옆의 짧은 올들이 한쪽으로 함께 기운다. 다섯을 넘는 값은 다섯으로 그린다. 너무 느슨 1(삐친 올 하나라 눈에 안 띈다), 너무 빡빡 5보다 큰 값(더 늘지 않는다), 중간 5(긴 올 하나와 짧은 올 넷).")]
        [Range(0, 12)] public int spikeStrandCount = 5;
        [Tooltip("솟는 가닥 길이 배율(가닥 기본 길이에 곱한다). 솟는 털은 둘레 털보다 길다. 곱한 길이는 0.13(HairSpikeLogic.MaxLength)을 넘지 않고, 가닥 기본 길이의 1.25배보다 짧아지지도 않는다. 너무 느슨 1.2(둘레 털에 묻힌다), 너무 빡빡 3(한도에 걸려 더 길어지지 않는다), 중간 1.7(가닥 기본 길이 0.075에서 0.13쯤).")]
        [Min(1f)] public float spikeLengthScale = 1.7f;
        [Tooltip("이제 쓰지 않는다. 솟는 올은 사방으로 벌어지지 않고 한쪽으로 함께 기운다(기울기와 벌어짐은 HairSpikeLogic.TuftTilt, TuftSpread). 에셋에 값이 남아 있어 칸만 둔다.")]
        [Range(0f, 1.5f)] public float spikeFan = 0.45f;
        [Tooltip("솟는 가닥 뿌리 너비(구 반지름 1 기준). 너무 느슨 0.018(144칸에서 반 칸이라 끊긴다), 너무 빡빡 0.06(올이 붙어 판 하나), 중간 0.035(약 한 칸).")]
        [Min(0f)] public float spikeWidth = 0.035f;
        [Tooltip("털이 퍼지거나 모여 솟는 곳 둘레(swirlRadiusDegrees 안) 털의 색 띠를 어두운 쪽(A13F50, 653149)으로 미는 값. 그 곳 한가운데에서 이 값만큼, 반경 끝에서 0만큼 민다. 0.12쯤이 한 띠다. 지금은 0이다: 털 가운데 어두운 덩어리로 보여서 껐고, 뭉친 곳은 느낌표 하나가 알린다. 0(어둡게 밀지 않는다), 0.12(한 띠), 0.3(두 띠 반, 어두운 얼룩이 도장처럼 찍힌다).")]
        [Range(0f, 0.6f)] public float spikeDarken = 0f;

        [Header("털 모습 재질")]
        [Tooltip("공 몸(Body)에 실행 때 입히는 바탕 털 재질(빛 띠 다섯 색과 작은 점, 짧은 획). 비우면 장면의 재질을 그대로 둔다.")]
        public Material bodyMaterial;
        [Tooltip("털 가닥 재질(정점 값으로 빛 띠를 고른다). 비우면 HairRenderer의 hairMaterial을 쓴다.")]
        public Material furMaterial;

        [Header("배경 (방 그림)")]
        [Tooltip("방 그림 배경을 켠다. 끄면 카메라 단색 배경만 보인다.")]
        public bool backdropEnabled = true;
        [Tooltip("배경으로 까는 방 그림(색 그림). 그림의 색을 그대로 낸다. 비우면 배경 판을 만들지 않는다.")]
        public Texture2D backdropTexture;
        [Tooltip("배경 판의 재질(그림 한 장을 _MainTex 칸으로 읽는다). 실행 때 복사해 쓴다. 비우면 BeforeJam/HairyBall/Backdrop 셰이더를 찾아 쓴다.")]
        public Material backdropMaterial;
        [Tooltip("그림 밖으로 남는 곳(화면이 그림보다 넓을 때의 좌우)을 채우는 색. 그림 둘레의 어두운 회색(2B2A30쯤)에 맞춰 두면 그림과 이어져 보인다. 방 그림이 보이는 몫을 줄이면 그림도 이 색으로 덮인다.")]
        public Color backdropDarkColor = new Color(0.169f, 0.165f, 0.188f, 1f);
        [Tooltip("방 그림이 보이는 몫 0~1. 0이면 그림이 안 보이고 1이면 그림 색 그대로다. 너무 느슨 0.4(방이 거의 안 보인다), 너무 빡빡 없음(1이 끝), 중간 1.")]
        [Range(0f, 1f)] public float backdropStrength = 1f;
        [Tooltip("화면에 남는 곳이 있을 때 그림을 어디에 둘지(0~1). 가로 0 왼쪽 ~ 1 오른쪽, 세로 0 아래 ~ 1 위. (0.5, 0.5)는 한가운데다. 그림은 늘이지 않고 화면 안에 다 들어오게 놓여, 1920x1080에서는 그림의 세로가 화면 세로를 채우고 좌우가 15%쯤씩 남는다.")]
        public Vector2 backdropAnchor = new Vector2(0.5f, 0.5f);
        [Tooltip("배경 판이 카메라에서 떨어진 거리. 공과 바닥 줄보다 멀어야 한다. 카메라의 먼 절단면의 0.9배를 넘지 않게 잘린다.")]
        [Min(0.1f)] public float backdropDistance = 20f;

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
        [Tooltip("빗는 동안(왼쪽 단추로 공 위를 끄는 동안) 고양이 얼굴의 눈이 나른한 꼴이 되고, 빗기를 멈춘 뒤 이 시간(초)이 지나면 평소 눈으로 돌아온다. 0이면 멈추자마자 돌아온다. 너무 느슨 1.5(뗀 뒤에도 한참 나른해 굳어 보인다), 너무 빡빡 0(끌다 잠깐 공 밖으로 나가도 눈이 깜박인다), 중간 0.3.")]
        [Range(0f, 3f)] public float combFaceHoldSeconds = 0.3f;

        [Header("빗질이 둘레 털을 미는 것")]
        [Tooltip("켜면 빗이 민 털이 빗 자리 앞쪽과 양옆으로 밀려, 그곳의 털이 옆으로 갈라지고 서서 흐트러진다. 끄면 빗 자리의 털만 눕는다.")]
        public bool combSpill = true;
        [Tooltip("흐트러짐이 닿는 거리. 빗 자리 한가운데에서 잰 각거리이고 붓 반지름에 대한 배수다. 1이면 붓 안쪽 가장자리만 흐트러진다. 너무 느슨 1.1(띠가 얇아 잘 안 보인다), 너무 빡빡 2.5(빗 한 번에 공 넓은 곳이 흐트러져 끝내기 어렵다), 중간 1.5.")]
        [Range(1f, 3f)] public float combSpillReach = 1.5f;
        [Tooltip("흐트러뜨리는 세기 0~1. 빗 가장자리 바로 앞의 털이 빗질 한 걸음에 이만큼 옆으로 섞인다. 붓 세기(brushStrength)의 절반쯤에서 시작한다. 너무 느슨 0.1(빗는 차례가 뜻이 없다), 너무 빡빡 0.6(앞쪽 털이 한 번에 뒤집혀 어디서 빗어도 끝내기 어렵다), 중간 0.3.")]
        [Range(0f, 1f)] public float combSpillStrength = 0.3f;
        [Tooltip("양옆이 받는 세기를 앞쪽에 대한 비율로 둔다 0~1. 0이면 바로 앞만, 1이면 양옆도 앞쪽만큼 흐트러진다. 뒤쪽은 늘 0이다. 너무 느슨 0.1(빗 지나간 길 옆에 띠가 안 남는다), 너무 빡빡 1(나란히 빗은 옆 줄이 다 흐트러진다), 중간 0.5.")]
        [Range(0f, 1f)] public float combSpillSideRatio = 0.5f;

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
        [Tooltip("켜면 털을 모을 곳(꼬리 자리, 동그라미)이 늘 얼굴의 정반대편(BallFaceLogic.TailDirection)이고 아래 tailDirection 칸은 쓰이지 않는다. 얼굴이 붙는 공 씬(HairyBallSandbox, BallCatSandbox)은 켜 둔다. 얼굴 겹이 없는 고양이 씬은 HairSurface가 복사본에서 끈다.")]
        public bool tailOppositeFace = true;
        [Tooltip("tailOppositeFace가 켜져 있으면 쓰이지 않는다(꼬리 자리는 얼굴의 정반대다). 꺼져 있을 때의 꼬리 자리. 구 중심에서 본 방향(장의 로컬 좌표). 처음 장의 영점(fieldAxis 두 끝)과 겹치지 않게 둔다.")]
        public Vector3 tailDirection = new Vector3(0f, -0.2f, -1f).normalized;
        [Tooltip("꼬리 자리 둘레 이 각도(도) 안에서는 빗질이 goalHoldFactor만큼 덜 먹는다. 정리 끝 판정에는 쓰지 않는다(판정은 아래 구역 값들이다).")]
        [Range(1f, 90f)] public float goalRadiusDegrees = 15f;
        [Tooltip("맞는 털의 각도(도). 한 점의 털 방향이 그 점에서 꼬리 자리로 가는 겉면 위 방향과 이 각도 안이면 꼬리 쪽으로 빗은 털로 센다. 너무 느슨 80(옆으로 빗어도 맞는다), 너무 빡빡 15(정확히 꼬리 쪽으로 빗어야만 맞는다), 중간 45.")]
        [Range(1f, 90f)] public float gatherAngleDegrees = 45f;
        [Tooltip("공 겉을 나누는 구역 수. 구역은 넓이가 비슷하고, 모든 구역이 빗어져야 정리가 끝난다. 너무 느슨 6(구역이 커서 반쯤 빗다 만 면이 있어도 끝난다), 너무 빡빡 80(구역이 붓보다 작아 손바닥만 한 빈 곳도 남기면 안 된다), 중간 24.")]
        [Range(1, 120)] public int gatherRegionCount = 24;
        [Tooltip("구역이 빗어졌다고 보는 맞는 털의 비율 0~1. 구역마다 이 비율을 넘어야 한다. 달성도는 구역마다 비율을 이 값에서 자른 평균이다. 너무 느슨 0.35(대충 훑어도 끝난다), 너무 빡빡 0.9(한 올도 빠짐없이 빗어야 한다), 중간 0.6.")]
        [Range(0.05f, 1f)] public float gatherRegionShare = 0.6f;
        [Tooltip("꼬리 자리 바로 위와 그 정반대 점 둘레 이 각도(도) 안의 털은 어느 구역에도 세지 않는다. 거기서는 꼬리로 가는 방향이 뚜렷하지 않다. 너무 느슨 30(꼬리 둘레를 빗지 않아도 된다), 너무 빡빡 2(꼬리 바로 위 한 점까지 방향을 맞춰야 한다), 중간 12.")]
        [Range(0f, 45f)] public float gatherPoleDegrees = 12f;
        [Tooltip("털이 누워 있다고 보는 가장 짧은 길이(장 벡터 평균 길이에 대한 비율). 이보다 짧은 점(털이 솟는 곳)은 맞지 않는 털로 센다. 너무 느슨 0.01(솟은 털도 방향만 맞으면 센다), 너무 빡빡 0.6(조금만 짧아도 안 센다), 중간 0.1.")]
        [Range(0f, 1f)] public float gatherMinLength = 0.1f;
        [Tooltip("꼬리 목표 반경 안에서 빗질과 끌기의 효과를 줄이는 몫 0~1. 들어온 털이 뾰족하게 솟는 지점이 쉽게 빠져나가지 않게 한다. 너무 느슨 0.2(살짝 빗어도 빠져나간다), 너무 빡빡 0.95(목표 안 털이 거의 안 움직여 둘째 지점을 넣을 때 막힌 듯하다), 중간 0.6.")]
        [Range(0f, 1f)] public float goalHoldFactor = 0.6f;
        [Tooltip("정리가 끝났을 때 꼬리 둘레 털 길이에 곱하는 배율. 진척에 따라 1에서 이 값으로 늘어난다.")]
        [Min(1f)] public float tailBulge = 2f;
        [Tooltip("털이 부푸는 꼬리 둘레의 각도(도). 꼬리에서 멀수록 덜 부푼다.")]
        [Range(1f, 180f)] public float tailRadiusDegrees = 35f;
        [Tooltip("날것 진행률(구역마다 꼬리 쪽으로 빗은 정도 0~1)이 이 값에 닿으면 100%로 보이고 클리어다. 화면의 '꼬리 N%', 꼬리 길이, 왜곡 곡선은 날것을 이 값으로 나눠 0~1로 자른 값을 쓴다. 기준을 못 넘은 구역이 남아 있어도 끝난다. 너무 느슨 0.6(반쯤 빗고 끝난다), 너무 빡빡 1(모든 구역이 기준을 넘어야 해 사람이 끝내기 어렵다), 중간 0.9.")]
        [Range(0.1f, 1f)] public float clearAtAchievement = 0.9f;
        [Tooltip("진행률 가중치의 지수. 보이는 진행률 = (날것 / clearAtAchievement)의 이 값 제곱이다. 0은 0, 100은 100 그대로이고 클리어가 되는 때도 그대로다. 빗기 시작하면 금방 오르고 뒤가 느린 것을 펴서, 빗은 양에 대해 거의 곧은 선으로 오르게 한다. 너무 느슨 1(가중치 없음: 금방 60~80%에 닿고 그 뒤가 느리다), 너무 빡빡 4(한참 빗어도 숫자가 낮다가 끝에서 한꺼번에 오른다), 중간 1.75(봇이 한 판 빗은 곡선에 맞춘 값).")]
        [Range(1f, 6f)] public float progressWeightPower = 1.75f;

        [Header("공간의 왜곡과 시간 제한 (처음 빗은 뒤 시간이 흐른다. 다 되면 게임오버)")]
        [Tooltip("공간의 왜곡과 시간 제한을 쓸지. 끄면 왜곡 값이 0이고 시간이 흐르지 않고 막대도 뜨지 않는다.")]
        public bool warpHealthEnabled = true;
        [Tooltip("시간 제한(초). 처음 공을 빗은 순간부터 흐르고, 다 되면 게임오버다. 정리가 끝나면 멈춘다. 화면 오른쪽 위 'TIME' 막대가 이 시간에 걸쳐 고르게 줄어든다.")]
        [Min(1f)] public float timeLimitSeconds = 60f;
        [Tooltip("남은 시간이 이 초 이하가 되면 '시간' 막대가 붉게 물들었다 돌아오기를 되풀이하며 서두르라고 알린다. 0이면 알리지 않는다.")]
        [Min(0f)] public float timeWarnSeconds = 10f;
        [Tooltip("알리는 동안 초당 깜빡이는 횟수.")]
        [Min(0.1f)] public float timeWarnBlinkHz = 1f;
        [Tooltip("남은 시간이 이 초 이하면 더 빠르게 깜빡인다(timeWarnFastBlinkHz).")]
        [Min(0f)] public float timeWarnFastSeconds = 3f;
        [Tooltip("막바지에 초당 깜빡이는 횟수.")]
        [Min(0.1f)] public float timeWarnFastBlinkHz = 2f;
        [Tooltip("가장 붉을 때 막대가 커지는 몫(0.1이면 1.1배). 색과 함께 부드럽게 오간다. 0이면 크기는 그대로다.")]
        [Range(0f, 0.5f)] public float timeWarnPulse = 0f;
        [Tooltip("남은 시간의 몫이 이 값 아래면 'TIME' 막대의 채움이 노랑이다(위면 초록).")]
        [Range(0f, 1f)] public float timeBarYellowBelow = 0.5f;
        [Tooltip("남은 시간의 몫이 이 값 아래면 'TIME' 막대의 채움이 빨강이다.")]
        [Range(0f, 1f)] public float timeBarRedBelow = 0.2f;
        [Tooltip("'TIME' 막대의 흰 채움 그림에 곱하는 초록(skim 본보기 초록 채움의 가운데 색).")]
        public Color timeBarGreen = new Color32(0xA6, 0xFF, 0x00, 0xFF);
        [Tooltip("'TIME' 막대의 흰 채움 그림에 곱하는 노랑(skim 본보기 노랑 채움의 가운데 색).")]
        public Color timeBarYellow = new Color32(0xFF, 0xCC, 0x00, 0xFF);
        [Tooltip("'TIME' 막대의 흰 채움 그림에 곱하는 빨강(skim 본보기 빨강 채움의 가운데 색).")]
        public Color timeBarRed = new Color32(0xFA, 0x55, 0x55, 0xFF);
        [Tooltip("'TIME' 막대 흰 채움 그림(time_bar_fill_white)의 바탕 밝기 0~1. 그림의 바탕은 205 회색이라 205/255(약 0.804)다. 실행 때 채움 그림을 이 값으로 나눠 바탕을 흰색으로 읽고, 이보다 밝은 광택 빗금만 흰 덧칠로 따로 얹는다. 그래서 화면에 보이는 채움 색이 위 세 색과 같다. 1이면 나누지 않아 예전처럼 약 20% 어둡다. 채움 그림의 바탕이 바뀌면 이 값도 그 밝기로 맞춘다.")]
        [Range(0.01f, 1f)] public float timeBarFillBase = 205f / 255f;
        [Tooltip("이제 쓰지 않는다(체력은 시간 제한 timeLimitSeconds로 바뀌었다). 에셋에 값이 남아 있어 칸만 둔다.")]
        [Min(1f)] public float playerHealthTotal = 100f;
        [Tooltip("이제 쓰지 않는다(일그러짐은 더는 아무것도 깎지 않는다). 에셋에 값이 남아 있어 칸만 둔다.")]
        [Min(0f)] public float warpDrainPerSecond = 2.5f;
        [Tooltip("왜곡 정도의 곡선. 가로는 털이 꼬리를 향해 정돈된 정도(0~1), 세로는 왜곡 정도(0~1). 처음 꼴: 양 끝(0~0.05, 0.95~1)은 안전 구역이라 0, 0.05와 0.95에서 계단, 평평한 단 0.45(0.05~0.3, 0.7~0.95), 0.3에서 둥글게 올라 가운데 0.5에서 꼭대기 1, 0.7까지 둥글게 내려온다. 키를 모두 지우면 처음 꼴로 돌아간다. 털을 건드리기 전과 정리가 끝난 뒤에는 곡선과 상관없이 0이다.")]
        public AnimationCurve warpByProgress = WarpLevelLogic.DefaultCurve();
        [Tooltip("왜곡 값이 바뀔 때 부드럽게 따라가는 시간(초). 0이면 바로 바뀐다(계단에서 화면이 튄다).")]
        [Min(0f)] public float warpFollowSeconds = 0.2f;

        [Header("꼬리 흔들림 (길이가 고정된 스프링 댐퍼 마디 사슬)")]
        [Tooltip("꼬리 마디 수(첫 마디는 공 겉의 바깥 방향에 고정이고 나머지가 흔들린다). 너무 적음 3(꺾인 막대로 보인다), 너무 많음 12(끝이 늦고 로프처럼 흐물거린다), 중간 7.")]
        [Range(2, 16)] public int tailSwayNodes = 7;
        [Tooltip("뿌리 쪽 마디의 고유 진동수(Hz). 쉬는 꼴로 돌아오는 빠르기다. 너무 흐물 3(뿌리부터 늦게 따라온다), 너무 뻣뻣 12(막대처럼 붙어 돈다), 중간 6.5.")]
        [Range(0.5f, 20f)] public float tailSwayRootHz = 6.5f;
        [Tooltip("끝 마디의 고유 진동수(Hz). 마디를 따라 뿌리 쪽 값에서 이 값으로 고르게 바뀐다. 너무 흐물 1.5(끝이 한참 뒤에 온다), 너무 뻣뻣 7(끝이 뿌리와 한 덩어리로 돈다), 중간 3.5.")]
        [Range(0.5f, 20f)] public float tailSwayTipHz = 3.5f;
        [Tooltip("뿌리 쪽 마디의 감쇠비(1이면 반동 없이 멎고, 작을수록 여러 번 출렁인다). 너무 흐물 0.3(여러 번 출렁인다), 너무 뻣뻣 1.2(반동 없이 답답하게 따라온다), 중간 0.75.")]
        [Range(0.05f, 2f)] public float tailSwayRootDamping = 0.75f;
        [Tooltip("끝 마디의 감쇠비. 너무 흐물 0.2(멈춘 뒤 오래 출렁인다), 너무 뻣뻣 1(끝의 반동이 없다), 중간 0.55(한 번 넘어갔다가 가라앉는다).")]
        [Range(0.05f, 2f)] public float tailSwayTipDamping = 0.55f;
        [Tooltip("뿌리 쪽 이웃 마디 사이 각도 제한(도). 넘으면 방향을 제한 안으로 되돌린다. 너무 흐물 40(뿌리부터 접혀 공에 감긴다), 너무 뻣뻣 6(뿌리 쪽이 거의 안 휜다), 중간 18.")]
        [Range(1f, 90f)] public float tailSwayRootLimitDegrees = 18f;
        [Tooltip("끝 쪽 이웃 마디 사이 각도 제한(도). 너무 흐물 60(끝이 접힌다), 너무 뻣뻣 12(끝이 한 덩어리처럼 돈다), 중간 32.")]
        [Range(1f, 90f)] public float tailSwayTipLimitDegrees = 32f;
        [Tooltip("꼬리 셈의 초당 고정 걸음 수. 프레임 빠르기와 상관없이 이 걸음으로만 셈한다. 너무 적음 30(빠른 진동수에서 셈이 거칠다), 너무 많음 480(셈만 는다), 중간 120(한 걸음 1/120초).")]
        [Range(30, 480)] public int tailSwayStepsPerSecond = 120;
        [Tooltip("한 프레임에 밟는 걸음의 한도. 프레임이 끊겨 이보다 밀린 시간은 버린다. 너무 적음 2(30프레임에서 꼬리가 느리게 간다), 너무 많음 32(끊긴 뒤 한꺼번에 셈한다), 중간 8.")]
        [Range(1, 32)] public int tailSwayMaxSteps = 8;

        [Header("배경 일그러짐 (방 그림이 털 방향대로 밀린다)")]
        [Tooltip("방 그림 배경을 털 방향대로 일그러뜨릴지. 끄면 그림이 그대로다. 세기는 공간의 왜곡 정도(warpByProgress 곡선에서 나온 값)와 같고, warpHealthEnabled를 끄면 진행도에서 같은 꼴로 따로 센다. 털을 건드리지 않은 처음에는 전혀 일그러지지 않는다.")]
        public bool backdropWarpEnabled = true;
        [Tooltip("왜곡 값 1에서 공 둘레의 그림을 털 방향 앞뒤로 미는 칸 수(최종 픽셀 한 칸, 화면 세로 240칸 기준). 자리마다 앞으로도 뒤로도 밀려 방이 제자리에서 울퉁불퉁 휜다(공 쪽으로 끌리지 않는다). 세기는 왜곡 값의 제곱근이라 왜곡 값 0.45에서는 이 값의 0.67배다. 너무 느슨 6(나란히 놓고 봐야 안다), 너무 빡빡 24(가구가 뭉개져 안 읽힌다), 중간 16.")]
        [Range(0f, 60f)] public float backdropWarpHairCells = 16f;
        [Tooltip("집는 점 둘(털이 솟는 지점 쪽 윤곽 바깥)이 그림을 털 방향으로 엇갈려 미는 세기의 배수. 1이면 그 점의 양옆을 30칸과 22칸 폭으로 서로 반대로 밀어 그림이 거기서 꺾인다. 그 점으로 조이지는 않는다. 너무 느슨 0.3(꺾인 자리가 안 보인다), 너무 빡빡 2.5(그림이 찢긴 듯 겹친다), 중간 1.")]
        [Range(0f, 3f)] public float backdropWarpPinchScale = 1f;
        [Tooltip("공 중심에서 이 거리(공 반지름 배)까지는 온전히 밀린다. 바깥 거리까지 부드럽게 줄어든다.")]
        [Range(1f, 3f)] public float backdropWarpReachInner = 1.15f;
        [Tooltip("공 중심에서 이 거리(공 반지름 배) 밖은 backdropWarpFarShare 몫만 밀린다. 너무 느슨 1.6(공 바로 옆만 세다), 너무 빡빡 4(화면 전체가 똑같이 밀린다), 중간 2.6.")]
        [Range(1.1f, 5f)] public float backdropWarpReachOuter = 2.6f;
        [Tooltip("닿는 거리 밖(방 가장자리)에 남는 밀림의 몫 0~1. 0이면 가장자리는 그대로고, 1이면 방 전체가 공 둘레만큼 밀린다. 너무 느슨 0.1(벽과 선반이 거의 그대로다), 너무 빡빡 1(가장자리 윤곽이 크게 출렁인다), 중간 0.7(방 전체가 고르게 휜다).")]
        [Range(0f, 1f)] public float backdropWarpFarShare = 0.7f;
        [Tooltip("털 방향과 상관없이 잡음 덩어리만으로 미는 몫(backdropWarpHairCells의 배). 털이 화면에서 짧게 보이는 쪽도 울퉁불퉁하게 일그러진다. 너무 느슨 0.1(털 방향으로만 고르게 휜다), 너무 빡빡 1.2(털 방향이 안 읽힌다), 중간 0.5.")]
        [Range(0f, 2f)] public float backdropWarpNoiseShare = 0.5f;
        [Tooltip("잡음 덩어리가 미는 방향을 트는 가장 큰 각도(도). 클수록 줄이 꺾이고 접힌다. 너무 느슨 10(깔끔하게 휜다), 너무 빡빡 120(방향이 제멋대로다), 중간 50.")]
        [Range(0f, 180f)] public float backdropWarpTurnDegrees = 50f;
        [Tooltip("일그러짐이 시간에 따라 아주 느리게 꿈틀거릴지. 끄면 화면에 고정된다.")]
        public bool backdropWarpWobble = false;
        [Tooltip("꿈틀거리는 빠르기(초당 잡음 간격의 배). 너무 느슨 0.01(멈춘 것 같다), 너무 빡빡 0.5(물결처럼 흐른다), 중간 0.05.")]
        [Range(0f, 1f)] public float backdropWarpWobbleSpeed = 0.05f;
        [Tooltip("밀림을 고르지 않게 하는 잡음 덩어리의 간격(칸). 이 간격의 잔 덩어리에 2.7배 간격의 큰 덩어리가 겹친다. 작을수록 잘게 울퉁불퉁하다. 너무 느슨 48(고르게 밀려 깔끔하게 휜다), 너무 빡빡 4(자글자글한 잡티로 보인다), 중간 16.")]
        [Range(2f, 64f)] public float backdropWarpNoiseCells = 16f;
        [Tooltip("배경 그림만 팔레트 맞춤을 건너뛰고 칸 평균(픽셀화)만 받게 할지. 켜면 그림의 색이 그대로 보인다. 끄면 배경도 털과 같은 14색으로 떨어진다. 칸 안에 공이나 빗이 조금이라도 있으면 그 칸은 늘 팔레트로 간다.")]
        public bool backdropKeepsColor = true;
        [Tooltip("방 그림을 키우는 배율. 1이면 그림이 화면 안에 다 들어오는 크기(16:9 화면에서는 좌우에 어두운 빈 곳이 넓게 남는다)이고, 클수록 그림이 커져 위아래가 잘린다. 가로세로 비율은 늘 지킨다. 너무 느슨 1(좌우가 빈다), 너무 빡빡 2(가구가 화면 밖으로 나간다), 중간 1.5(방의 양쪽 벽 바깥 끝이 화면 양 끝에 닿는다).")]
        [Range(1f, 3f)] public float backdropZoom = 1.5f;
        [Tooltip("키운 방 그림의 세로 자리. 화면 가운데에 오는 그림의 자리를 그림 높이의 몫으로 옮긴다. 양수면 그림의 더 위쪽(문과 뒷벽)이 보이고 음수면 더 아래쪽이 보인다. 그림 밖은 보지 않게 묶인다. 너무 아래 -0.15(뒷벽이 다 잘린다), 너무 위 0.15(앞쪽 가구가 잘린다), 중간 -0.03.")]
        [Range(-0.5f, 0.5f)] public float backdropOffsetY = -0.03f;
        [Tooltip("배경의 색이 일그러짐과 함께 털난 공의 팔레트 쪽으로 넘어갈지. 켜면 왜곡 값 0(진행률 0~5%, 95~100%)에서는 방 그림의 원래 색이고, 왜곡 값이 커질수록 칸마다 원래 색과 팔레트로 맞춘 색(점무늬 디더 포함)을 그 값만큼 섞는다. 끄면 늘 원래 색이다. backdropKeepsColor가 켜져 있을 때만 쓴다.")]
        public bool backdropTintByWarp = true;
        [Tooltip("왜곡 값 1(진행률 50% 쯤)에서 팔레트 색이 섞이는 몫 0~1. 1이면 배경이 온전히 팔레트 색이 된다. 너무 느슨 0.3(색이 거의 안 바뀐다), 너무 빡빡 없음(1이 끝), 중간 0.8(공의 밝은 가장자리가 노란 바닥에 덜 묻히고 벽과 카펫의 분홍이 남는다).")]
        [Range(0f, 1f)] public float backdropTintMax = 0.8f;

        [Header("바닥 줄")]
        [Tooltip("공 아래를 지나는 가로 바닥 줄을 그릴지. 방 그림의 바닥과 어긋나 보여 꺼 둔다. 공 아래 타원 그림자는 이 값과 상관없이 그려진다.")]
        public bool stageFloorLine = false;

        [Header("겉모습 (털 색, 두 색 나눔, 귀 안쪽, 얼굴 꼴, 리본)")]
        [Tooltip("털 색 아홉 가지, 밝은 쪽부터 어두운 쪽으로. 비워 두면(아홉보다 적으면) 셰이더의 주황 여섯 색과 화면 팔레트를 그대로 쓴다(2층 털난 공). 채우면 털과 귀와 꼬리가 이 색을 쓰고 화면 팔레트의 털 색도 이 색으로 바뀐다. 빛 쪽 여섯 띠가 앞의 여섯 색이고, 두 색 나눔의 어두운 쪽은 furSplitBands만큼 뒤의 색을 쓴다.")]
        public Color[] furRamp = new Color[0];
        [Tooltip("배경의 색 변환이 넘어가는 색 띠, 밝은 쪽부터 어두운 쪽으로(많아야 열여섯). 털 색(furRamp)과 따로다. 기본값은 고양이 털의 푸른 보라보다 어둡고 채도가 낮은 자두 빛 보라 일곱 색(6A5876, 5A4866, 4A3A56, 3C2E48, 32243E, 2A1A3A, 1C1228)이라, 진행률 0%에서 방이 어두운 보라로 물들어도 고양이가 묻히지 않는다. 비우면 셰이더에 든 주황 팔레트를 쓴다. 세기는 backdropTintMax 가 정한다.")]
        public Color[] backdropRamp =
        {
            new Color32(0x6A, 0x58, 0x76, 255), new Color32(0x5A, 0x48, 0x66, 255), new Color32(0x4A, 0x3A, 0x56, 255),
            new Color32(0x3C, 0x2E, 0x48, 255), new Color32(0x32, 0x24, 0x3E, 255), new Color32(0x2A, 0x1A, 0x3A, 255),
            new Color32(0x1C, 0x12, 0x28, 255),
        };
        [Tooltip("털을 두 색으로 나눌지(위는 밝은 쪽, 아래는 어두운 쪽). 나눔은 공에 붙어 있어 공을 돌리면 같이 돈다. furRamp가 채워져 있을 때만 먹는다.")]
        public bool furSplit = false;
        [Tooltip("나눔의 높이(공 로컬 y, -1 바닥 ~ 1 꼭대기). 이보다 아래가 어두운 쪽이다. 얼굴(눈 높이 0.12)은 밝은 쪽에, 리본은 경계쯤에 오게 둔다. 너무 느슨 -0.6(어두운 쪽이 바닥에만 남는다), 너무 빡빡 0.3(얼굴이 어두운 쪽에 든다), 중간 -0.12.")]
        [Range(-1f, 1f)] public float furSplitHeight = -0.12f;
        [Tooltip("경계가 울퉁불퉁한 정도(공 로컬 높이로 위아래 이만큼 흔들린다). 너무 느슨 0(자로 그은 줄), 너무 빡빡 0.4(두 색이 얼룩처럼 섞인다), 중간 0.12.")]
        [Range(0f, 0.5f)] public float furSplitBump = 0.12f;
        [Tooltip("울퉁불퉁한 덩어리의 수(공 반지름 하나에 드는 덩어리 수). 너무 느슨 2(크게 한 번 휜 줄), 너무 빡빡 16(자글자글한 톱니), 중간 5.")]
        [Range(1f, 20f)] public float furSplitBumpCells = 5f;
        [Tooltip("어두운 쪽이 밝은 쪽보다 몇 색 뒤(어두운 쪽)를 쓰는지. 너무 느슨 1(두 색으로 안 갈린다), 너무 빡빡 4(어두운 쪽 그늘이 한 색으로 뭉친다), 중간 3.")]
        [Range(0, 4)] public int furSplitBands = 3;
        [Tooltip("귀 안쪽(얼굴 쪽 면)에 분홍 세모를 둘지. 귀를 그리는 씬(BallCat)에서만 먹는다.")]
        public bool earInner = false;
        [Tooltip("귀 안쪽의 색.")]
        public Color earInnerColor = new Color(0.9333f, 0.5882f, 0.7451f, 1f);
        [Tooltip("얼굴 꼴. 끄면 큰 눈(반짝임)과 입과 볼, 켜면 반짝임 없는 작은 세로 타원 눈 둘과 점 하나인 코(입과 볼 없음).")]
        public bool catFace = false;
        [Tooltip("얼굴 밑에 흰 리본을 달지. catFace가 켜져 있을 때만 먹는다. 리본은 얼굴과 같은 틀에 붙어 함께 돌고 함께 숨는다. 털을 빗는 것은 막지 않는다.")]
        public bool ribbon = false;

        [Header("털 꼬리 (꼬리의 굵기 윤곽과 겉의 털 올)")]
        [Tooltip("꼬리 뿌리(공에 붙는 자리)의 굵기 배율(꼬리 반지름에 곱한다). 공의 털이 모여 솟은 것처럼 넓게 퍼진다. 너무 느슨 1(뿌리가 가운데와 같아 대롱이 꽂힌 것 같다), 너무 빡빡 2.4(뿌리가 동그라미 밖으로 넘친다), 중간 1.5.")]
        [Range(0.2f, 3f)] public float tailFurRootWidth = 1.5f;
        [Tooltip("꼬리 가운데의 굵기 배율. 너무 느슨 0.8(가늘어 털 꼬리로 안 보인다), 너무 빡빡 1.8(공만큼 굵은 덩어리), 중간 1.2.")]
        [Range(0.2f, 3f)] public float tailFurMidWidth = 1.2f;
        [Tooltip("꼬리 끝의 굵기 배율. 0이면 뾰족하게 모인다. 너무 느슨 0.6(끝이 둥글게 뭉툭하다), 너무 빡빡 없음(0이 끝), 중간 0.")]
        [Range(0f, 1.5f)] public float tailFurTipWidth = 0f;
        [Tooltip("가장 굵은 가운데의 자리(길이 몫 0 뿌리 ~ 1 끝). 너무 느슨 0.25(뿌리 쪽만 굵고 길게 가늘다), 너무 빡빡 0.75(끝이 뭉툭한 방망이), 중간 0.45.")]
        [Range(0.05f, 0.95f)] public float tailFurMidAt = 0.45f;
        [Tooltip("올 속에 남기는 몸통 대롱의 굵기 몫(윤곽에 대한 비). 올 사이 빈 곳을 메우되 윤곽으로 드러나지 않게 가늘다. 너무 느슨 0.3(올 사이로 뒤가 비친다), 너무 빡빡 0.95(매끈한 대롱이 윤곽으로 드러난다), 중간 0.6.")]
        [Range(0.05f, 1f)] public float tailFurCoreShare = 0.6f;
        [Tooltip("다 자란 꼬리에 서는 올 수. 꼬리가 자라는 만큼 올도 는다. 너무 느슨 150(몸통 대롱이 드러난다), 너무 빡빡 1200(올이 겹쳐 한 덩어리 면), 중간 420.")]
        [Range(0, 2000)] public int tailFurStrandCount = 420;
        [Tooltip("올 길이(구 반지름 1 기준). 가로 240칸 격자에서 0.2는 여덟 칸쯤이다. 너무 느슨 0.08(윤곽이 매끈하다), 너무 빡빡 0.4(꼬리가 솔처럼 뻗친다), 중간 0.2.")]
        [Min(0f)] public float tailFurStrandLength = 0.2f;
        [Tooltip("올 뿌리 너비(구 반지름 1 기준). 너무 느슨 0.015(반 칸이라 끊긴다), 너무 빡빡 0.08(올이 넓적한 판), 중간 0.035(한 칸 남짓).")]
        [Min(0f)] public float tailFurStrandWidth = 0.035f;
        [Tooltip("올이 꼬리 뿌리에서 끝 쪽으로 누운 정도 0~1. 너무 느슨 0.3(올이 곧게 서서 병 닦는 솔 같다), 너무 빡빡 0.95(올이 붙어 윤곽이 매끈하다), 중간 0.7.")]
        [Range(0f, 1f)] public float tailFurLay = 0.7f;
        [Tooltip("들쭉날쭉함 0~1. 올마다 길이, 누운 정도, 옆으로 틀어진 정도가 이만큼 다르다. 올 번호로 정해져 늘 같은 꼴이다. 너무 느슨 0(올이 줄 맞춰 가지런하다), 너무 빡빡 1(헝클어진 덤불), 중간 0.5.")]
        [Range(0f, 1f)] public float tailFurJitter = 0.5f;

        [Header("느낌표가 가리키는 구역")]
        [Tooltip("다음에 빗을 구역(느낌표가 뜨는 곳)은 아직 빗지 않은 구역 가운데 가장 헝클어진(꼬리 쪽을 향한 털의 비율이 가장 낮은) 구역이다. 비율이 가장 낮은 값에서 이 폭 안인 구역들은 비슷하게 헝클어진 것으로 보고, 그 가운데 꼬리 자리에서 가장 먼 구역을 고른다. 너무 느슨 0.6(헝클어진 정도를 안 보고 늘 꼬리에서 먼 곳만 가리킨다), 너무 빡빡 0(털 한 올 차이로 느낌표가 이리저리 옮겨 다닌다), 중간 0.1.")]
        [Range(0f, 1f)] public float gatherTangleTie = 0.1f;

        [Header("빗질 효과 (빗 앞 모서리의 작은 스파크)")]
        [Tooltip("털이 실제로 밀릴 때 빗 앞 모서리(끄는 쪽 앞)에 작은 스파크(pixelfx의 hit-spark)를 낼지. 끄면 내지 않는다. 정리가 끝난 뒤에는 켜져 있어도 내지 않는다.")]
        public bool combSparkEnabled = true;
        [Tooltip("털을 밀면서 빗이 화면에서 이만큼(최종 픽셀 칸, 가로 240칸 기준) 갈 때마다 스파크 하나를 낸다. 너무 느슨 30(공을 가로질러도 한두 번이라 있는 줄 모른다), 너무 빡빡 3(빗 앞이 늘 번쩍여 털이 안 보인다), 중간 10.")]
        [Range(1f, 60f)] public float combSparkEveryCells = 10f;
        [Tooltip("한꺼번에 떠 있을 수 있는 스파크 수. 자리가 차 있으면 새 스파크는 건너뛴다. 너무 느슨 1(빨리 빗으면 띄엄띄엄 빠진다), 너무 빡빡 6(겹쳐 쌓여 털과 느낌표를 가린다), 중간 2.")]
        [Range(0, 8)] public int combSparkMax = 2;
        [Tooltip("스파크 가운데 십자 빛의 굵고 밝은 속의 폭(최종 픽셀 칸). 가는 빛줄기와 튀는 부스러기는 이보다 넓게 퍼지지만 가늘어 칸 평균에 거의 묻힌다. 너무 느슨 4(한두 칸 점이라 안 보인다), 너무 빡빡 24(빗만 한 빛이 털을 덮는다), 중간 10.")]
        [Range(1f, 40f)] public float combSparkCells = 10f;
        [Tooltip("재생할 효과(PixelFxAsset). 비면 스파크를 내지 않는다. 기본은 Assets/ScriptableObjects/Effects/SideScroller/hit-spark.")]
        public Jam.Core.Effects.PixelFxAsset combSparkEffect;
        [Tooltip("효과의 색을 색상환에서 돌리는 각도(도). 원래 주황과 노랑이라 주황 털 위에서 묻히므로 청록 쪽으로 돌린다. 0이면 원래 색이다. 너무 느슨 0(털과 같은 주황이라 안 보인다), 너무 빡빡 없음(-180~180 어느 값이든 색만 달라진다), 중간 160.")]
        [Range(-180f, 180f)] public float combSparkHueShift = 160f;
        [Tooltip("재생 빠르기. 1이면 효과 자신의 길이(0.53초)다. 너무 느슨 0.6(0.9초 동안 남아 빗 뒤에 쌓인다), 너무 빡빡 4(두세 프레임 만에 사라져 깜박임으로만 보인다), 중간 1.5(0.36초).")]
        [Range(0.1f, 6f)] public float combSparkSpeed = 1.5f;

        [Header("꼬리 당기기 (달성도 100% 뒤 왼쪽 끌기로 꼬리를 뽑는다)")]
        [Tooltip("켜면 정리가 끝난 뒤 왼쪽 끌기로 꼬리를 잡아 당길 수 있고, 끝까지 뽑아야 미니게임이 끝난다. 끄면 예전처럼 정리가 끝나고 꼬리가 다 자라면 저절로 끝난다.")]
        public bool tailPullEnabled = true;
        [Tooltip("잡을 수 있는 범위. 꼬리 가운데 선에서 꼬리 굵기의 이 배수 안을 누르면 잡힌다. 너무 느슨 3(꼬리에서 먼 빈 곳을 눌러도 잡힌다), 너무 빡빡 0.5(꼬리 한가운데를 정확히 눌러야 한다), 중간 1.5.")]
        [Range(0.25f, 4f)] public float tailPullGrabScale = 1.5f;
        [Tooltip("끝까지 뽑는 데 드는 끌기 거리(화면 높이에 대한 비율). 꼬리 가운데에서 포인터까지의 거리를 센다(방향은 보지 않는다). 너무 느슨 0.08(살짝 건드려도 뽑힌다), 너무 빡빡 0.6(화면 밖까지 끌어야 한다), 중간 0.25.")]
        [Range(0.02f, 1f)] public float tailPullDistance = 0.45f;
        [Tooltip("끝까지 당겼을 때 꼬리 길이의 배율. 당긴 만큼 1에서 이 값으로 늘어난다. 너무 느슨 1.1(당겨도 늘어나는 것이 안 보인다), 너무 빡빡 2.5(고무줄처럼 늘어나 꼬리로 안 보인다), 중간 1.4.")]
        [Range(1f, 3f)] public float tailPullStretch = 1.4f;
        [Tooltip("뽑기 전에 놓았을 때 꼬리가 제 길이로 되돌아가는 시간(초). 너무 느슨 1(느릿하게 줄어든다), 너무 빡빡 0.05(뚝 끊기듯 돌아간다), 중간 0.25.")]
        [Range(0f, 2f)] public float tailPullReturnSeconds = 0.25f;
        [Tooltip("꼬리를 잡을 수 있음을 알리는 효과를 켠다. 정리가 끝난 뒤 꼬리에서 되풀이해 나오고, 다 뽑는 순간 한 번 크게 터진다.")]
        public bool tailPullEffect = true;
        [Tooltip("꼬리에서 되풀이해 나오는 효과(픽셀 효과 에셋). 비우면 나오지 않는다.")]
        public Jam.Core.Effects.PixelFxAsset tailPullHintEffect;
        [Tooltip("꼬리를 다 뽑는 순간 한 번 터지는 효과(픽셀 효과 에셋). 비우면 나오지 않는다.")]
        public Jam.Core.Effects.PixelFxAsset tailPullBurstEffect;
        [Tooltip("되풀이 효과의 크기(효과 그림 높이, 공 반지름 1 기준 월드 길이). 너무 느슨 0.5(240칸 화면에서 뭉개져 점 몇 개), 너무 빡빡 2.5(공을 덮어 거슬린다), 중간 1.1.")]
        [Range(0.2f, 4f)] public float tailPullHintSize = 1.1f;
        [Tooltip("되풀이 효과의 빠르기(1이 제 빠르기). 너무 느슨 0.3(굼떠서 끊겨 보인다), 너무 빡빡 1.5(번쩍거려 거슬린다), 중간 0.7.")]
        [Range(0.1f, 3f)] public float tailPullHintSpeed = 0.7f;
        [Tooltip("되풀이 효과가 한 번 끝나고 다음에 나오기까지 쉬는 시간(초). 너무 느슨 2(잡을 수 있다는 것을 놓친다), 너무 빡빡 0(쉴 새 없이 번쩍인다), 중간 0.5.")]
        [Range(0f, 5f)] public float tailPullHintPause = 0.5f;
        [Tooltip("다 뽑는 순간 터지는 효과의 크기(효과 그림 높이, 공 반지름 1 기준 월드 길이). 너무 느슨 1(되풀이 효과와 구별이 안 된다), 너무 빡빡 5(화면을 덮는다), 중간 2.6.")]
        [Range(0.2f, 8f)] public float tailPullBurstSize = 2.6f;

        [Header("꼬리 빛 (꼬리를 당길 수 있다는 것을 글자 없이 반짝임과 꼬리 색으로 보인다, TailGlow)")]
        [Tooltip("켜면 꼬리가 다 자란 순간 꼬리가 한 번 반짝이고, 잡기 전까지 꼬리 색이 천천히 밝아졌다 돌아온다. 마우스를 꼬리 위에 올리면 한 단계 더 밝다.")]
        public bool tailGlowEnabled = true;
        [Tooltip("꼬리가 나온 순간의 반짝임 길이(초). 한 번 올랐다 내려온다. 너무 느슨 1(반짝임이 아니라 천천히 밝아진다), 너무 빡빡 0.1(못 보고 지나간다), 중간 0.4.")]
        [Range(0.1f, 1.5f)] public float tailGlowFlashSeconds = 0.4f;
        [Tooltip("반짝임이 가장 밝을 때 꼬리 색을 밝은 쪽으로 미는 양(재질 _BandShift에서 빼는 값, 0.12쯤이 띠 한 단계). 너무 느슨 0.1(밝아진 줄 모른다), 너무 빡빡 1(꼬리가 하얗게 날아간다), 중간 0.5.")]
        [Range(0f, 1f)] public float tailGlowFlashBands = 0.5f;
        [Tooltip("반짝임 때 꼬리 둘레에 한 번 커졌다 사라지는 작은 흰 픽셀 별의 수. 0이면 별 없이 색만 반짝인다. 너무 느슨 0, 너무 빡빡 12(꼬리가 별에 묻힌다), 중간 5.")]
        [Range(0, 12)] public int tailGlowFlashStars = 5;
        [Tooltip("반짝임 별 하나의 가장 큰 크기(공 반지름 1 기준 월드 길이). 너무 느슨 0.08(240칸 화면에서 한 점), 너무 빡빡 0.6(꼬리보다 크다), 중간 0.2.")]
        [Range(0.02f, 1f)] public float tailGlowStarSize = 0.2f;
        [Tooltip("이제 쓰지 않는다. 숨쉬기와 빛 테두리는 tailGlowPulseSeconds 주기로 돈다. 에셋에 값이 남아 있을 수 있어 칸만 둔다. (예전 뜻: 숨쉬기 한 번의 주기(초). 어두운 끝에서 밝아졌다 돌아오는 데 걸린다. 1/3초보다 짧게 두어도 1/3초로 돈다(깜빡임은 1초에 세 번 이하). 너무 느슨 4(멈춘 것처럼 보인다), 너무 빡빡 0.5(깜박거려 거슬린다), 중간 1.6.)")]
        [Range(0.34f, 6f)] public float tailGlowBreathSeconds = 1.6f;
        [Tooltip("숨쉬기가 가장 밝을 때 꼬리 색을 밝은 쪽으로 미는 양(0.12쯤이 띠 한 단계). 너무 느슨 0.05(숨쉬는 줄 모른다), 너무 빡빡 0.5(몸과 다른 색 꼬리가 깜박인다), 중간 0.18.")]
        [Range(0f, 1f)] public float tailGlowBreathBands = 0.18f;
        [Tooltip("마우스가 꼬리 위에 있을 때 숨쉬기 위에 더 미는 양(0.12쯤이 띠 한 단계). 너무 느슨 0.03(올려도 반응이 안 보인다), 너무 빡빡 0.5(반짝임만큼 밝다), 중간 0.14.")]
        [Range(0f, 1f)] public float tailGlowHoverBands = 0.14f;
        [Tooltip("올림과 잡기에서 밝기가 따라가는 시간(초). 값이 뚝 끊겨 바뀌지 않게 한다. 너무 느슨 0.5(올려도 늦게 밝아진다), 너무 빡빡 0(한 프레임에 확 바뀐다), 중간 0.06.")]
        [Range(0f, 0.5f)] public float tailGlowFollowSeconds = 0.06f;
        [Tooltip("다 모인 꼬리의 맥박 한 번의 주기(초). 꼬리 색의 숨쉬기와 꼬리 둘레 빛 테두리가 이 주기로 함께 밝아졌다 어두워진다(이전의 tailGlowBreathSeconds 대신 쓴다). 1/3초보다 짧게 두어도 1/3초로 돈다. 너무 느슨 3(멈춘 것처럼 보인다), 너무 빡빡 0.4(깜박거려 거슬린다), 중간 1.")]
        [Range(0.34f, 6f)] public float tailGlowPulseSeconds = 1f;
        [Tooltip("다 모인 꼬리의 밝은 띠 색(sRGB). 보라 몸통과 다른 따뜻한 분홍빛 금색 쪽이다. 화면 팔레트에 '그 색에 아주 가까운 칸만' 칸으로 들어가므로 몸통 털 색에서 멀게 둔다.")]
        public Color tailGlowLight = new Color(1f, 0.878f, 0.608f, 1f);
        [Tooltip("다 모인 꼬리의 가운데 띠 색(sRGB). 체력 막대의 주황과 같은 금빛 주황이다.")]
        public Color tailGlowMid = new Color(1f, 0.737f, 0.447f, 1f);
        [Tooltip("다 모인 꼬리의 그늘 띠 색(sRGB). 따뜻한 분홍이다.")]
        public Color tailGlowDeep = new Color(0.91f, 0.49f, 0.55f, 1f);
        [Tooltip("꼬리 둘레 빛 테두리의 색(sRGB). 밝은 크림빛 금색이다.")]
        public Color tailGlowRimColor = new Color(1f, 0.96f, 0.84f, 1f);
        [Tooltip("빛 테두리가 가장 얇을 때의 몫(0~1, 화면에서 본 꼬리 옆 끝과 털 올 끝에서 안으로 번지는 몫). 맥박은 이 값과 아래 값 사이를 오간다. 너무 느슨 0(어두운 끝에서 테두리가 사라진다), 너무 빡빡 0.5(늘 두꺼워 맥박이 안 보인다), 중간 0.2.")]
        [Range(0f, 1f)] public float tailGlowRimMin = 0.2f;
        [Tooltip("빛 테두리가 가장 두꺼울 때의 몫(0~1). 너무 느슨 0.25(맥박이 안 보인다), 너무 빡빡 0.9(꼬리 전체가 테두리 색이다), 중간 0.55.")]
        [Range(0f, 1f)] public float tailGlowRimMax = 0.55f;
        [Tooltip("마우스를 꼬리 위에 올렸을 때 빛 테두리에 더하는 몫. 안내창이 떠 있을 때는 더하지 않는다. 너무 느슨 0.03(올려도 모른다), 너무 빡빡 0.5(꼬리가 통째로 테두리 색), 중간 0.15.")]
        [Range(0f, 1f)] public float tailGlowHoverRim = 0.15f;
        [Tooltip("다 모인 꼬리 둘레에서 잡기 전까지 하나씩 반짝이는 작은 별의 수(나온 순간의 별과 같은 별을 쓴다). 0이면 반짝임이 없다. 너무 느슨 0, 너무 빡빡 12(꼬리가 별에 묻힌다), 중간 6.")]
        [Range(0, 12)] public int tailGlowTwinkleStars = 6;
        [Tooltip("반짝임 별 하나가 커졌다 사라지는 한 번의 길이(초). 별마다 때를 엇갈려 하나씩 반짝인다. 1/3초보다 짧게 두어도 1/3초다. 너무 느슨 3(느려 반짝임으로 안 읽힌다), 너무 빡빡 0.34(바글거린다), 중간 0.9.")]
        [Range(0.34f, 4f)] public float tailGlowTwinkleSeconds = 0.9f;
        [Tooltip("반짝임 별 하나의 가장 큰 크기(공 반지름 1 기준 월드 길이). 나온 순간의 별(tailGlowStarSize)보다 작다. 너무 느슨 0.05(한 점도 안 된다), 너무 빡빡 0.3(별이 꼬리를 가린다), 중간 0.13.")]
        [Range(0.02f, 1f)] public float tailGlowTwinkleSize = 0.13f;

        [Header("고양이 커지기 (진행률이 오를수록 카메라가 다가가 고양이만 화면에서 커진다)")]
        [Tooltip("켜면 보이는 진행률이 오를수록 카메라가 공에 다가가 고양이(공, 털, 얼굴, 귀, 꼬리, 느낌표)가 화면에서 커진다. 배경 방, 화면 글, 체력 막대, 빗 그림은 그대로다. 빗이 미는 범위는 공 겉의 각도라 몸 기준으로 그대로다. 끄면 언제나 지금 크기다. 1층 고양이(BallCatSettings)에서만 켠다.")]
        public bool catGrowEnabled = false;
        [Tooltip("진행률 100%에서의 화면 배율(0%가 1배). 1.58이면 공이 화면 높이를 거의 다 채운다. 너무 느슨 1.1(커진 줄 모른다), 너무 빡빡 2.2(공이 화면 밖으로 넘쳐 귀와 꼬리가 잘린다), 중간 1.58.")]
        [Range(1f, 3f)] public float catGrowFullScale = 1.58f;
        [Tooltip("곡선의 가파름. 배율 = 1 + (100%에서의 배율 - 1) x 진행률^이 값. 클수록 처음에는 그대로다가 끝에서 한꺼번에 커진다. 너무 느슨 1(처음부터 고르게 커진다), 너무 빡빡 8(95%까지 거의 그대로다가 마지막에 튄다), 중간 6(50%에서 커질 몫의 2%, 90%에서 53%).")]
        [Range(1f, 8f)] public float catGrowSteepness = 6f;

        [Header("느낌표 (다음에 빗을 자리)")]
        [Tooltip("느낌표가 가리키는 자리가 공 뒤쪽일 때, 화면에서 본 공의 테두리(털 길이까지 든 반지름)에서 느낌표 그림 가운데까지의 거리. 그림 높이에 대한 비율이다. 보이는 면일 때는 쓰지 않는다(그림의 아래 끝이 그 자리에 온다). 너무 느슨 1.5(공에서 떨어져 따로 떠 보인다), 너무 빡빡 0(그림의 절반이 털에 묻힌다), 중간 0.5(그림이 테두리 바로 밖에 붙는다).")]
        [Range(0f, 3f)] public float exclaimRimGap = 0.5f;

        [Header("별똥별 (주기적으로 랜덤한 곳에 떨어져 털이 다시 뭉친다)")]
        [Tooltip("켜면 처음 빗은 뒤부터 주기마다 공의 랜덤한 한 곳(보이는 면이든 뒤쪽이든)에 별똥별이 떨어져 그 둘레 털이 다시 뭉치고 진행률이 내려간다. 정리가 끝나면 더 떨어지지 않는다. 1층 고양이(BallCatSettings)에서만 켠다.")]
        public bool meteorEnabled = false;
        [Tooltip("떨어지는 주기(초). 처음 빗은 뒤 이 시간마다 하나가 날아오기 시작한다. 너무 느슨 20(한 판에 두세 번이라 있는 줄 모른다), 너무 빡빡 3(빗는 것보다 빨리 뭉쳐 끝낼 수 없다), 중간 8.")]
        [Min(0.5f)] public float meteorIntervalSeconds = 8f;
        [Tooltip("숨은 완화: 미니게임에서 시간이 다 되어 질 때마다 별똥별 간격의 하한과 상한 둘 다에 곱하는 배수. 바탕 간격은 그대로 두고 그 위에 곱한다(MeteorEasing). 플레이어에게 알리지 않는다. 1이면 완화가 없다.")]
        [Range(1f, 2f)] public float meteorEasingStep = 1.2f;
        [Tooltip("숨은 완화를 몇 번 진 데까지 쌓는가. 이보다 더 지면 배수가 더 커지지 않는다. 3이면 최대 1.2^3 = 1.728배.")]
        [Range(0, 10)] public int meteorEasingMaxLosses = 3;
        [Tooltip("화면 밖에서 닿을 자리까지 날아오는 시간(초). 어디 떨어질지 보이는 시간이다. 너무 느슨 3(느릿해 긴장이 없다), 너무 빡빡 0.2(어디 떨어지는지 못 본다), 중간 1.")]
        [Range(0.05f, 5f)] public float meteorFlightSeconds = 1f;
        [Tooltip("뭉치는 반지름(닿은 자리에서 잰 각거리, 라디안. 붓 반지름과 같은 단위). 너무 느슨 0.2(붓보다 작아 한 번 빗으면 사라진다), 너무 빡빡 1.2(공의 3분의 1이 한 번에 뭉친다), 중간 0.5.")]
        [Range(0.05f, 2f)] public float meteorRadius = 0.5f;
        [Tooltip("흐트러지는 세기 0~1. 닿은 자리 한가운데의 털이 이만큼, 반지름 끝에서 0만큼 흐트러진다. 너무 느슨 0.3(털이 조금 틀어질 뿐 진행률이 거의 안 내려간다), 너무 빡빡 없음(1이 끝), 중간 0.9.")]
        [Range(0f, 1f)] public float meteorStrength = 0.9f;
        [Tooltip("뽈록: 닿은 자리 털끝이 잠깐 솟는 높이(구 반지름 1 기준). 너무 느슨 0.04(솟은 줄 모른다), 너무 빡빡 0.4(가시처럼 뻗친다), 중간 0.14.")]
        [Range(0f, 0.6f)] public float meteorBumpHeight = 0.14f;
        [Tooltip("뽈록이 부풀었다 가라앉는 데 걸리는 시간(초). 너무 느슨 2(느릿하게 숨 쉬는 것 같다), 너무 빡빡 0.1(깜박임으로만 보인다), 중간 0.3(톡 솟았다 가라앉는다).")]
        [Range(0.05f, 3f)] public float meteorBumpSeconds = 0.3f;
        [Tooltip("뽈록이 솟는 둘레의 반지름(닿은 자리에서 잰 각거리, 라디안). 뭉치는 반지름보다 크면 뭉치는 반지름까지만 솟는다. 0이면 뭉치는 반지름과 같다. 너무 느슨 0.15(털 몇 올만 솟는다), 너무 빡빡 1(공의 위쪽 절반이 통째로 부푼다), 중간 0.45.")]
        [Range(0f, 2f)] public float meteorBumpRadius = 0.45f;
        [Tooltip("엉킨 결: 별똥별로 뭉쳐 아직 빗어 풀지 않은 자리의 털을 엉킨 결로 그리는 둘레의 반지름(닿은 자리에서 잰 각거리, 라디안). 그리는 법만 바꾸고 뭉치는 셈과 진행률에는 들지 않는다. 한가운데에서 가장 엉키고 끝에서 0이다. 뭉치는 반지름보다 크면 뭉치는 반지름까지만 그린다. 0이면 뭉치는 반지름과 같다. 너무 느슨 0.2(털 몇 다발만 엉켜 안 보인다), 너무 빡빡 0.8(공의 한 면이 통째로 엉켜 '그 자리만'으로 안 읽힌다), 중간 0.5.")]
        [Range(0f, 2f)] public float meteorTangleRadius = 0.5f;
        [Tooltip("엉킨 결의 세기 0~1: 털결이 닿은 자리를 도는 소용돌이 쪽으로 도는 몫(다발마다 ±70도 엇갈린다). 너무 느슨 0.3(결이 조금 틀어질 뿐 둘레와 같아 보인다), 너무 빡빡 1(한가운데가 동그란 무늬처럼 반듯하게 돈다), 중간 0.8.")]
        [Range(0f, 1f)] public float meteorTangleSwirl = 0.8f;
        [Tooltip("엉킨 자리에서 다발 둘에 하나가 삐죽 서는 몫 0~1. 너무 느슨 0(누워 있어 결만 다르다), 너무 빡빡 1(가시처럼 곧추선다), 중간 0.55.")]
        [Range(0f, 1f)] public float meteorTangleStand = 0.55f;
        [Tooltip("엉킨 자리 털의 색 띠를 어두운 쪽으로 미는 값(한가운데에서 이만큼, 끝에서 0). 0.12쯤이 한 띠다. 너무 느슨 0(밝기가 둘레와 같다), 너무 빡빡 0.3(어두운 얼룩이 도장처럼 찍힌다), 중간 0.12.")]
        [Range(0f, 0.6f)] public float meteorTangleDarken = 0.12f;
        [Tooltip("빗질로 풀렸다고 보는 각도(도). 별똥별이 흐트러뜨린 털 벡터가 그때보다 이만큼 넘게 돌면 그 털은 풀린 것으로 보고, 그 자리 털 가운데 아직 엉킨 몫만큼 엉킨 결을 그린다. 그리는 데만 쓰고 진행률에는 들지 않는다. 너무 느슨 80(다 빗어도 엉킨 결이 남는다), 너무 빡빡 10(살짝 스치기만 해도 사라진다), 중간 35.")]
        [Range(1f, 180f)] public float meteorTangleCombedDegrees = 35f;
        [Tooltip("날아오는 흰 십자 반짝이(머리)의 한 변(공 반지름 1 기준). 그림은 11칸이라 이 값이 0.31이면 화면의 한 픽셀이 그림 한 칸쯤이다. 뒤따르는 가루도 같은 칸 크기로 그린다. 닿을 때 튀는 작은 별은 이 값을 따르지 않는다. 너무 느슨 0.12(점 두엇으로 뭉개진다), 너무 빡빡 0.8(얼굴만 한 별이 된다), 중간 0.45.")]
        [Range(0.05f, 1.5f)] public float meteorSparkleSize = 0.45f;
        [Tooltip("머리 뒤로 따라오는 가루의 수. 너무 느슨 0(머리만 떨어져 어디서 왔는지 모른다), 너무 빡빡 16(줄기처럼 이어져 불꼬리로 보인다), 중간 6.")]
        [Range(0, 16)] public int meteorDustCount = 6;
        [Tooltip("닿는 순간 가운데에서 잠깐 커졌다 꺼지는 흰 동그란 퐁의 그림 한 변(공 반지름 1 기준. 동그라미의 지름은 이 값의 0.8배쯤이다). 너무 느슨 0.25(밝은 털 위에서 안 읽힌다), 너무 빡빡 1(쾅 하고 터지는 것처럼 세다), 중간 0.42.")]
        [Range(0.05f, 2f)] public float meteorPopSize = 0.42f;
        [Tooltip("닿은 자리에서 바깥으로 튀는 작은 별과 반짝이 조각의 수(번갈아 별, 조각). 너무 느슨 4(몇 개만 튀어 팡 하는 맛이 없다), 너무 빡빡 12(더 많으면 불꽃놀이처럼 세다. 12가 끝), 중간 10.")]
        [Range(0, 12)] public int meteorPopStars = 10;
        [Tooltip("작은 별이 닿은 자리에서 튀어 나가는 거리(공 반지름 1 기준). 너무 느슨 0.2(가운데 별에 겹쳐 안 보인다), 너무 빡빡 1.2(공 밖까지 흩어진다), 중간 0.6.")]
        [Range(0.1f, 2f)] public float meteorPopSpread = 0.6f;
        [Tooltip("닿는 별과 작은 별이 떠 있는 시간(초). 이 안에 칸이 줄어 스러진다. 너무 느슨 1.5(별이 얼굴 앞에 오래 남는다), 너무 빡빡 0.1(깜박임이라 못 본다), 중간 0.45.")]
        [Range(0.05f, 3f)] public float meteorPopSeconds = 0.45f;
        [Tooltip("가운데 흰 동그란 퐁이 떠 있는 시간(초). 작은 동그라미로 떴다가 큰 동그라미가 되고 꺼진다. 0이면 뜨지 않는다. 너무 느슨 0.02(한 프레임도 안 돼 못 본다), 너무 빡빡 0.25(흰 덩어리가 남아 번쩍임처럼 세다), 중간 0.07.")]
        [Range(0f, 0.3f)] public float meteorPopFlashSeconds = 0.07f;
        [Tooltip("흰 고리: 닿는 순간 닿은 자리에서 공 겉에 붙어 커지며 옅어져 사라지는 얇은 흰 픽셀 고리의 끝 크기(닿은 자리에서 잰 각거리, 라디안). 뭉치는 반지름(meteorRadius)보다 크면 뭉치는 반지름까지만 커진다. 너무 느슨 0.2(가운데 퐁에 겹쳐 고리로 안 읽힌다), 너무 빡빡 1.2(공 한 면을 넘어 쾅처럼 세다), 중간 0.6.")]
        [Range(0.05f, 2f)] public float meteorRingRadius = 0.6f;
        [Tooltip("흰 고리가 커지며 옅어져 사라지는 데 걸리는 시간(초). 너무 느슨 1(고리가 오래 남아 시끄럽다), 너무 빡빡 0.15(깜박임이라 못 본다), 중간 0.4.")]
        [Range(0.05f, 2f)] public float meteorRingSeconds = 0.4f;
        [Tooltip("흰 고리를 이루는 흰 점의 수. 점마다 한 칸 흰색에 짙은 보라 테두리다. 너무 느슨 10(고리가 아니라 점 몇 개로 보인다), 너무 빡빡 64(테두리끼리 겹쳐 굵은 띠가 된다), 중간 28.")]
        [Range(6, 64)] public int meteorRingDots = 28;
        [Tooltip("흰 고리가 옅어지는 곡선의 가파름. 진하기 = 1 - (시간 몫)^이 값. 클수록 끝 크기 가까이까지 또렷하다가 마지막에 빨리 옅어진다. 너무 느슨 1(처음부터 고르게 옅어져 커지는 것이 안 읽힌다), 너무 빡빡 10(끝에서 뚝 꺼진다), 중간 4.")]
        [Range(1f, 10f)] public float meteorRingFadePower = 4f;
        [Tooltip("흰 고리가 마디 둘에 하나를 빼어 픽셀로 성기게 스러지기 시작하는 시간 몫(0~1). 1이면 빼지 않는다. 너무 느슨 0.4(커지는 동안 반이 끊겨 보인다), 너무 빡빡 1(빼지 않아 한 번에 꺼진다), 중간 0.8(마지막 20%).")]
        [Range(0f, 1f)] public float meteorRingThinFrom = 0.8f;
        [Tooltip("튀는 별과 조각 셋에 하나꼴로 입히는 아주 연한 노랑. 나머지는 흰색과 아래 분홍이다.")]
        public Color meteorPopYellow = new Color(1f, 0.96f, 0.72f, 1f);
        [Tooltip("튀는 별과 조각 셋에 하나꼴로 입히는 연한 분홍.")]
        public Color meteorPopPink = new Color(1f, 0.84f, 0.92f, 1f);
        [Tooltip("반짝이와 가루, 닿는 별의 색. 흰색이다.")]
        public Color meteorSparkleColor = new Color(1f, 1f, 1f, 1f);
        [Tooltip("반짝이마다 두르는 한 픽셀 테두리의 색. 짙은 보라다. 밝은 털 위에서 흰 별이 읽히게 한다.")]
        public Color meteorOutlineColor = new Color(0.24f, 0.14f, 0.45f, 1f);
        [Tooltip("랜덤의 씨앗. 0이면 판마다 다른 자리에 떨어지고, 0이 아니면 늘 같은 차례로 같은 자리에 떨어진다(확인용).")]
        public int meteorSeed = 0;
        [Tooltip("별똥별이 닿는 순간 고양이 얼굴이 잠깐 짓는 놀란 표정의 꼴. 1은 눈을 꼭 감은 모양(> <), 2는 놀라 동그래진 눈(작은 흰 반짝임)과 작은 입. 볼의 분홍은 어느 쪽이든 그대로다.")]
        [Range(1, 2)] public int meteorFaceStyle = 1;
        [Tooltip("닿는 순간부터 놀란 표정으로 있는 시간(초). 이 뒤에 평소 얼굴로 돌아온다. 닿은 자리가 얼굴이 아니어도, 얼굴이 카메라 반대쪽이어도 센다. 0이면 표정이 바뀌지 않는다. 너무 느슨 2(놀란 채 굳어 보인다), 너무 빡빡 0.1(깜박임이라 못 본다), 중간 0.5.")]
        [Range(0f, 3f)] public float meteorFaceSeconds = 0.5f;

        // 느낌표가 화면 끝에서 잘리는 몫
        [Tooltip("느낌표가 공 뒤쪽을 가리켜 테두리 밖에 뜰 때, 그 자리가 화면 밖이면 그림이 화면 끝 밖으로 잘려도 되는 몫. 그림의 너비(옆 끝)와 높이(위아래 끝)에 대한 비율이다. 같은 방향을 지킨 채 이 몫만 잘리는 자리까지 끌어들이고, 그보다 더 밖으로는 가지 않는다. 너무 느슨 0.8(거의 다 잘려 안 보인다), 너무 빡빡 0(그림 전체가 화면 안에 든다), 중간 0.33(3분의 1이 잘리고 3분의 2가 보인다).")]
        [Range(0f, 1f)] public float exclaimCutShare = 0.33f;
    }
}
