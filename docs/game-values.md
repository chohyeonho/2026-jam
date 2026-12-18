# 게임 값은 ScriptableObject 에셋에

체력, 속도, 단계 같은 게임 값을 코드를 고치지 않고 인스펙터에서 바로 바꾸게 하려고 정해 둔 방법이다.

- 값은 ScriptableObject 에셋에 둔다. 본보기는 `Assets/Scripts/Player/PlayerStats.cs`와 그것으로 만든 `Assets/ScriptableObjects/Player/PlayerStats.asset`이다.
- 새 값 에셋은 Project 창에서 오른쪽 클릭 > Create > Game > Player Stats처럼 Create 메뉴로 만들고, `Assets/ScriptableObjects/`의 갈래 폴더(플레이어 값이면 `Assets/ScriptableObjects/Player/`)에 둔다. 새 종류가 필요하면 `PlayerStats.cs`를 본떠 `[CreateAssetMenu]`가 붙은 클래스를 하나 더 만든다.
- 컴포넌트는 에셋을 인스펙터로 받아 읽기만 한다. 플레이 중에 에셋 값을 코드로 바꾸지 않는다. 바꾸면 플레이를 멈춰도 에셋에 남는다. 바뀌는 값(지금 체력)은 컴포넌트가 따로 들고 있는다.
- 한 에셋은 한 사람이 맡아 고친다. 둘이 같은 에셋을 고치면 충돌이 난다.

```csharp
using UnityEngine;

public class PlayerMove : MonoBehaviour
{
    [SerializeField] PlayerStats stats;

    void Update()
    {
        var x = Input.GetAxisRaw("Horizontal");
        transform.position += Vector3.right * (x * stats.MoveSpeed * Time.deltaTime);
    }
}
```
