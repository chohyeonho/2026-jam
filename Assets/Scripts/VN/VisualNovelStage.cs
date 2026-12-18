// 베낀 곳: 가지 origin/feature/sample-vn-alice-play(커밋 2684fe2) Assets/Scripts/UI/VisualNovelStage.cs.
// 바꾼 것: namespace BeforeJam.VN, 예시 이름이 든 툴팁과 그 가지의 문서를 가리키던 주석. 그 뒤 우리가 <<move>> 명령과 인물이 나오고 사라지는 움직임을 더했다.
using System;
using System.Collections.Generic;
using BeforeJam.Core;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

namespace BeforeJam.VN
{
    /// <summary>
    /// Yarn 대본의 &lt;&lt;background 이름&gt;&gt;과 &lt;&lt;portrait 인물 표정&gt;&gt; 명령을 받아
    /// 배경 그림과 인물 그림(가운데 인물과 얼굴 칸)을 바꾼다. 표정이 hide이면 그 인물을 내리고,
    /// 그 앞에 올라와 있던 인물이 있으면 그 인물이 다시 보인다.
    /// &lt;&lt;move 장소&gt;&gt;는 문 소리와 발소리와 함께 화면을 어둡게 하고, 배경을 바꾸고 인물을 모두 내린 뒤 밝게 한다.
    /// 밝아질 때까지 대사는 기다린다.
    /// 가운데 인물은 VnPortraitSettings가 있으면 나올 때 스며 나오며 올라오고, 사라질 때 흐려진다.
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
        [Tooltip("<<move>>의 문 소리와 발소리. 비워 두면 소리 없이 어둡게, 밝게만 한다")]
        [SerializeField] VnMoveSettings moveSettings;
        [Tooltip("가운데 인물이 나오고 사라지는 움직임. 비워 두면 바로 바뀐다")]
        [SerializeField] VnPortraitSettings portraitSettings;

        // 올라온 차례대로의 인물. 맨 뒤가 지금 보이는 인물이다.
        readonly List<string> shownWho = new List<string>();
        readonly List<string> shownState = new List<string>();
        readonly List<Sprite> shownSprite = new List<Sprite>();

        // 가운데 인물 그림에 지금 그려진 인물. 표정만 바뀐 것인지 가르는 데 쓴다.
        string drawnWho;
        Sequence portraitTween;
        RectTransform portraitRect;
        Vector2 portraitHome;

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
            runner.AddCommandHandler("move", (Func<string, YarnTask>)(place => Move(place)));
            if (portrait != null)
            {
                portraitRect = portrait.rectTransform;
                portraitHome = portraitRect.anchoredPosition;
            }
            ApplyPortrait(false);
        }

        void OnDestroy()
        {
            portraitTween?.Kill();
            if (runner == null) return;
            runner.RemoveCommandHandler("background");
            runner.RemoveCommandHandler("portrait");
            runner.RemoveCommandHandler("move");
        }

        /// <summary>Yarn은 돌려준 YarnTask가 끝날 때까지(화면이 다시 밝아질 때까지) 다음 줄로 가지 않는다.</summary>
        public async YarnTask Move(string place)
        {
            if (Find(backgrounds, place) == null)
            {
                Debug.LogWarning($"VisualNovelStage: 장소 '{place}'의 배경이 목록에 없어 옮기지 않는다", this);
                return;
            }

            YarnTask steps = PlayMoveSounds();
            await ScreenFade.Instance.FadeOut();
            shownWho.Clear();
            shownState.Clear();
            shownSprite.Clear();
            ApplyPortrait(false); // 화면이 덮인 동안이라 움직이지 않고 바로 내린다.
            ShowBackground(place);
            await steps;
            await ScreenFade.Instance.FadeIn();
        }

        async YarnTask PlayMoveSounds()
        {
            if (moveSettings == null) return;
            if (moveSettings.Door != null)
            {
                SoundManager.PlaySfx(moveSettings.Door);
                await YarnTask.Delay(TimeSpan.FromSeconds(moveSettings.DoorLead));
            }

            AudioClip[] clips = moveSettings.Footsteps;
            if (clips == null || clips.Length == 0) return;
            TimeSpan interval = TimeSpan.FromSeconds(moveSettings.StepInterval);
            for (int i = 0; i < moveSettings.StepCount; i++)
            {
                AudioClip clip = clips[i % clips.Length];
                if (clip != null) SoundManager.PlaySfx(clip);
                await YarnTask.Delay(interval);
            }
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

        void ApplyPortrait(bool animate = true)
        {
            Sprite top = shownSprite.Count == 0 ? null : shownSprite[shownSprite.Count - 1];
            string who = shownWho.Count == 0 ? null : shownWho[shownWho.Count - 1];
            Set(face, top);
            if (portrait == null) return;

            portraitTween?.Kill();
            portraitTween = null;
            bool moves = animate && portraitSettings != null;
            bool entering = top != null && who != drawnWho;
            bool leaving = top == null && drawnWho != null;
            drawnWho = who;

            if (moves && entering && portraitSettings.FadeIn > 0f)
            {
                portrait.sprite = top;
                portrait.enabled = true;
                SetPortraitAlpha(0f);
                portraitRect.anchoredPosition = portraitHome + Vector2.down * portraitSettings.RiseFrom;
                portraitTween = DOTween.Sequence()
                    .Join(DOTween.To(() => portrait.color.a, SetPortraitAlpha, 1f, portraitSettings.FadeIn))
                    .Join(DOTween.To(() => portraitRect.anchoredPosition, v => portraitRect.anchoredPosition = v,
                        portraitHome, portraitSettings.FadeIn).SetEase(Ease.OutQuad))
                    .SetTarget(this);
                return;
            }

            if (moves && leaving && portraitSettings.FadeOut > 0f && portrait.enabled)
            {
                portraitTween = DOTween.Sequence()
                    .Append(DOTween.To(() => portrait.color.a, SetPortraitAlpha, 0f, portraitSettings.FadeOut))
                    .OnComplete(() => Set(portrait, null))
                    .SetTarget(this);
                return;
            }

            Set(portrait, top);
            SetPortraitAlpha(1f);
            if (portraitRect != null) portraitRect.anchoredPosition = portraitHome;
        }

        void SetPortraitAlpha(float alpha)
        {
            Color color = portrait.color;
            color.a = alpha;
            portrait.color = color;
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
