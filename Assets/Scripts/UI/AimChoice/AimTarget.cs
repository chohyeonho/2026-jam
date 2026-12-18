using TMPro;
using UnityEngine;
using Yarn.Unity;

namespace UI.AimChoice
{
    /// <summary>
    /// 선택지 하나의 과녁. AimChoicePresenter가 선택지마다 하나씩 붙이고 움직인다.
    /// 붙일 때만 글자를 바꾸고, 프레임마다는 자리만 옮긴다.
    /// </summary>
    public sealed class AimTarget : MonoBehaviour
    {
        [Tooltip("과녁의 RectTransform. 이 사각형 안을 쏘면 맞는다.")]
        [SerializeField] RectTransform rect;

        [Tooltip("선택지 글을 보일 TMP 글자.")]
        [SerializeField] TMP_Text label;

        Vector2 home;
        float speed;
        float phase;

        /// <summary>이 과녁이 고르는 Yarn 선택지.</summary>
        public DialogueOption Option { get; private set; }
        /// <summary>RunOptionsAsync가 받은 배열 안의 자리.</summary>
        public int OptionIndex { get; private set; }
        /// <summary>선택지 글(이름 칸 없이).</summary>
        public string OptionText { get; private set; } = string.Empty;
        /// <summary>선택지 태그 #watch: 떨어지는 것 가운데 시계.</summary>
        public bool IsWatch { get; private set; }
        /// <summary>선택지 태그 #vanish: 맞혀도 대답 없이 사라지는 과녁.</summary>
        public bool IsVanishing { get; private set; }
        /// <summary>과녁 가운데의 화면 픽셀 자리. 봇이 겨눌 곳이다. 프레임마다 갱신한다.</summary>
        public Vector2 ScreenPosition { get; private set; }
        /// <summary>떨어지는 빠르기(기준 해상도 픽셀/초). 떨어지는 과녁이 아니면 0.</summary>
        public float FallSpeed => speed;
        public RectTransform Rect => rect;

        void Reset()
        {
            rect = transform as RectTransform;
            label = GetComponentInChildren<TMP_Text>();
        }

        void Awake()
        {
            if (rect == null)
            {
                rect = transform as RectTransform;
            }
        }

        public void Bind(DialogueOption option, int index, string text, bool isWatch, bool isVanishing)
        {
            Option = option;
            OptionIndex = index;
            OptionText = text ?? string.Empty;
            IsWatch = isWatch;
            IsVanishing = isVanishing;
            if (label != null)
            {
                label.text = OptionText;
            }

            gameObject.SetActive(true);
        }

        public void Release()
        {
            Option = null;
            gameObject.SetActive(false);
        }

        /// <summary>떨어지는 과녁으로 둔다. start는 부모 사각형 안의 자리.</summary>
        public void PlaceFalling(Vector2 start, float fallSpeed)
        {
            home = start;
            speed = fallSpeed;
            rect.anchoredPosition = start;
        }

        /// <summary>제자리에서 오가는 선택지 과녁으로 둔다.</summary>
        public void PlaceDrifting(Vector2 center, float startPhase)
        {
            home = center;
            speed = 0f;
            phase = startPhase;
            rect.anchoredPosition = center;
        }

        /// <summary>떨어뜨린다. 바닥(bottom)을 지나면 처음 자리로 돌아가 다시 떨어지고 true를 돌려준다.</summary>
        public bool StepFall(float deltaTime, float bottom)
        {
            Vector2 p = rect.anchoredPosition;
            p.y -= speed * deltaTime;
            bool dropped = p.y < bottom;
            if (dropped)
            {
                p.y = home.y;
            }

            rect.anchoredPosition = p;
            return dropped;
        }

        /// <summary>제자리 둘레를 8자 꼴로 오간다.</summary>
        public void StepDrift(float deltaTime, float range, float angularSpeed)
        {
            phase += angularSpeed * deltaTime;
            rect.anchoredPosition = new Vector2(
                home.x + Mathf.Sin(phase) * range,
                home.y + Mathf.Sin(phase * 2f) * range * 0.35f);
        }

        public void RefreshScreenPosition(Camera eventCamera)
        {
            ScreenPosition = RectTransformUtility.WorldToScreenPoint(eventCamera, rect.position);
        }

        public bool Contains(Vector2 screenPoint, Camera eventCamera)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint, eventCamera);
        }
    }
}
