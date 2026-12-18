using System;
using UnityEngine;

namespace UI.AimChoice
{
    /// <summary>
    /// Yarn 명령 show_window와 hide_window의 처리기. UI를 직접 켜지 않고 C# event로 창 이름만 알린다.
    /// 등록은 장면의 시작 스크립트가 Dialogue Runner의 AddCommandHandler로 한다(예: AliceSampleBootstrap).
    /// 창 UI(ClockWindow 등)가 event를 받아 제 이름일 때 켜고 끈다.
    /// </summary>
    public sealed class WindowCommands : MonoBehaviour
    {
        /// <summary>&lt;&lt;show_window 이름&gt;&gt; 이 불렸을 때. 창 이름.</summary>
        public event Action<string> WindowShown;
        /// <summary>&lt;&lt;hide_window 이름&gt;&gt; 이 불렸거나 장면을 다시 시작할 때. 창 이름.</summary>
        public event Action<string> WindowHidden;

        public void Show(string windowName)
        {
            WindowShown?.Invoke(windowName);
        }

        public void Hide(string windowName)
        {
            WindowHidden?.Invoke(windowName);
        }
    }
}
