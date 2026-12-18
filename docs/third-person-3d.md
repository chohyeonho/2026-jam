# 3D 3인칭 샘플 씬

Cinemachine 3D 샘플을 옮겨 온 3인칭 캐릭터 씬이다. 걷기, 달리기, 점프, 경사로와 계단, 턱에서 떨어지기를 한 씬에서 해 볼 수 있다.

## 씬 여는 법

1. Project 창에서 `Assets/Scenes/Samples/ThirdPerson3D.unity`를 두 번 누른다.
2. Play를 누른다.
3. Game 창을 왼쪽 클릭하면 커서가 잠기고 마우스로 시점을 돌릴 수 있다.

## 조작

| 입력 | 하는 일 |
| --- | --- |
| W, A, S, D | 걷기 (카메라가 보는 쪽 기준) |
| 마우스 | 시점 돌리기 |
| Space | 점프 |
| Left Shift | 달리기 |
| 왼쪽 클릭 | 커서 잠금 |

처음에는 카메라가 +z 쪽을 보므로 W는 +z, D는 +x, A는 -x로 간다.

## 속도와 점프 고치는 자리

Hierarchy의 `Player` 인스턴스에 붙은 `SimplePlayerController`에서 고친다.

| 값 | 지금 값 | 뜻 |
| --- | --- | --- |
| Speed | 2.5 | 걷는 속도 |
| SprintSpeed | 8 | Left Shift를 누르고 있을 때 속도 |
| JumpSpeed | 5 | 점프할 때 위로 나가는 속도 |
| Gravity | 10 | 떨어지는 힘 |

원본 샘플 프리팹은 고치지 말고 씬의 인스턴스 값을 덮어써서 고친다.

## 경사와 계단

`Player`의 `CharacterController`가 정한다.

- Slope Limit 45: 45도보다 가파른 비탈은 못 오른다. 씬의 Ramp30은 30도라 오른다.
- Step Offset 0.3: 높이 0.3까지의 턱은 걸어서 넘는다. 씬의 Step1~4는 한 칸이 0.2라 걸어서 오른다.

씬에 놓인 것:

- Ramp30: x -6, z -0.6에서 z 2.0까지 높이 0에서 1.5로 오르는 30도 경사로.
- LedgeBlock: x -6, z 4, 크기 4 x 1.5 x 4, 윗면 1.5. +z 가장자리(z 6)로 걸어 나가면 땅으로 떨어진다.
- Step1~4와 StairsLanding: x 6, z 0.2부터 0.4 간격, 높이 0.2, 0.4, 0.6, 0.8. 그 끝 StairsLanding(z 2.6) 윗면 0.8.

## 카메라 고치는 자리

Hierarchy의 `Free Camera`(Cinemachine Camera)에서 고친다.

- `CinemachineOrbitalFollow`의 반지름 5: 카메라와 캐릭터 사이 거리.
- Lens의 Field of View 40: 화면에 보이는 넓이.

지금 값이면 1920x1080에서 캐릭터 키가 화면 높이의 약 1/4이다. 캐릭터를 더 크게 보이려면 반지름이나 FOV를 줄인다.

## 입력 잇는 자리

- 움직임, 점프, 달리기: `Assets/InputSystem_Actions.inputactions`의 Player 맵에 있는 Move, Jump, Sprint.
- 시점: `Free Camera`의 `CinemachineInputAxisController`가 마우스 입력을 카메라 축에 잇는다.

키를 바꾸려면 inputactions 파일의 바인딩을 고친다.

## 원본 출처

- 저장소: https://github.com/Unity-Technologies/com.unity.cinemachine 커밋 e0d8a1a
- 패키지 버전: package.json 3.1.9-pre.1
- 라이선스: Unity Companion License
- 옮겨 온 파일과 자세한 출처: `Assets/Samples/Cinemachine3D/SOURCE.md`

## Cameron 머티리얼 덮어쓰기

원본 캐릭터 Cameron의 머티리얼은 Standard 셰이더라 URP에서 분홍색으로 보인다. 원본 머티리얼은 그대로 두고, 씬의 인스턴스에만 URP Lit로 만든 복사본 머티리얼을 덮어썼다.

## 1인칭으로 바꾸고 싶을 때

후보: Showerss First Person Controller (MIT 라이선스).

Package Manager의 Install package from git URL에 다음을 넣어 설치한다.

```
https://github.com/Showerss/unity-first-person-controller.git#v1.0.0
```

이 프로젝트의 Unity 6000.7에서 설치되는지는 아직 확인하지 않았다.
