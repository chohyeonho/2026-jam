using UnityEngine;
using UnityEngine.Audio;

namespace BeforeJam.Core
{
    /// <summary>
    /// 소리 관리자가 읽는 값 에셋. Resources/Audio/SoundConfig.asset 하나를 둔다.
    /// </summary>
    [CreateAssetMenu(fileName = "SoundConfig", menuName = "BeforeJam/Sound Config")]
    public sealed class SoundConfig : ScriptableObject
    {
        [Header("믹서 (비우면 Resources/Audio/GameMixer를 찾고, 그것도 없으면 AudioSource 볼륨으로 나눈다)")]
        public AudioMixer mixer;

        [Header("배경음")]
        [Tooltip("다른 곡으로 넘길 때 걸리는 초(시간 배율과 무관)")]
        [Min(0f)] public float bgmCrossfadeSeconds = 0.6f;

        [Tooltip("이 이름의 씬이 열리면 기본 배경음을 튼다")]
        public string vnSceneName = "VNMain";

        [Tooltip("VNMain 기본 배경음. 비우면 코드로 만든 짧은 사인파 고리를 쓴다")]
        public AudioClip vnDefaultBgm;

        [Tooltip("VNMain이 열릴 때(메인화면과 첫 장면, 백화점에 들어가기 전) 트는 곡. 비우면 vnDefaultBgm이다. 대본의 <<bgm default>>나 이어하기에서 vnDefaultBgm으로 넘긴다")]
        public AudioClip vnOpeningBgm;

        [Header("효과음")]
        [Tooltip("막대를 움직일 때 들려 줄 효과음. 비우면 코드로 만든 삑 소리를 쓴다")]
        public AudioClip previewSfx;

        [Tooltip("메뉴 단추(메인화면, 일시 정지, 설정 닫기, 게임 오버)를 누를 때 내는 소리. 비우면 조용하다")]
        public AudioClip uiClickSfx;

        [Tooltip("곡이나 효과음이 비어 있을 때 사인파 보기 소리를 만든다")]
        public bool generateToneWhenMissing = true;

        [Header("처음 볼륨 (0~1, PlayerPrefs에 값이 없을 때)")]
        [Range(0f, 1f)] public float defaultMaster = 1f;
        [Range(0f, 1f)] public float defaultBgm = 0.7f;
        [Range(0f, 1f)] public float defaultSfx = 0.8f;

        [Header("믹서 dB")]
        [Tooltip("볼륨 0일 때 넣는 dB")]
        public float minDb = -80f;
    }
}
