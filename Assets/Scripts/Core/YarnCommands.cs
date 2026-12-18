using System;
using UnityEngine;
using Yarn.Unity;

namespace BeforeJam.Core
{
    /// <summary>
    /// Yarn 명령을 이름마다 한 번만 건다. Yarn Spinner 3.3.2의 DialogueRunner.AddCommandHandler는 그 DialogueRunner가 아니라
    /// 전역 표(ActionInvoker의 정적 칸) 하나에 걸므로, DialogueRunner가 파괴돼도 처리기는 남고, 같은 이름을 다시 걸면
    /// 'a command by this name has already been registered'라며 앞 처리기(파괴된 오브젝트의 것)가 그대로 불린다.
    /// 그래서 걸 때는 앞 것을 먼저 풀고(Bind), 풀 때는 DialogueRunner가 살아 있는지와 상관없이 푼다(Unbind).
    /// </summary>
    public static class YarnCommands
    {
        static readonly CommandOwners owners = new CommandOwners();

        /// <summary>이름에 owner의 처리기를 건다. 그 이름에 앞서 건 것이 남아 있으면 풀고 새로 건다.</summary>
        public static void Bind(object owner, string name, Delegate handler)
        {
            if (owners.Claim(name, owner)) ActionInvoker.RemoveCommandHandler(name);
            ActionInvoker.AddCommandHandler(name, handler);
        }

        /// <summary>owner가 건 처리기만 푼다. 그 사이 다른 주인이 같은 이름을 걸었으면 건드리지 않는다. OnDestroy에서 부른다.</summary>
        public static void Unbind(object owner, string name)
        {
            if (owners.Release(name, owner)) ActionInvoker.RemoveCommandHandler(name);
        }

        // 도메인 다시 읽기를 끈 플레이 모드에서 지난 판에 풀리지 못한 처리기가 남지 않게 한다.
        // Yarn 쪽 표가 그 사이 스스로 비워졌을 수도 있어, 없는 이름을 푼다는 Yarn의 에러 줄은 이때만 막는다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            bool logWas = Debug.unityLogger.logEnabled;
            Debug.unityLogger.logEnabled = false;
            try
            {
                foreach (string name in owners.Clear()) ActionInvoker.RemoveCommandHandler(name);
            }
            finally
            {
                Debug.unityLogger.logEnabled = logWas;
            }
        }
    }
}
