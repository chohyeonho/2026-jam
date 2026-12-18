# 브랜치와 합치기

잼에서 모두가 같은 길로 일해, 서로의 작업이 엉키지 않고 합치기 전에 한 번 보이게 하려고 둔 규칙이다.

- 기능마다 `develop`에서 가지를 딴다.
- 가지 이름은 `종류/설명`으로 쓴다.
  - 종류: `feature`, `bugfix`, `hotfix`, `release`, `chore`
  - 설명: 소문자 영어, 숫자, 하이픈만 쓴다. 예: `feature/player-jump`
- `develop`과 `main`에는 바로 push하지 않는다.
- 작업이 끝나면 `develop`으로 PR을 열고, 승인을 받은 뒤 합친다.
