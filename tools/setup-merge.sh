#!/bin/sh
# Unity 씬과 프리팹 충돌을 UnityYAMLMerge가 합치도록, 이 저장소의 git에 merge 드라이버를 넣는다(macOS).
# 쓰는 법(저장소 폴더에서 한 번): sh tools/setup-merge.sh ["<UnityYAMLMerge 경로>"]

version=6000.7.0f1
tail=Unity.app/Contents/Tools/UnityYAMLMerge

# 찾는 차례: 인자 > /Applications > ~/Applications
found=""
for c in "$1" "/Applications/Unity/Hub/Editor/$version/$tail" "$HOME/Applications/Unity/Hub/Editor/$version/$tail"; do
  if [ -n "$c" ] && [ -f "$c" ]; then
    found=$c
    break
  fi
done

if [ -z "$found" ]; then
  echo 'UnityYAMLMerge를 찾지 못했습니다. 경로를 넣어 다시 돌리세요: sh tools/setup-merge.sh "<UnityYAMLMerge 경로>"'
  exit 1
fi

# 이 스크립트가 있는 저장소(tools의 위 폴더)에만 넣는다.
repo=$(cd "$(dirname "$0")/.." && pwd)
git -C "$repo" config --local merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)" || exit 1
git -C "$repo" config --local merge.unityyamlmerge.driver "\"$found\" merge -h -p --force %O %B %A %A" || exit 1

# 넣은 두 값을 찍는다.
git -C "$repo" config --local --get merge.unityyamlmerge.name
git -C "$repo" config --local --get merge.unityyamlmerge.driver
