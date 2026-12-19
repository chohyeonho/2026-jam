using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.VN
{
    /// <summary>
    /// 이어하기 저장점. 선택지 창이 뜨는 순간과 일시정지의 '메인화면'으로 나가는 순간 VnChoiceWatch가 적고,
    /// 메인화면의 '이어하기'가 그 선택지 화면이나 그 대사 줄로 돌아갈 때 읽는다.
    /// 담는 것: 노드, 그 노드가 시작할 때의 변수, 그 노드 안에서 앞서 고른 선택지, 몇 번째 선택지인지, 선택지 앞까지 온 대사 줄 수와 마지막 줄,
    /// 그리고 그때의 배경, 선 인물과 표정(그리고 인물마다의 마지막 표정), 배경음. PlayerPrefs의 글 하나(JSON)로 둔다.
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
                if (point == null || string.IsNullOrEmpty(point.node)) return null;
                // 엔딩 안의 줄로 적힌 저장점(고치기 전에 적힌 것)은 없는 것으로 친다. 이어하기는 진행값(미니게임을 깸)으로 차원문 앞 갈림(ContinueBeforeBranch)에 간다.
                return VnContinue.IsEndingNode(point.node) ? null : point;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static void Save(VnChoicePoint point)
        {
            if (point == null || string.IsNullOrEmpty(point.node)) return;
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
        // 참이면 일시정지의 '메인화면'으로 나간 자리다: 선택지가 아니라 lineCount 번째 대사 줄(그 줄이 보이는 화면)로 돌아간다.
        // 털 빗기 도중 나갔으면 미니게임을 여는 명령 바로 앞의 줄이다. 그 줄을 넘기면 미니게임이 처음부터 다시 열린다.
        public bool atLine;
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

        // 그때의 배경, 그때 선 인물과 표정(아무도 없으면 빈 글), 인물마다 초상 명령으로 마지막에 받은 표정(portraitWho와 portraitState가 짝), 배경음('-'이면 멈춤, 비었으면 기본 배경음).
        public string background;
        public string portraitCurrentWho;
        public string portraitCurrentState;
        public List<string> portraitWho = new List<string>();
        public List<string> portraitState = new List<string>();
        public string bgm;
    }
}
