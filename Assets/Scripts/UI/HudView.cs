using UnityEngine;
using UnityEngine.UI;

// 체력, 남은 시간, 승패를 글자로 그린다.
// Player, Enemy, Item 코드는 이것을 부르지 않는다. 여기서 Health, GameTimer, GameSession의 event를 받아 그린다.
// 받을 것은 TopDownBootstrap이 Init으로 넘겨 주고, 없어질 때(OnDestroy) 구독을 푼다.
public class HudView : MonoBehaviour
{
    [SerializeField] Text healthText;
    [SerializeField] Text timerText;
    [SerializeField] Text resultText;

    Health health;
    GameTimer timer;
    GameSession session;

    public void Init(Health health, GameTimer timer, GameSession session)
    {
        this.health = health;
        this.timer = timer;
        this.session = session;

        health.Changed += DrawHealth;
        timer.Changed += DrawTime;
        session.Changed += DrawResult;

        DrawHealth(health.Current, health.Max);
        DrawTime(timer.Remaining);
        DrawResult(session.State);
    }

    void OnDestroy()
    {
        if (health != null) health.Changed -= DrawHealth;
        if (timer != null) timer.Changed -= DrawTime;
        if (session != null) session.Changed -= DrawResult;
    }

    void DrawHealth(int current, int max) => healthText.text = $"체력 {current}/{max}";

    void DrawTime(float remaining) => timerText.text = $"시간 {Mathf.CeilToInt(remaining)}";

    void DrawResult(GameState state)
    {
        resultText.text = state == GameState.Won ? "승리" : state == GameState.Lost ? "패배" : "";
    }
}
