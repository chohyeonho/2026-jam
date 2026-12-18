# 남의 코드

## Game-Side-Mobile

- 주소: https://github.com/taha-heidaryfard/Game-Side-Mobile
- 커밋: 5ae801ef7176cc48e72f9df7b8d648fe05afdca4 (main)
- 라이선스: MIT, Copyright (c) 2025 Taxtander (전문은 아래)
- 들인 방식: 원본 프로젝트나 파일을 들이지 않고, 코드를 읽어 로직은 그대로 두고 우리 파일로 다시 적었다. 숫자는 값 에셋 칸으로 뺐고, 기본값은 원본 `Assets/Game Objects/Player/Virtual Guy/Player.prefab`에 직렬화된 값(없으면 코드 안의 값)이다. 각 파일 머리 주석에 원본 경로를 적었다.

### 베낀 파일

| 우리 파일 | 원본 파일 |
|---|---|
| Assets/Scripts/Player/PlayerMovement.cs | Assets/Scripts/Player/PlayerMovement.cs |
| Assets/Scripts/Player/PlayerHealthManager.cs | Assets/Scripts/Player/PlayerHealthManager.cs |
| Assets/Scripts/Player/PlayerKeyboardInput.cs | Assets/Scripts/Player/PlayerMovement.cs의 입력 줄(94, 96, 139) |
| Assets/Scripts/Player/PlayerMoveSettings.cs | Assets/Scripts/Player/PlayerMovement.cs의 숫자와 Player.prefab:139-149 |
| Assets/Scripts/Player/PlayerHealthSettings.cs | Assets/Scripts/Player/PlayerHealthManager.cs의 숫자와 Player.prefab:162 |

원본 `Assets/Scripts/Camera/SmoothCameraFollow.cs`는 베끼지 않고 Cinemachine으로 대신했다(docs/samples.md). 원본 `Assets/Scripts/Player/PlayerVariabls.cs`(UI가 들여다보던 상태 모음)는 베끼지 않고 C# event로 대신했다.

### MIT 전문

```
MIT License

Copyright (c) 2025 Taxtander

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the “Software”), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED “AS IS”, WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
