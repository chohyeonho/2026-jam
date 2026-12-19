using System;
using UnityEngine;

namespace BeforeJam.Flow
{
    /// <summary>
    /// VN과 퍼즐 사이의 이음새. Yarn을 쓰지 않는다.
    /// 퍼즐 쪽은 끝날 때 PuzzleFlow.Finish(cleared) 한 줄만 부른다.
    /// 퍼즐 씬을 여닫는 일은 PuzzleCommand(Yarn 명령 &lt;&lt;puzzle 번호&gt;&gt;)가 한다.
    /// </summary>
    public static class PuzzleFlow
    {
        /// <summary>지금(또는 마지막) 퍼즐의 번호. 퍼즐 씬은 Awake나 Start에서 읽는다.</summary>
        public static int Number;

        /// <summary>퍼즐이 열려 있고 아직 Finish가 오지 않았을 때 true.</summary>
        public static bool IsRunning;

        /// <summary>마지막 퍼즐에 성공했는지.</summary>
        public static bool LastCleared;

        /// <summary>이번 실행에서 퍼즐을 연 횟수(번호와 상관없이, 처음 도전이 1). 게임을 다시 켜야 0으로 돌아간다.</summary>
        public static int Attempts;

        /// <summary>퍼즐이 시작될 때. 퍼즐 번호.</summary>
        public static event Action<int> Started;

        /// <summary>퍼즐이 끝날 때. 성공했으면 true.</summary>
        public static event Action<bool> Finished;

        /// <summary>PuzzleCommand가 퍼즐 씬을 열기 바로 앞에 부른다.</summary>
        public static void Begin(int number)
        {
            Number = number;
            IsRunning = true;
            Attempts++;
            Started?.Invoke(number);
        }

        /// <summary>퍼즐 쪽이 부르는 한 줄. 성공했으면 true, 실패했으면 false.</summary>
        public static void Finish(bool cleared)
        {
            if (!IsRunning)
            {
                Debug.LogWarning($"PuzzleFlow.Finish({cleared}): 열린 퍼즐이 없다. 무시한다.");
                return;
            }

            LastCleared = cleared;
            IsRunning = false;
            Finished?.Invoke(cleared);
        }

        /// <summary>
        /// 일시정지의 '메인화면'으로 퍼즐 도중에 나갈 때. 끝난 것으로 치지 않고(Finished를 부르지 않는다) 열려 있다는 표시만 지운다.
        /// 지우지 않으면 이어하기로 돌아온 뒤 퍼즐이 '이미 열려 있다'며 다시 열리지 않는다.
        /// </summary>
        public static void Abandon()
        {
            IsRunning = false;
        }

        // 도메인 다시 읽기를 끈 플레이 모드에서도 지난 판의 값과 구독이 남지 않게 한다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Number = 0;
            IsRunning = false;
            LastCleared = false;
            Attempts = 0;
            Started = null;
            Finished = null;
        }
    }
}
