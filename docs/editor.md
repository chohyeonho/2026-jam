# 코드 편집기

이 팀은 코드 편집기로 VS Code를 씁니다. 아래대로 하면 모두 같은 편집기와 확장으로 시작할 수 있습니다.

## 1. VS Code 설치

https://code.visualstudio.com 에서 받아 설치합니다.

## 2. 확장 세 개 설치

- Unity (`visualstudiotoolsforunity.vstuc`)
- C# Dev Kit (`ms-dotnettools.csdevkit`)
- Yarn Spinner (`SecretLab.yarn-spinner`)

이 저장소 폴더를 VS Code로 열면, 저장소의 `.vscode/extensions.json`에 적힌 추천 확장을 설치하라는 알림이 뜹니다. 알림에서 설치를 누르면 세 개가 한 번에 들어갑니다.

## 3. Unity에서 VS Code를 편집기로 고르기

1. Unity에서 Edit > Preferences(맥은 Unity > Settings)를 엽니다.
2. External Tools > External Script Editor에서 Visual Studio Code를 고릅니다.
3. 목록에 Visual Studio Code가 없으면 Window > Package Manager에서 Visual Studio Editor 패키지(`com.unity.ide.visualstudio`)가 설치되어 있는지 확인합니다. 이 저장소의 `Packages/manifest.json`에는 이 패키지가 이미 들어 있으므로 보통은 따로 설치할 필요가 없습니다.

## 4. 확인

Unity의 Project 창에서 스크립트를 두 번 누르면 VS Code로 열립니다.
