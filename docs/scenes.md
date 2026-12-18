# 씬

게임은 씬 세 개로 나뉜다. 넘어갈 때 씬을 바꾼다.

| 씬 | 쓰임 | 넘기는 버튼 |
| --- | --- | --- |
| `Assets/Scenes/DoNotBuild/Title.unity` | 처음 화면. 제목과 시작 | 시작 -> Game |
| `Assets/Scenes/DoNotBuild/Game.unity` | 실제 게임 | 끝내기 -> Result |
| `Assets/Scenes/DoNotBuild/Result.unity` | 끝난 뒤 점수를 보인다 | 다시 -> Title |

이 씬들은 모두 `Assets/Scenes/DoNotBuild/`로 옮겨 빌드 목록(File > Build Profiles의 씬 목록)에서 뺐다(주문 219). 그래서 실제 빌드에서는 Title -> Game -> Result 넘기기가 돌지 않으며, 이는 의도한 것이다.

## 씬마다 맡는 사람

씬 파일은 두 사람이 함께 고치면 병합이 거의 안 된다. 잼을 시작할 때 씬마다 맡을 사람을 한 명씩 정하고, 그 씬은 그 사람만 고친다. 다른 사람은 프리팹을 만들어 넘기고, 맡은 사람이 씬에 놓는다.

| 씬 | 맡는 사람 |
| --- | --- |
| Title | (정해서 적기) |
| Game | (정해서 적기) |
| Result | (정해서 적기) |

## 씬 넘기기: SceneLoader

`Assets/Scripts/Core/SceneLoader.cs`

1. 버튼(또는 아무 오브젝트)에 `SceneLoader`를 붙인다.
2. 인스펙터의 **Next Scene** 칸에 넘어갈 씬 이름을 쓴다(예: `Game`). 그 씬은 빌드 목록에 있어야 한다.
3. 버튼의 **On Click ()**에 그 오브젝트를 끌어다 놓고 `SceneLoader > Load`를 고른다.

코드에서 넘기려면 `GetComponent<SceneLoader>().Load()`를 부르거나 `SceneManager.LoadScene("Result")`를 바로 부른다.

## 점수 넘기기: LastScore

`Assets/Scripts/Core/LastScore.cs`

씬이 바뀌면 그 씬의 오브젝트는 사라진다. 점수는 어느 씬에도 속하지 않는 `LastScore`에 담아 넘긴다.

- Game 씬에서 게임이 끝날 때: `LastScore.Set(점수);` 를 부른 뒤 Result로 넘긴다.
- Result 씬에서 읽을 때: `LastScore.Value`.
- Result 씬의 `ScoreText`에 붙은 `LastScoreText`가 씬이 열릴 때 `LastScore.Value`를 글자로 보인다. 글 모양은 인스펙터의 **Format** 칸(`{0}` 자리에 점수)에서 바꾼다.

세 씬의 글자(제목, 점수, 단추 글자)는 모두 TextMeshPro(`TextMeshProUGUI`)다. 글꼴은 아직 TMP 기본 `LiberationSans SDF`이고, 한글은 Windows의 맑은 고딕을 대신 빌려 그린다. 맑은 고딕이 없는 곳에서도 보이도록 나눔고딕 글꼴 에셋을 들여와 바꿀 차례다.

`LastScore`는 디스크에 저장하지 않는다. 게임을 끄면 사라진다. 최고 점수처럼 남겨야 하는 값은 저장 쪽에서 다룬다.
