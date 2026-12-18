using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.VN
{
    /// <summary>
    /// 선택지 저장점. 선택지 창이 뜨는 순간 VnChoiceWatch가 적고, 메인화면의 '이어하기'가 그 선택지 화면으로 돌아갈 때 읽는다.
    /// 담는 것: 노드, 그 노드가 시작할 때의 변수, 그 노드 안에서 앞서 고른 선택지, 몇 번째 선택지인지, 선택지 앞까지 온 대사 줄 수와 마지막 줄,
    /// 그리고 그때의 배경, 초상(올라온 차례대로), 배경음. PlayerPrefs의 글 하나(JSON)로 둔다.
    /// 진행 저장(VnContinue)과는 더 나중 것이 이긴다: 진행 저장이 적히면 이것을 지우고, 이것이 적히면 이것이 이어하기 자리다.
    /// </summary>
    public static class VnChoiceSave
    {
        /// <summary>PlayerPrefs의 열쇠.</summary>
        public const string Key = "vn.choice";

        /// <summary>이어하기가 저장점까지 대본을 빨리 넘기는 중이면 참. 이때 무대의 명령은 아무것도 하지 않는다.</summary>
        public static bool Replaying { get; internal set; }

        public static bool HasSave => Load() != null;

        public static VnChoicePoint Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                VnChoicePoint point = JsonUtility.FromJson<VnChoicePoint>(json);
                return point != null && !string.IsNullOrEmpty(point.node) ? point : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static void Save(VnChoicePoint point)
        {
            if (point == null || string.IsNullOrEmpty(point.node)) return;
            // 이 선택지가 가장 최근 자리다. 그 앞에 남은 메인화면으로 나간 자리(앞 판의 것일 수 있다)는 지운다.
            PlayerPrefs.DeleteKey(VnContinue.SpotKey);
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(point));
            PlayerPrefs.Save();
        }

        public static void Clear()
        {
            if (!PlayerPrefs.HasKey(Key)) return;
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }

    /// <summary>선택지 저장점 하나.</summary>
    [Serializable]
    public sealed class VnChoicePoint
    {
        public string node;
        // 이 노드 안에서 몇 번째 선택지 창인가(0부터). 앞의 것들에서 고른 선택지의 번호가 picks에 있다(모르면 빈 글).
        public int optionIndex;
        public List<string> picks = new List<string>();
        // 노드가 시작한 뒤 선택지 앞까지 온 대사 줄 수와 그 마지막 줄의 번호.
        public int lineCount;
        public string lineId;

        // 노드가 시작할 때의 변수.
        public List<string> floatNames = new List<string>();
        public List<float> floatValues = new List<float>();
        public List<string> stringNames = new List<string>();
        public List<string> stringValues = new List<string>();
        public List<string> boolNames = new List<string>();
        public List<bool> boolValues = new List<bool>();

        // 그때의 배경, 초상(올라온 차례대로), 배경음('-'이면 멈춤, 비었으면 기본 배경음).
        public string background;
        public List<string> portraitWho = new List<string>();
        public List<string> portraitState = new List<string>();
        public string bgm;
    }
}
