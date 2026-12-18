# 시험

시험은 쓰고 싶은 사람만 쓴다. 안 쓰는 사람은 이 문서를 몰라도 된다.

## 어디에 두나

- 시험 파일은 `Assets/Tests/Editor/` 아래에 둔다. 폴더 이름이 `Editor`이므로 Unity가 시험을 에디터 쪽 코드(Assembly-CSharp-Editor)로 묶고, 시험 도구(NUnit, Test Runner)도 그대로 쓸 수 있다.
- 어셈블리 정의(.asmdef)는 만들지 않는다. 이 저장소는 폴더로만 코드를 가른다. 어셈블리 정의를 두면 그 안의 시험은 게임 코드를 부를 수 없다.
- 시험은 게임 코드(`Assets/Scripts/` 아래)의 클래스를 그대로 부른다. 본보기는 `Assets/Scripts/Core/Score.cs`와 그 시험 `Assets/Tests/Editor/ScoreTests.cs`이다.
- 시험 클래스에는 `using NUnit.Framework;`를 쓰고, 시험 메서드마다 `[Test]`를 붙인다.

```csharp
using NUnit.Framework;

public class ScoreTests
{
    [Test]
    public void Add_PointsAreSummed()
    {
        var score = new Score();
        score.Add(10);
        score.Add(5);
        Assert.AreEqual(15, score.Total);
    }
}
```

## 어떻게 돌리나

1. Unity에서 Window > General > Test Runner를 연다.
2. EditMode 탭을 고른다.
3. Run All을 누르거나, 돌릴 시험을 골라 Run Selected를 누른다.
4. 초록 표시는 통과, 빨강 표시는 실패이다. 실패한 시험을 누르면 아래에 까닭이 나온다.

## 되는 것과 안 되는 것

- EditMode 시험: 된다. 게임을 실행하지 않고 클래스의 동작을 확인한다. 점수 계산처럼 Unity에 기대지 않는 순수 C# 코드를 시험하기에 알맞다.
- PlayMode 시험(게임을 실행하며 프레임을 넘기는 시험, `[UnityTest]`): 이 저장소에서는 게임 코드를 시험할 수 없다. `[UnityTest]`는 `Editor` 폴더 밖에서 컴파일되지 않고, 어셈블리 정의를 두면 돌기는 하나 그 안에서 게임 코드를 부를 수 없다. 프레임이 필요한 동작은 직접 플레이해 확인한다.
- `Editor` 폴더 밖(`Assets/Tests/` 바로 아래 등)에 시험을 두지 않는다. 게임 코드에 섞여 컴파일 오류가 나거나 빌드에 들어간다.
