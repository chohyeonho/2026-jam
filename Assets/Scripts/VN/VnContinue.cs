using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.VN
{
    /// <summary>
    /// 이어하기. 저장은 둘이다.
    /// 하나는 '어디까지 왔는가'(PlayerPrefs의 정수 하나): 미니게임에 닿았지만 아직 못 깼으면 미니게임 진입 직전, 깼으면 갈래 직전에서 불러온다.
    /// 다른 하나는 '그 자리'(Spot, PlayerPrefs의 글 하나): 일시정지의 '메인화면'으로 나가는 순간의 노드, 배경, 인물, 배경음, 변수.
    /// 그 자리가 있으면 이어하기는 그 자리로 가고, 없으면 진행값으로 간다. 어디서 불러올지 정하는 셈(NodeFor)은 순수 함수다.
    /// </summary>
    public static class VnContinue
    {
        /// <summary>PlayerPrefs의 열쇠.</summary>
        public const string Key = "vn.progress";

        /// <summary>그 자리를 적는 PlayerPrefs의 열쇠.</summary>
        public const string SpotKey = "vn.spot";

        /// <summary>저장된 것이 없다. 이어할 것이 없다.</summary>
        public const int None = 0;

        /// <summary>미니게임에 닿았다(아직 못 깼다).</summary>
        public const int MinigameReached = 1;

        /// <summary>미니게임을 깼다.</summary>
        public const int MinigameCleared = 2;

        /// <summary>미니게임을 깨고 엔딩을 끝까지 봤다.</summary>
        public const int EndingSeen = 3;

        /// <summary>
        /// 미니게임 진입 직전의 스토리 대목이 시작하는 대본 노드. 그 첫 줄부터 대사를 넘기고 미니게임에 처음 상태로 다시 들어간다.
        /// </summary>
        public const string BeforeMinigameNode = "Floor1";

        /// <summary>
        /// 미니게임 성공 뒤 스토리에서 갈래가 나뉘기 바로 앞에서 시작하는 대본 노드.
        /// 지금 대본은 엔딩 갈래가 하나라서 이 노드는 배경만 놓고 Ending의 첫 줄로 간다.
        /// </summary>
        public const string BeforeBranchNode = "ContinueBeforeBranch";

        /// <summary>배경음을 멈춘 채였다는 표시(Spot.bgm).</summary>
        public const string BgmStopped = "-";

        /// <summary>메인화면으로 나간 그 자리. JsonUtility로 글 하나에 담는다.</summary>
        [Serializable]
        public sealed class Spot
        {
            public string node = "";
            public string background = "";
            // 올라온 차례대로의 인물과 표정. 맨 뒤가 보이던 인물이다.
            public List<string> portraitWho = new List<string>();
            public List<string> portraitState = new List<string>();
            // <<bgm 이름>>으로 튼 곡. 비었으면 기본 배경음, BgmStopped이면 멈춘 채.
            public string bgm = "";
            public List<string> floatNames = new List<string>();
            public List<float> floatValues = new List<float>();
            public List<string> stringNames = new List<string>();
            public List<string> stringValues = new List<string>();
            public List<string> boolNames = new List<string>();
            public List<bool> boolValues = new List<bool>();
        }

        /// <summary>그 진행에서 이어하기가 시작할 노드. 이어할 것이 없으면 null.</summary>
        public static string NodeFor(int progress)
        {
            if (progress >= MinigameCleared) return BeforeBranchNode;
            if (progress >= MinigameReached) return BeforeMinigameNode;
            return null;
        }

        /// <summary>그 진행에서 이어하기를 누를 수 있는가.</summary>
        public static bool CanContinue(int progress)
        {
            return NodeFor(progress) != null;
        }

        /// <summary>이어할 것이 있는가: 그 자리가 있거나, 진행값이 이어하기를 허락한다.</summary>
        public static bool HasAny()
        {
            return LoadSpot() != null || CanContinue(Load());
        }

        public static int Load()
        {
            return PlayerPrefs.GetInt(Key, None);
        }

        /// <summary>
        /// 이번 판의 지금 진행을 적는다. 늘 덮어쓴다: 앞 판이 더 멀리 갔어도 이번 판의 값이 남는다.
        /// 저장에 남는 것은 언제나 가장 최근 판의 가장 최근 자리 하나다.
        /// </summary>
        public static void Save(int progress)
        {
            // 진행 저장점을 지금 지났다. 그 앞에 남은 선택지 저장점과 메인화면으로 나간 자리보다 나중이므로 이쪽이 이어하기 자리다.
            VnChoiceSave.Clear();
            PlayerPrefs.DeleteKey(SpotKey);
            PlayerPrefs.SetInt(Key, progress);
            PlayerPrefs.Save();
        }

        /// <summary>그 자리를 적는다. 노드가 없으면 적지 않는다.</summary>
        public static void SaveSpot(Spot spot)
        {
            if (spot == null || string.IsNullOrEmpty(spot.node)) return;
            PlayerPrefs.SetString(SpotKey, JsonUtility.ToJson(spot));
            PlayerPrefs.Save();
        }

        /// <summary>적힌 그 자리. 없거나 읽지 못하면 null.</summary>
        public static Spot LoadSpot()
        {
            string json = PlayerPrefs.GetString(SpotKey, "");
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                Spot spot = JsonUtility.FromJson<Spot>(json);
                return spot != null && !string.IsNullOrEmpty(spot.node) ? spot : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static void ClearSpot()
        {
            PlayerPrefs.DeleteKey(SpotKey);
            PlayerPrefs.Save();
        }

        /// <summary>판 저장을 모두 지운다('처음부터'). 지우는 키는 VnSaveKeys.Run 한 곳에 있다.</summary>
        public static void Clear()
        {
            VnSaveKeys.ClearRun();
        }
    }
}
