# 저장할 값

최고 점수, 소리 크기처럼 게임을 껐다 켜도 남아야 하는 값을, 팀원마다 다른 키 이름으로 저장하다 서로 덮어쓰지 않게 하려고 정해 둔 꼴이다.

- 저장할 값은 `PlayerPrefs`에 둔다.
- 키 이름은 `SaveKeys` 한 static 클래스에 상수로 모아 두고, 코드에 글자로 직접 쓰지 않는다. 처음 저장할 값이 생긴 사람이 `Assets/Scripts/Common/SaveKeys.cs`를 만들고, 그 뒤로는 저장할 값마다 한 줄을 더한다.
- 값을 바꾼 뒤에는 `PlayerPrefs.Save()`를 부른다. 매 프레임 부르지 말고, 값이 바뀌는 때(판이 끝날 때, 설정 화면을 닫을 때) 한 번 부른다. 부르지 않으면 게임이 갑자기 꺼질 때 값이 남지 않을 수 있다.

```csharp
// Assets/Scripts/Common/SaveKeys.cs
public static class SaveKeys
{
    public const string BestScore = "best_score";
    public const string MasterVolume = "master_volume";
}
```

최고 점수를 저장하고 읽는 예:

```csharp
using UnityEngine;

public static class BestScore
{
    public static int Load() => PlayerPrefs.GetInt(SaveKeys.BestScore, 0);

    // 새 점수가 더 높을 때만 저장한다.
    public static void Submit(int score)
    {
        if (score <= Load()) return;
        PlayerPrefs.SetInt(SaveKeys.BestScore, score);
        PlayerPrefs.Save();
    }
}
```
