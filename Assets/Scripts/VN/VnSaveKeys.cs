using UnityEngine;

namespace BeforeJam.VN
{
    /// <summary>
    /// 판 저장 키를 한 곳에 모은 목록. '처음부터'(VnMainMenu.StartNew -> VnContinue.Clear)는 이 목록의 키를 모두 지운다.
    /// 새 판 저장 키가 생기면 Run 에 한 줄만 더한다. 설정 값(소리 크기, 화면)은 판 저장이 아니라서 여기 넣지 않는다.
    /// </summary>
    public static class VnSaveKeys
    {
        /// <summary>별똥별 숨은 완화의 진 횟수. MeteorEasing.LossesKey 와 같은 글이다.</summary>
        public const string MeteorLosses = "hairyball.meteorEasing.losses";

        /// <summary>판 저장 키: 진행값, 이어하기 저장점(선택지와 메인화면으로 나간 줄이 함께 쓴다), 미니게임 명령 바로 앞 대사 줄의 자리, 별똥별 진 횟수.</summary>
        public static readonly string[] Run =
        {
            VnContinue.Key,
            VnChoiceSave.Key,
            VnContinue.BeforeMinigameLineKey,
            MeteorLosses,
        };

        /// <summary>판 저장 키를 모두 지운다.</summary>
        public static void ClearRun()
        {
            foreach (string key in Run) PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }
}
