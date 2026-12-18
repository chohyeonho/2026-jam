// 베낀 곳: 가지 origin/feature/sample-vn-alice-play(커밋 2684fe2) Assets/Scripts/UI/VisualNovelStage.cs.
// 바꾼 것: namespace BeforeJam.VN, 예시 이름이 든 툴팁과 그 가지의 문서를 가리키던 주석. 동작은 같다.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

namespace BeforeJam.VN
{
    /// <summary>
    /// Yarn 대본의 &lt;&lt;background 이름&gt;&gt;과 &lt;&lt;portrait 인물 표정&gt;&gt; 명령을 받아
    /// 배경 그림과 인물 그림(가운데 인물과 얼굴 칸)을 바꾼다. 표정이 hide이면 그 인물을 내리고,
    /// 그 앞에 올라와 있던 인물이 있으면 그 인물이 다시 보인다.
    /// 이름과 그림의 짝은 인스펙터의 두 목록에 둔다. 셈은 명령이 올 때만 한다.
    /// </summary>
    public sealed class VisualNovelStage : MonoBehaviour
    {
        [Serializable]
        public struct NamedSprite
        {
            [Tooltip("배경은 이름(gate), 인물은 '인물 표정'(guide normal)")]
            public string name;
            public Sprite sprite;
        }

        [SerializeField] DialogueRunner runner;
        [Tooltip("배경 그림")]
        [SerializeField] Image background;
        [Tooltip("가운데 인물 그림")]
        [SerializeField] Image portrait;
        [Tooltip("대화창의 얼굴 칸 그림. 비워 두면 쓰지 않는다")]
        [SerializeField] Image face;
        [SerializeField] List<NamedSprite> backgrounds = new List<NamedSprite>();
        [SerializeField] List<NamedSprite> portraits = new List<NamedSprite>();

        // 올라온 차례대로의 인물. 맨 뒤가 지금 보이는 인물이다.
        readonly List<string> shownWho = new List<string>();
        readonly List<string> shownState = new List<string>();
        readonly List<Sprite> shownSprite = new List<Sprite>();

        /// <summary>지금 배경의 이름. 없으면 빈 글.</summary>
        public string CurrentBackground { get; private set; } = "";

        /// <summary>지금 보이는 인물의 '인물 표정'. 아무도 없으면 빈 글.</summary>
        public string CurrentPortrait =>
            shownWho.Count == 0 ? "" : shownWho[shownWho.Count - 1] + " " + shownState[shownState.Count - 1];

        void Awake()
        {
            // 람다로 감싸 넘긴다. 메서드를 그대로 넘기면 Yarn 소스 생성기가 이 명령을 대상 GameObject 이름부터 받는 명령으로 만들어,
            // 실행할 때 인자 수가 맞지 않는다며 명령이 실패한다.
            runner.AddCommandHandler("background", (Action<string>)(name => ShowBackground(name)));
            runner.AddCommandHandler("portrait", (Action<string, string>)((who, state) => ShowPortrait(who, state)));
            ApplyPortrait();
        }

        void OnDestroy()
        {
            if (runner == null) return;
            runner.RemoveCommandHandler("background");
            runner.RemoveCommandHandler("portrait");
        }

        // 등장과 퇴장 연출이 들어오면 이 두 처리에 건다.
        public void ShowBackground(string name)
        {
            Sprite sprite = Find(backgrounds, name);
            if (sprite == null)
            {
                Debug.LogWarning($"VisualNovelStage: 배경 '{name}'이 목록에 없다", this);
                return;
            }
            background.sprite = sprite;
            background.enabled = true;
            CurrentBackground = name;
        }

        public void ShowPortrait(string who, string state)
        {
            int at = shownWho.IndexOf(who);
            if (state == "hide")
            {
                if (at >= 0) RemoveAt(at);
                ApplyPortrait();
                return;
            }
            Sprite sprite = Find(portraits, who + " " + state);
            if (sprite == null)
            {
                Debug.LogWarning($"VisualNovelStage: 인물 '{who} {state}'이 목록에 없다", this);
                return;
            }
            if (at >= 0) RemoveAt(at);
            shownWho.Add(who);
            shownState.Add(state);
            shownSprite.Add(sprite);
            ApplyPortrait();
        }

        void RemoveAt(int at)
        {
            shownWho.RemoveAt(at);
            shownState.RemoveAt(at);
            shownSprite.RemoveAt(at);
        }

        void ApplyPortrait()
        {
            Sprite top = shownSprite.Count == 0 ? null : shownSprite[shownSprite.Count - 1];
            Set(portrait, top);
            Set(face, top);
        }

        static void Set(Image image, Sprite sprite)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.enabled = sprite != null;
        }

        static Sprite Find(List<NamedSprite> list, string name)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].name == name) return list[i].sprite;
            }
            return null;
        }
    }
}
