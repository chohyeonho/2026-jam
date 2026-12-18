using UnityEngine;

// 여러 갈래가 함께 쓰는 값(GameTimer, AudioManager, 카메라, 점수와 시간 표시). 숫자는 모두 원본 villesepp/UnityGameJamTemplate @16aa09c의 값 그대로다.
[CreateAssetMenu(menuName = "Settings/Core Settings", fileName = "CoreSettings")]
public class CoreSettings : ScriptableObject
{
    [Header("Timer")]
    // 원본 Assets/_TopDownStarter/Scenes/02_Game.unity:5014 (씬이 코드 기본값 Scripts/Gameplay/GameTimer.cs:7의 60을 덮는다)
    [Tooltip("판의 시간(초). 0이 되면 시간이 다 된다. 원본 씬 02_Game의 15.")]
    [SerializeField] private float startTime = 15f;

    // 원본 Assets/_TopDownStarter/Scenes/02_Game.unity:5015 (코드 기본값 Scripts/Gameplay/GameTimer.cs:8도 켬)
    [Tooltip("씬이 시작하자마자 시계를 돌릴지. 원본 켬.")]
    [SerializeField] private bool startTimerAutomatically = true;

    // 원본 Assets/_TopDownStarter/Scenes/02_Game.unity:5016 (코드 기본값 Scripts/Gameplay/GameTimer.cs:9도 켬)
    [Tooltip("시간이 다 되면 게임 오버로 보낼지. 원본 켬.")]
    [SerializeField] private bool gameOverWhenTimeRunsOut = true;

    [Header("Camera")]
    // 원본 Assets/_TopDownStarter/Scenes/02_Game.unity:1350 (원본 카메라 스크립트의 smoothTime). 우리 씬에서는 CinemachinePositionComposer의 Damping에 넣는다.
    [Tooltip("카메라가 플레이어를 따라오는 늦춤(초). 원본 0.1.")]
    [SerializeField] private float cameraDamping = 0.1f;

    [Header("Volume")]
    // 원본 Assets/_TopDownStarter/Scripts/Audio/AudioManager.cs:19 (ResetVolumeSettings :152도 같다)
    [Tooltip("전체 소리 크기 기본값(0~1). 원본 1.")]
    [Range(0f, 1f)] [SerializeField] private float masterVolume = 1f;

    // 원본 Assets/_TopDownStarter/Scripts/Audio/AudioManager.cs:22 (:153)
    [Tooltip("음악 크기 기본값(0~1). 원본 0.7.")]
    [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.7f;

    // 원본 Assets/_TopDownStarter/Scripts/Audio/AudioManager.cs:25 (:154)
    [Tooltip("효과음 크기 기본값(0~1). 원본 1.")]
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 1f;

    // 원본 Assets/_TopDownStarter/Scripts/Audio/AudioManager.cs:28 (:155)
    [Tooltip("UI 소리 크기 기본값(0~1). 원본 1.")]
    [Range(0f, 1f)] [SerializeField] private float uiVolume = 1f;

    [Header("Score Display")]
    // 원본 Assets/_TopDownStarter/Scenes/02_Game.unity:703 (씬이 코드 기본값 Scripts/UI/ScoreDisplay.cs:13의 빈 글을 덮는다)
    [Tooltip("점수 앞에 붙는 글. 원본 씬 02_Game의 'SCORE '.")]
    [SerializeField] private string scorePrefix = "SCORE ";

    // 원본 Assets/_TopDownStarter/Scenes/02_Game.unity:704 (씬이 코드 기본값 Scripts/UI/ScoreDisplay.cs:14의 6을 덮는다)
    [Tooltip("점수를 적어도 이만큼의 자리로 0을 채워 보인다. 원본 씬 02_Game의 3.")]
    [SerializeField] private int scoreMinimumDigits = 3;

    // 원본 Assets/_TopDownStarter/Scenes/02_Game.unity:705 (씬이 코드 기본값 Scripts/UI/ScoreDisplay.cs:17의 500을 덮는다)
    [Tooltip("보이는 점수가 목표 점수로 올라가는 빠르기(초당 점수). 원본 씬 02_Game의 100.")]
    [SerializeField] private float scorePointsPerSecond = 100f;

    // 원본 Assets/_TopDownStarter/Scenes/02_Game.unity:706 (코드 기본값 Scripts/UI/ScoreDisplay.cs:18도 켬)
    [Tooltip("점수가 내려가면 올라갈 때처럼 굴리지 않고 바로 보일지. 원본 켬.")]
    [SerializeField] private bool scoreSnapDownwardChanges = true;

    [Header("Timer Display")]
    // 원본 Assets/_TopDownStarter/Scenes/02_Game.unity:4655 (코드 기본값 Scripts/UI/TimerDisplay.cs:13도 10)
    [Tooltip("남은 초가 이만큼 이하이면 경고 색으로 보인다. 원본 10.")]
    [SerializeField] private int timerWarningThresholdSeconds = 10;

    // 원본 Assets/_TopDownStarter/Scenes/02_Game.unity:4656 (코드 기본값 Scripts/UI/TimerDisplay.cs:14도 흰색)
    [Tooltip("평소 시간 글자 색. 원본 흰색.")]
    [SerializeField] private Color timerNormalColor = Color.white;

    // 원본 Assets/_TopDownStarter/Scenes/02_Game.unity:4657 (코드 기본값 Scripts/UI/TimerDisplay.cs:15도 빨간색)
    [Tooltip("경고일 때 시간 글자 색. 원본 빨간색.")]
    [SerializeField] private Color timerWarningColor = Color.red;

    public float StartTime => startTime;
    public bool StartTimerAutomatically => startTimerAutomatically;
    public bool GameOverWhenTimeRunsOut => gameOverWhenTimeRunsOut;
    public float CameraDamping => cameraDamping;
    public float MasterVolume => masterVolume;
    public float MusicVolume => musicVolume;
    public float SFXVolume => sfxVolume;
    public float UIVolume => uiVolume;
    public string ScorePrefix => scorePrefix;
    public int ScoreMinimumDigits => scoreMinimumDigits;
    public float ScorePointsPerSecond => scorePointsPerSecond;
    public bool ScoreSnapDownwardChanges => scoreSnapDownwardChanges;
    public int TimerWarningThresholdSeconds => timerWarningThresholdSeconds;
    public Color TimerNormalColor => timerNormalColor;
    public Color TimerWarningColor => timerWarningColor;
}
