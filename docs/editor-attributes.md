코드가 정한 값과 실행 중에 바뀌는 상태를 인스펙터에서 읽기 전용으로 보게 하려고 EditorAttributes를 쓴다. 그래야 인스펙터에서 손으로 바뀌지 않는다.

# EditorAttributes로 인스펙터에 읽기 전용으로 보이기

패키지는 `Packages/manifest.json`의 `com.v0lt.editor-attributes`(GitHub판 3.1.0)로 들어온다. 네임스페이스는 `EditorAttributes`다.

## 직렬화된 필드: `[ReadOnly]`

코드가 정하는 값을 인스펙터에 회색으로 보여 준다. 인스펙터에서는 고칠 수 없다.

```csharp
using EditorAttributes;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField, ReadOnly] private int maxHealth;

    private void Awake()
    {
        maxHealth = 100;
    }
}
```

## 직렬화되지 않는 상태: `[ShowInInspector]`

직렬화되지 않는 필드, get만 있는 속성, 인자 없는 메서드의 값을 인스펙터 아래쪽에 읽기 전용으로 그린다. 값은 저장되지 않는다.

```csharp
using System;
using EditorAttributes;
using UnityEngine;

public class ScoreBoard : MonoBehaviour
{
    public event Action<int> ScoreChanged;

    [ShowInInspector] private int score;

    [ShowInInspector] public bool HasScore => score > 0;

    public void Add(int points)
    {
        score += points;
        ScoreChanged?.Invoke(score);
    }
}
```

`[ShowInInspector]`는 기본 인스펙터에서 그려진다. 그 컴포넌트에 직접 만든 에디터가 있으면 그 에디터가 `EditorAttributes.Editor.EditorExtension`을 상속해야 그려진다.

플레이 중에 인스펙터로 값을 고쳐야 하는 시험용 값에는 이 attribute를 붙이지 않는다.
