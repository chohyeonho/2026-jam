# Cinemachine 3D 샘플: 플레이어와 카메라 구성

이 폴더의 파일은 Unity Technologies의 Cinemachine 패키지 샘플에서 그대로 가져왔다. 로직은 바꾸지 않았다. 파일은 클론에서 바이트 그대로 복사했고, .meta와 GUID도 원본 그대로다.

- 출처: https://github.com/Unity-Technologies/com.unity.cinemachine
- ref: main. 6.7.0 태그나 가지는 공개 저장소에 없다. 커밋은 e0d8a1aa91e091cf6b38386dcbdcd9f33820a436이다.
- 그 커밋의 com.unity.cinemachine/package.json version은 3.1.9-pre.1이다. 프로젝트의 Cinemachine 6.7.0은 Unity 6.7 에디터에 포함된 같은 Cinemachine 3 계열이다.
- 원본 씬: com.unity.cinemachine/Samples~/3D Samples/ThirdPersonWithAimMode.unity
- 이 폴더 아래 경로는 원본 com.unity.cinemachine/Samples~ 아래 경로와 같다(Shared Assets/...). 3D 샘플 씬들은 Samples~/3D Samples에 있고, 그 씬들이 쓰는 파일은 Samples~/Shared Assets에 있다.
- 라이선스: Unity Companion License. 같은 폴더의 LICENSE.md는 원본 com.unity.cinemachine/LICENSE.md 그대로다.

## 들인 것

- Shared Assets/Prefabs/Player.prefab, Animated Cameron.prefab
- Shared Assets/Scripts/SimplePlayerController.cs, SimplePlayerAnimator.cs, SimplePlayerAimController.cs, AimCameraRig.cs, CursorLockManager.cs
- Shared Assets/Scripts/Teleporter.cs: SimplePlayerController.cs가 구현하는 ITeleportable이 이 파일에 있어 컴파일에 필요하다
- Shared Assets/Cameron/Model/Cameron_Model.fbx, CameronSimpleController.controller
- Shared Assets/Cameron/Animations/Cameron@Idle, Walk, Run, Jump, StrafeLeft, StrafeRight.fbx
- Shared Assets/Materials/Cameron_Material.mat
- Shared Assets/Textures/Cameron_Material_Base_Color.png

## 뺀 것

- 무기: SimplePlayerShoot.cs, Bullet.prefab, SimpleBullet.cs, Blue.mat
- 표적과 조준 UI: Aim Target Manager.prefab, AimTargetManager.cs, ExpandingAimReticle.cs
- 적: Boss Enemy Variant.prefab, Enemy.prefab, LookAtTarget.cs, Cameron_Enemy_Material.mat, GreyTransparent.mat
- 도움말 UI: HelpUI.prefab, SamplesHelpUI.cs, SamplesDynamicUI.cs, Shared Assets/UI 아래 파일
- 무대: Checkerboard Stage.prefab, Lighting.prefab, Wall Section.prefab, Checkerboard.mat, Grey.mat, checkerboard.png. 샘플 씬은 따로 만든다.
- 씬 파일 자체: 위의 뺀 것을 참조해 끊긴 참조가 남으므로 들이지 않았다. 카메라 구성(Camera Rig, Free Camera, Aim Camera, Main Camera, CursorLock Manager)은 패키지 컴포넌트와 위 스크립트로 다시 꾸민다.
