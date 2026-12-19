using UnityEngine;

namespace BeforeJam.VN
{
    /// <summary>
    /// 이어하기의 진행값. '어디까지 왔는가'(PlayerPrefs의 정수 하나): 미니게임에 닿았지만 아직 못 깼으면 미니게임 진입 직전, 깼으면 갈래 직전에서 불러온다.
    /// 일시정지의 '메인화면'으로 나간 그 줄과 선택지는 이어하기 저장점(VnChoiceSave) 하나에 적힌다. 그것이 있으면 이어하기는 그리로 가고, 없으면 진행값으로 간다.
    /// 어디서 불러올지 정하는 셈(NodeFor)은 순수 함수다.
    /// </summary>
    public static class VnContinue
    {
        /// <summary>PlayerPrefs의 열쇠.</summary>
        public const string Key = "vn.progress";

        /// <summary>저장된 것이 없다. 이어할 것이 없다.</summary>
        public const int None = 0;

        /// <summary>미니게임에 닿았다(아직 못 깼다).</summary>
        public const int MinigameReached = 1;

        /// <summary>미니게임을 깼다.</summary>
        public const int MinigameCleared = 2;

        /// <summary>미니게임을 깨고 엔딩을 끝까지 봤다.</summary>
        public const int EndingSeen = 3;

        /// <summary>
        /// 미니게임 진입 직전의 스토리 대목이 시작하는 대본 노드. 미니게임 명령 바로 앞 대사 줄의 자리(BeforeMinigameLine)가 없을 때만 쓴다:
        /// 그 첫 줄부터 대사를 넘기고 미니게임에 처음 상태로 다시 들어간다.
        /// </summary>
        public const string BeforeMinigameNode = "Floor1";

        /// <summary>
        /// 미니게임으로 들어가는 명령(&lt;&lt;puzzle 1&gt;&gt;) 바로 앞 대사 줄의 자리(VnChoicePoint의 JSON)를 두는 PlayerPrefs 열쇠.
        /// PuzzleCommand가 미니게임에 들어갈 때 적는다. 진행값이 '미니게임에 닿음'이면 이어하기가 이 줄에서 다시 시작하고, 넘기면 미니게임이 열린다.
        /// 이어하기 저장점(VnChoiceSave)과 달리 진행 저장이 '미니게임에 닿음'으로 적혀도(게임 오버) 남는다. 미니게임을 깨거나 '처음부터'면 지운다.
        /// </summary>
        public const string BeforeMinigameLineKey = "vn.beforeMinigameLine";

        /// <summary>미니게임 명령 바로 앞 대사 줄의 자리를 적는다. PuzzleCommand가 미니게임에 들어갈 때 부른다.</summary>
        public static void SaveBeforeMinigameLine(VnChoicePoint point)
        {
            if (point == null || string.IsNullOrEmpty(point.node)) return;
            PlayerPrefs.SetString(BeforeMinigameLineKey, JsonUtility.ToJson(point));
            PlayerPrefs.Save();
        }

        /// <summary>적힌 미니게임 명령 바로 앞 대사 줄의 자리. 없거나 읽지 못하면 null.</summary>
        public static VnChoicePoint BeforeMinigameLine()
        {
            string json = PlayerPrefs.GetString(BeforeMinigameLineKey, "");
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                VnChoicePoint point = JsonUtility.FromJson<VnChoicePoint>(json);
                return point != null && !string.IsNullOrEmpty(point.node) ? point : null;
            }
            catch (System.Exception)
            {
                return null;
            }
        }

        /// <summary>그 진행에서 이어하기가 돌아갈 대사 줄의 자리. 미니게임에 닿고 못 깼으면 미니게임 명령 바로 앞 줄, 그 밖에는 null(노드로 간다).</summary>
        public static VnChoicePoint SpotFor(int progress)
        {
            return progress == MinigameReached ? BeforeMinigameLine() : null;
        }

        /// <summary>
        /// 미니게임 성공 뒤 스토리에서 갈래가 나뉘기 바로 앞에서 시작하는 대본 노드.
        /// 지금 대본은 엔딩 갈래가 하나라서 이 노드는 배경만 놓고 Ending의 첫 줄로 간다.
        /// </summary>
        public const string BeforeBranchNode = "ContinueBeforeBranch";

        /// <summary>미니게임에 지면 들르는 게임 오버 대목의 대본 노드. 이 노드의 줄은 이어하기 저장점으로 적지 않는다.</summary>
        public const string GameOverNode = "LoseLife";

        /// <summary>
        /// 차원문 앞의 갈림(리본 선택지)이 있는 대본 노드. 엔딩을 본 뒤의 이어하기 자리는 이 노드의 첫 선택지다(현호님 12-19 10:45).
        /// 이 선택지 창이 뜨면 VnChoiceWatch가 그 자리를 저장점으로 적고, 그 뒤(고른 갈래와 두 엔딩)에서는 저장점을 덮어쓰지 않는다.
        /// </summary>
        public const string PortalChoiceNode = "RibbonChoice";

        /// <summary>리본 선택지 뒤의 두 엔딩 노드(풀어 준 길의 Ending, 풀어 주지 않은 길의 EndingSmall). 이 노드의 줄은 이어하기 저장점으로 적지 않는다.</summary>
        public static readonly string[] EndingNodes = { "Ending", "EndingSmall" };

        /// <summary>그 노드가 엔딩 노드인가.</summary>
        public static bool IsEndingNode(string node)
        {
            return !string.IsNullOrEmpty(node) && System.Array.IndexOf(EndingNodes, node) >= 0;
        }

        /// <summary>
        /// 이어하기 저장점이 그 진행과 맞는가. 미니게임을 깼거나 엔딩을 본 뒤(진행값 MinigameCleared 이상)의 이어하기는 차원문 앞 갈림에서 시작하므로(현호님 12-19 11:24),
        /// 그때는 리본 선택지(PortalChoiceNode)에 적힌 저장점만 맞다. 그 밖의 노드(처음 가게 앞, 1층, 미니게임 뒤 차원문 대사)에 적힌 저장점은 쓰지 않고 진행값의 노드(ContinueBeforeBranch)로 간다.
        /// 미니게임을 깨기 전이면 어느 저장점이든 맞다.
        /// </summary>
        public static bool FitsProgress(string node, int progress)
        {
            if (progress < MinigameCleared) return true;
            return node == PortalChoiceNode;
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

        /// <summary>이어할 것이 있는가: 이어하기 저장점(나간 그 줄이나 선택지)이 있거나, 진행값이 이어하기를 허락한다.</summary>
        public static bool HasAny()
        {
            return VnChoiceSave.HasSave || CanContinue(Load());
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
            // 진행 저장점을 지금 지났다. 그 앞에 남은 이어하기 저장점(선택지나 메인화면으로 나간 줄)보다 나중이므로 이쪽이 이어하기 자리다.
            VnChoiceSave.Clear();
            // 미니게임을 깼으면 미니게임 명령 앞 줄의 자리는 더 쓰지 않는다. '미니게임에 닿음'(들어갈 때, 게임 오버)이면 남긴다.
            if (progress >= MinigameCleared) PlayerPrefs.DeleteKey(BeforeMinigameLineKey);
            PlayerPrefs.SetInt(Key, progress);
            PlayerPrefs.Save();
        }

        /// <summary>판 저장을 모두 지운다('처음부터'). 지우는 키는 VnSaveKeys.Run 한 곳에 있다.</summary>
        public static void Clear()
        {
            VnSaveKeys.ClearRun();
        }
    }
}
