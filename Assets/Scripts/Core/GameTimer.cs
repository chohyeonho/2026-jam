using System;
using UnityEngine;

// 남은 시간을 세는 부품이다. 시작 시간은 Init으로 받는다(GameRules 에셋에서 온다).
// 판이 진행 중일 때만 줄고, 바뀌면 Changed, 0이 되면 Finished로 알린다.
// 참고: github.com/villesepp/UnityGameJamTemplate @16aa09c, Assets/_TopDownStarter/Scripts/Gameplay/GameTimer.cs:37-55의 동작을 읽고 새로 지었다.
public class GameTimer : MonoBehaviour
{
    public float Remaining { get; private set; }

    public event Action<float> Changed;
    public event Action Finished;

    GameSession session;
    bool running;

    public void Init(float startTime, GameSession session)
    {
        this.session = session;
        Remaining = startTime;
        running = true;
        Changed?.Invoke(Remaining);
    }

    void Update()
    {
        if (!running || session == null || !session.IsPlaying) return;

        Remaining = Mathf.Max(0f, Remaining - Time.deltaTime);
        Changed?.Invoke(Remaining);

        if (Remaining <= 0f)
        {
            running = false;
            Finished?.Invoke();
        }
    }
}
