// 별똥별 숨은 완화. 미니게임에서 시간이 다 되어(60초) 질 때마다, 별똥별이 오는 간격의 하한과 상한 둘 다에 같은 배수를 곱해 별똥별이 덜 자주 오게 한다.
// 바탕값(meteorIntervalSeconds와 그 하한, 상한의 처음 값)은 바꾸지 않고, 그 위에 곱하는 덧층이다. 배수 = meteorEasingStep ^ min(진 횟수, meteorEasingMaxLosses).
// 화면의 시간, 시간 막대, 숫자는 그대로이고 플레이어에게 알리지 않는다.
// 진 횟수는 이어하기 저장(vn.progress)과 따로, PlayerPrefs의 정수 하나(LossesKey)에 둔다. 게임 오버마다 하나 올리고(PlayerHealth),
// '처음부터'로 새 게임을 시작할 때만 0으로 되돌린다(VnMainMenu.StartNew). 이어하기와 게임을 껐다 켠 뒤의 이어하기에서는 그대로 읽는다.
// 지금 간격은 무작위 폭 없이 meteorIntervalSeconds 하나라 하한과 상한이 같다(둘 다 그 값). 셈은 하한과 상한을 따로 받아 둘 다에 곱한다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class MeteorEasing
    {
        /// <summary>진 횟수를 두는 PlayerPrefs의 열쇠.</summary>
        public const string LossesKey = "hairyball.meteorEasing.losses";

        /// <summary>진 횟수 losses에서의 배수: step ^ min(losses, maxLosses). 0번이면 1. 음수 횟수는 0으로 본다.</summary>
        public static float Multiplier(int losses, float step, int maxLosses)
        {
            int n = Mathf.Clamp(losses, 0, Mathf.Max(0, maxLosses));
            return Mathf.Pow(Mathf.Max(step, 0f), n);
        }

        /// <summary>설정의 배수와 상한 횟수로 진 횟수 losses의 배수. 설정이 없으면 1.</summary>
        public static float Multiplier(int losses, HairyBallSettings settings)
        {
            if (settings == null) return 1f;
            return Multiplier(losses, settings.meteorEasingStep, settings.meteorEasingMaxLosses);
        }

        /// <summary>바탕 하한 baseLow와 상한 baseHigh 둘 다에 진 횟수의 배수를 곱한 하한과 상한.</summary>
        public static void Bounds(float baseLow, float baseHigh, int losses, float step, int maxLosses, out float low, out float high)
        {
            float m = Multiplier(losses, step, maxLosses);
            low = baseLow * m;
            high = baseHigh * m;
        }

        /// <summary>설정의 바탕 간격(meteorIntervalSeconds, 하한과 상한이 같다)에 진 횟수의 배수를 곱한 하한과 상한.</summary>
        public static void Bounds(HairyBallSettings settings, int losses, out float low, out float high)
        {
            if (settings == null) { low = high = 0f; return; }
            Bounds(settings.meteorIntervalSeconds, settings.meteorIntervalSeconds, losses, settings.meteorEasingStep, settings.meteorEasingMaxLosses, out low, out high);
        }

        /// <summary>저장된 진 횟수. 없으면 0.</summary>
        public static int Losses => Mathf.Max(0, PlayerPrefs.GetInt(LossesKey, 0));

        /// <summary>한 번 졌다. 진 횟수를 하나 올려 적는다.</summary>
        public static void AddLoss()
        {
            PlayerPrefs.SetInt(LossesKey, Losses + 1);
            PlayerPrefs.Save();
        }

        /// <summary>'처음부터' 새 게임. 진 횟수를 0으로 되돌린다.</summary>
        public static void Reset()
        {
            PlayerPrefs.DeleteKey(LossesKey);
            PlayerPrefs.Save();
        }
    }
}
