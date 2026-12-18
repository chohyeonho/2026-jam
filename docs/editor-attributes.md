잼 팀원이 인스펙터에서 손으로 값을 망치거나 꼭 채울 칸을 비운 채 플레이하지 않게, 그리고 시험할 동작을 버튼 하나로 부르게 하려고 EditorAttributes를 쓴다. 이 문서 하나만 보고 따라 쓰면 된다.

# EditorAttributes 쓰는 법

패키지는 `Packages/manifest.json`의 `com.v0lt.editor-attributes`(GitHub판 3.1.0)로 들어온다. 네임스페이스는 `EditorAttributes`다.

## 이 저장소에서 쓰는 것은 이 넷뿐

| 쓰임 | 속성 |
| --- | --- |
| 읽기 전용 | `[ReadOnly]`, `[ShowInInspector]` |
| 빈 칸 검사 | `[Required]` |
| 범위 제한 | `[Clamp]`, `[MinMaxSlider]` (한 값의 슬라이더는 Unity의 `[Range]`) |
| 시험 버튼 | `[Button]` |

조건부 칸(`ShowField`, `HideField`, `ConditionalField` 들), 태그 드롭다운(`TagDropdown`), 도움말 상자(`HelpBox`, `MessageBox`)는 쓰지 않는다.

## 1. 읽기 전용

### 직렬화된 필드: `[ReadOnly]`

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

### 직렬화되지 않는 상태: `[ShowInInspector]`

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

## 2. 빈 칸 검사: `[Required]`

씬이나 프리팹에서 꼭 연결해야 하는 참조 칸에 붙인다. 칸이 비어 있으면 인스펙터에서 그 칸 아래에 빨간 상자로 늘 보인다. `UnityEngine.Object`를 받는 칸(컴포넌트, 프리팹, 에셋)에만 붙는다.

`[Required(throwValidationError: true)]`로 두면 검사가 돌 때 빈 칸마다 콘솔에 오류가 찍힌다. 검사는 두 때에 돈다.

- 메뉴 Tools > EditorValidation > Validate Open Scenes(열린 씬), Validate All(빌드 씬과 프리팹, ScriptableObject 전부)
- 빌드할 때. `buildKiller: true`까지 두면 빈 칸이 하나라도 있을 때 빌드가 멈춘다.

플레이 버튼을 누를 때 저절로 도는 검사는 없다. 그래서 플레이 전에 Tools > EditorValidation > Validate Open Scenes를 한 번 누르고 콘솔에 빨간 줄이 없는지 본다.

```csharp
using EditorAttributes;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField, Required(throwValidationError: true)] private GameObject enemyPrefab;

    [SerializeField, Required(throwValidationError: true, buildKiller: true)] private Transform spawnPoint;
}
```

## 3. 범위 제한: `[Clamp]`, `[MinMaxSlider]`

숫자 칸에 넣을 수 있는 값을 정한다.

- 한 값을 슬라이더로 고르게 하려면 Unity의 `[Range(최소, 최대)]`를 쓴다.
- `[Clamp(최소, 최대)]`는 슬라이더 없이 칸에 친 값을 범위 안으로 되돌린다. `Range`와 달리 `Vector2`, `Vector3`, `Vector4`에도 붙고, `Clamp(-10f, 10f, -5f, 5f)`처럼 축마다 범위를 따로 줄 수 있다.
- `[MinMaxSlider(최소, 최대)]`는 `Vector2`나 `Vector2Int` 하나를 최소와 최대 두 손잡이의 슬라이더로 그린다. x가 아래 끝, y가 위 끝이다.

셋 다 인스펙터에서 고칠 때만 막는다. 코드가 넣는 값은 막지 않는다.

```csharp
using EditorAttributes;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField, Range(0f, 20f)] private float moveSpeed = 5f;

    [SerializeField, Clamp(1, 10)] private int maxJumps = 2;

    [SerializeField, MinMaxSlider(0f, 5f)] private Vector2 respawnDelay = new Vector2(1f, 3f);
}
```

## 4. 시험 버튼: `[Button]`

메서드에 붙이면 인스펙터 아래쪽에 그 메서드를 부르는 버튼이 생긴다. 인자가 있는 메서드는 버튼 밑에 인자 칸이 함께 나온다.

플레이 중에만 누르게 하려면 조건 이름과 `ConditionResult.EnableDisable`을 준다. 조건이 거짓이면 버튼이 회색이 되어 눌리지 않는다. 조건에는 bool 필드, 속성, 메서드의 이름을 `nameof`로 준다.

```csharp
using EditorAttributes;
using UnityEngine;

public class DebugCheats : MonoBehaviour
{
    private bool IsPlaying => Application.isPlaying;

    [Button(nameof(IsPlaying), ConditionResult.EnableDisable, buttonLabel: "점수 100 더하기")]
    private void AddTestScore()
    {
        Debug.Log("점수 100을 더했다");
    }
}
```

`[Button]`도 `[ShowInInspector]`처럼 기본 인스펙터나 `EditorAttributes.Editor.EditorExtension`을 상속한 에디터에서만 그려진다.
