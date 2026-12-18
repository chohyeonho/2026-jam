# 기다리는 일과 값 알림

잼에서 모두가 같은 방법으로 쓰게 하려고 정해 둔 두 가지다.

- 기다렸다가 이어 가는 일(로드, 연출, 대기)은 UniTask의 `async UniTask`와 `await`로 쓴다.
- 값이 바뀐 것(점수, 체력)은 C# 기본 `event`로 알린다.

## 기다리는 일: UniTask

오브젝트가 사라지면 기다리던 일도 멈추도록 `destroyCancellationToken`을 넘긴다. 넘기지 않으면 오브젝트가 사라진 뒤에도 이어서 돌다가 오류가 난다.

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class StageIntro : MonoBehaviour
{
    [SerializeField] GameObject title;

    void Start() => PlayIntro(destroyCancellationToken).Forget();

    async UniTask PlayIntro(CancellationToken token)
    {
        title.SetActive(true);
        await UniTask.Delay(2000, cancellationToken: token); // 2초 기다린다
        title.SetActive(false);
    }
}
```

## 값 알림: C# event

값을 가진 쪽이 `event`를 두고 바뀔 때마다 부른다. 듣는 쪽은 `OnEnable`에서 구독하고 `OnDisable`에서 반드시 푼다. 풀지 않으면 사라진 오브젝트에 알림이 가서 오류가 난다.

```csharp
using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    [SerializeField] int max = 3;

    public int Current { get; private set; }
    public event Action<int> Changed;

    void Awake() => Current = max;

    public void Damage(int amount)
    {
        Current = Mathf.Max(0, Current - amount);
        Changed?.Invoke(Current);
    }
}
```

```csharp
using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [SerializeField] Health health;
    [SerializeField] Slider bar;

    void OnEnable() => health.Changed += Show;
    void OnDisable() => health.Changed -= Show;

    void Show(int current) => bar.value = current;
}
```
