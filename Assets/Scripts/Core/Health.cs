using System;
using UnityEngine;

// 체력을 들고 있는 부품이다. 최대 체력은 Init으로 받는다(값 에셋에서 온다).
// UI를 직접 부르지 않는다. 바뀌면 Changed, 0이 되면 Died로 알린다.
// 참고: github.com/villesepp/UnityGameJamTemplate @16aa09c, Assets/_TopDownStarter/Scripts/Gameplay/Health.cs의 동작을 읽고 새로 지었다.
public class Health : MonoBehaviour
{
    public int Current { get; private set; }
    public int Max { get; private set; }
    public bool IsDead => Current <= 0;

    // (지금 체력, 최대 체력)
    public event Action<int, int> Changed;
    public event Action Died;

    public void Init(int max)
    {
        Max = Mathf.Max(1, max);
        Current = Max;
        Changed?.Invoke(Current, Max);
    }

    public void Damage(int amount)
    {
        if (IsDead || amount <= 0) return;
        Current = Mathf.Max(0, Current - amount);
        Changed?.Invoke(Current, Max);
        if (IsDead) Died?.Invoke();
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;
        Current = Mathf.Min(Max, Current + amount);
        Changed?.Invoke(Current, Max);
    }
}
