using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.VN
{
    /// <summary>
    /// 대본의 &lt;&lt;ending 이름&gt;&gt;과 &lt;&lt;gameover 노드&gt;&gt;가 띄우는 화면. 그림은 VisualNovelStage의 엔딩 목록에
    /// 이름으로 둔다(게임 오버는 gameover). 목록에 없으면 바탕색 위에 임시 글만 띄운다.
    /// </summary>
    [CreateAssetMenu(fileName = "VnEndingSettings", menuName = "BeforeJam/VN Ending Settings")]
    public sealed class VnEndingSettings : ScriptableObject
    {
        [Tooltip("그림이 없을 때 띄우는 글. 비우면 아무 글도 띄우지 않는다")]
        [SerializeField] string placeholderText = "끝";
        [Tooltip("게임 오버 그림이 없을 때 띄우는 글. 비우면 아무 글도 띄우지 않는다")]
        [SerializeField] string gameOverText = "게임 오버";
        [Tooltip("엔딩 화면 바탕색. 그림이 화면 비율과 다르면 남는 자리에 보인다")]
        [SerializeField] Color backgroundColor = Color.black;
        [Tooltip("엔딩 화면이 다 밝아진 뒤 입력을 받기 시작할 때까지(초, 실제 시간). 마지막 대사를 넘긴 키가 바로 처음으로 보내지 않게 한다")]
        [Min(0f)]
        [SerializeField] float inputDelay = 0.5f;
        [Tooltip("엔딩 화면 캔버스 순서. 일시 정지 메뉴(31000)보다 아래, 대화창보다 위")]
        [SerializeField] int sortingOrder = 30000;
        [Tooltip("게임 오버 화면에서 바탕색과 게임 오버 그림 사이에 화면을 꽉 채워 까는 배경(비율 유지, 넘치는 쪽은 가운데 기준으로 잘림). 비우면 바탕색만 보인다")]
        [SerializeField] Sprite gameOverBackground;
        [Tooltip("게임 오버 그림에서 떼어 낸 'Game Over' 글자 그림. 비우면 글자 없이 그림만 띄운다")]
        [SerializeField] Sprite gameOverTitle;
        [Tooltip("게임 오버 글자 그림의 위 끝을 화면 맨 위에서 얼마나 내려 두는가(1920x1080 기준 픽셀). '메인화면으로' 단추도 글자와 같은 만큼 내려 둘 사이 간격을 지킨다")]
        [SerializeField] float gameOverTitleTop = 163f;

        // 끝 자막의 기본값. 아래 칸의 처음 값이고, 설정 자산이 없을 때도 이 값을 쓴다.
        public const string DefaultCreditsTitle = "THE END";
        public static readonly string[] DefaultCreditNames = { "조현호", "최진서", "조은진" };
        public const float DefaultCreditsDuration = 10f;
        public const float DefaultCreditsGap = 0.5f;
        public const float DefaultCreditsNamesDelay = 1f;
        public const float DefaultCreditsTop = 0.15f;
        public const float DefaultCreditsLeft = 0.08f;
        public const float DefaultCreditsTitleSize = 150f;
        public const float DefaultCreditsNameSize = 72f;
        public const float DefaultCreditsNameLine = 1.5f;

        [Header("끝 자막 (THE END 와 크레딧, 두 엔딩 모두)")]
        [Tooltip("엔딩 화면 위쪽에 올라와 멈추는 글. 메인화면 제목과 같은 글꼴로 크게 쓴다")]
        [SerializeField] string creditsTitle = DefaultCreditsTitle;
        [Tooltip("THE END 아래에 줄마다 하나씩, 왼쪽 정렬로 올라와 멈추는 크레딧 이름. 위에서부터 이 순서")]
        [SerializeField] string[] creditNames = (string[])DefaultCreditNames.Clone();
        [Tooltip("THE END 가 화면 아래에서 나오기 시작해 마지막 이름까지 다 제자리에 멈출 때까지 걸리는 시간(초, 실제 시간). THE END 와 이름은 각각 (이 시간 - 이름 시간차)초 동안 올라와 멈춘다. 다 멈추기 전에는 엔딩 화면을 닫는 입력을 받지 않는다")]
        [Min(0.1f)]
        [SerializeField] float creditsDuration = DefaultCreditsDuration;
        [Tooltip("멈춘 뒤 THE END 아래 끝과 첫 이름 줄 위 끝 사이를 비우는 높이. 이름 줄 높이에 대한 몫(0.5는 이름 줄 반 줄)")]
        [Min(0f)]
        [SerializeField] float creditsGap = DefaultCreditsGap;
        [Tooltip("THE END 가 올라오기 시작한 뒤 이름 묶음이 따로 올라오기 시작할 때까지(초, 실제 시간). THE END 와 이름의 구분은 이 시간차로 지킨다")]
        [Min(0f)]
        [SerializeField] float creditsNamesDelay = DefaultCreditsNamesDelay;
        [Tooltip("멈춘 THE END 위 끝의 위 여백. 화면 높이에 대한 몫(0.15는 화면 맨 위에서 15퍼센트 내려온 자리)")]
        [Range(0f, 0.5f)]
        [SerializeField] float creditsTop = DefaultCreditsTop;
        [Tooltip("자막의 왼쪽 여백. 화면 너비에 대한 몫(0.08은 8퍼센트)")]
        [Range(0f, 0.5f)]
        [SerializeField] float creditsLeft = DefaultCreditsLeft;
        [Tooltip("THE END 글자 크기(1920x1080 기준). 메인화면 제목과 같은 150")]
        [SerializeField] float creditsTitleSize = DefaultCreditsTitleSize;
        [Tooltip("이름 글자 크기(1920x1080 기준). THE END 보다 작게")]
        [SerializeField] float creditsNameSize = DefaultCreditsNameSize;
        [Tooltip("이름 줄 하나의 높이. 이름 글자 크기의 몇 배인가(이름 줄끼리의 간격)")]
        [Min(1f)]
        [SerializeField] float creditsNameLine = DefaultCreditsNameLine;

        [Serializable]
        public struct Fill
        {
            [Tooltip("엔딩 목록의 이름(main 등)")]
            public string name;
            [Tooltip("넘쳐 잘릴 때 그림의 어느 높이를 남기는가. 1은 맨 위가 화면 맨 위에 붙고, 0.5는 가운데, 0은 맨 아래")]
            [Range(0f, 1f)]
            public float keepY;
        }

        [Tooltip("화면을 띠 없이 꽉 채워 띄울 엔딩 그림(비율 유지, 넘치는 쪽은 잘림). 여기 없는 그림은 예전대로 화면 안에 다 들어오게 띄운다")]
        [SerializeField] List<Fill> fills = new List<Fill>();

        /// <summary>그 이름의 엔딩 그림을 화면에 꽉 채워 띄우는가. 채우면 keepY에 잘릴 때 남길 높이(1은 맨 위).</summary>
        public bool TryGetFill(string name, out float keepY)
        {
            for (int i = 0; i < fills.Count; i++)
            {
                if (fills[i].name == name)
                {
                    keepY = fills[i].keepY;
                    return true;
                }
            }
            keepY = 0.5f;
            return false;
        }

        public string PlaceholderText => placeholderText;
        public string GameOverText => gameOverText;
        public Color BackgroundColor => backgroundColor;
        public float InputDelay => inputDelay;
        public int SortingOrder => sortingOrder;
        public Sprite GameOverBackground => gameOverBackground;
        public Sprite GameOverTitle => gameOverTitle;
        public float GameOverTitleTop => gameOverTitleTop;
        public string CreditsTitle => creditsTitle;
        public string[] CreditNames => creditNames;
        public float CreditsDuration => creditsDuration;
        public float CreditsGap => creditsGap;
        public float CreditsNamesDelay => creditsNamesDelay;
        public float CreditsTop => creditsTop;
        public float CreditsLeft => creditsLeft;
        public float CreditsTitleSize => creditsTitleSize;
        public float CreditsNameSize => creditsNameSize;
        public float CreditsNameLine => creditsNameLine;
    }
}
