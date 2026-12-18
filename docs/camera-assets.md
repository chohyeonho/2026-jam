# 카메라와 에셋 참조

카메라가 플레이어를 따라가고 흔들리는 일은 Cinemachine으로 한다. Unity 6000.7에서는 Cinemachine이 편집기에 딸린 패키지라 판이 6.7.0이다(3.x의 다음, 쓰는 법은 같다). 카메라 스크립트를 따로 짜지 않는다.

## 플레이어 따라가기

Hierarchy에서 GameObject > Cinemachine > Cinemachine Camera를 만든다. 그러면 Main Camera에 Cinemachine Brain이 붙고, 이제 Main Camera는 직접 움직이지 않는다. 새 Cinemachine Camera의 Tracking Target 칸에 플레이어를 끌어 넣고, Position Control을 Position Composer로 둔다. 2D 게임이면 Lens를 Orthographic으로 두고 Orthographic Size로 보이는 넓이를 정한다. 따라가는 부드러움은 Position Composer의 Damping, 플레이어가 화면 어디쯤 있을지는 Dead Zone과 Screen Position으로 맞춘다.

## 영역 안에 가두기 (Confiner 2D)

맵 크기에 맞춘 빈 GameObject에 Polygon Collider 2D(또는 Composite Collider 2D)를 붙이고 Is Trigger를 켠다. Cinemachine Camera에서 Add Extension으로 Cinemachine Confiner 2D를 더하고, Bounding Shape 2D 칸에 그 콜라이더를 끌어 넣는다. 그러면 카메라 화면이 그 모양 밖을 비추지 않는다. 영역 모양이나 Orthographic Size를 실행 중에 바꾸면 Confiner 2D의 InvalidateBoundingShapeCache()를 불러 다시 계산하게 한다.

## 흔들림 (Impulse Source와 Impulse Listener)

Cinemachine Camera에서 Add Extension으로 Cinemachine Impulse Listener를 더한다. 흔들림을 내는 쪽(폭발, 피격 등)의 GameObject에 Cinemachine Impulse Source를 붙이고, Default Velocity와 Impulse Shape로 세기와 모양을 정한다. 흔들 때 그 스크립트에서 `[SerializeField] CinemachineImpulseSource impulse;` 칸에 끌어 넣어 둔 것으로 `impulse.GenerateImpulse();`를 부른다. 리스너의 Channel Mask와 소스의 Channel이 맞아야 흔들린다.

## 그림과 소리 참조

그림(Sprite)과 소리(AudioClip)는 스크립트의 `[SerializeField]` 칸을 만들어 인스펙터에서 끌어 넣어 참조하고, Resources 폴더와 Addressables는 쓰지 않는다.
