# 화면 기준: 1920x1080 하나

이 프로젝트의 화면은 1920x1080, 16:9 하나를 기준으로 잡는다. 씬과 UI와 그림은 모두 이 표를 따른다.

| 몫 | 기준 | 어디에 있나 |
| --- | --- | --- |
| 화면 | 기본 1920x1080, 16:9 | ProjectSettings/ProjectSettings.asset의 defaultScreenWidth 1920, defaultScreenHeight 1080 |
| 전체 화면 | 모니터 본래 해상도(defaultIsNativeResolution 1, fullscreenMode 1) | 같은 파일. 창 모드일 때 1920x1080로 뜬다 |
| Game 뷰 | 1920x1080 (Fixed Resolution) | 편집기 Game 뷰의 해상도 칸에서 고른다. 사람마다의 설정이라 저장소에 남지 않는다 |
| UI | Canvas Scaler: Scale With Screen Size, 기준 1920x1080, Match 0.5 | 씬마다 Canvas의 CanvasScaler (m_UiScaleMode 1, m_ReferenceResolution {x: 1920, y: 1080}, m_ScreenMatchMode 0, m_MatchWidthOrHeight 0.5) |
| 글자 | 1080 화면에서 배율 1. 글자 크기는 1920x1080 화면에 보일 픽셀 그대로 적는다 | TMP 글자 크기 |
| 그림 | UI 그림은 1080 화면에서 1배로 보일 픽셀 크기로 그린다 | Assets 아래 UI 그림 |
| 3D 카메라 | 털난 공의 카메라는 원근(FOV 40)이라 이 표 밖이다 | HairyBallSandbox 씬의 카메라 |

이 기준을 맞춘 씬: Assets/Scenes/VN/VNMain.unity, Assets/Scenes/VN/PuzzleStub.unity, Assets/Scenes/Alice/VisualNovelAlice.unity, Assets/Scenes/HairyBallSandbox.unity. Assets/Scenes/DoNotBuild 아래 옛 씬은 이 표 밖이다.

패키지 프리팹 안의 Canvas(예: Yarn Dialogue System)는 패키지 파일을 고치지 않는다. 씬에서 덮어쓸 때만 이 기준으로 둔다.
