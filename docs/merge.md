# 씬과 프리팹 충돌 합치기

씬(.unity)과 프리팹(.prefab)이 두 사람 사이에서 부딪히면 UnityYAMLMerge가 합친다. 저장소의 `.gitattributes`가 그 길을 이미 걸어 두었다.

## 처음 한 번

저장소를 처음 받으면 저장소 폴더에서 한 번 돌린다.

- Windows: `powershell -ExecutionPolicy Bypass -File tools/setup-merge.ps1`
- macOS: `sh tools/setup-merge.sh`

UnityYAMLMerge를 찾지 못했다고 나오면, 그 파일 경로를 뒤에 붙여 다시 돌린다.

## 그래도 못 합쳤을 때

한쪽을 골라 받은 뒤(`git checkout --ours <파일>` 또는 `git checkout --theirs <파일>`), 빠진 쪽의 수정을 Unity에서 다시 한다.

## 부딪히지 않게

같은 씬을 둘이 함께 고치지 않도록, 씬을 고치기 전에 팀에 말한다.
