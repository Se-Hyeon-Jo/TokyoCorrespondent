#!/usr/bin/env bash
# 웹 빌드(Build/Web)를 릴리스에 올리고 Pages 배포를 부른다 → https://se-hyeon-jo.github.io/TokyoCorrespondent/3d/
# (사이트 첫 주소는 화면 프로토타입 /prototype/ 으로 간다. 배치는 .github/workflows/deploy-web.yml 참고)
#   bash Tools/deploy-web.sh          빌드부터 (4~6분)
#   bash Tools/deploy-web.sh --no-build   이미 있는 Build/Web 만 올림
# gh-pages 는 매번 커밋 하나로 덮어쓴다(빌드 결과물이 저장소 기록에 쌓이지 않게)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; cd "$ROOT"
export PATH="$HOME/.local/bin:$PATH"
UNITY=/Applications/Unity/Hub/Editor/6000.6.10f1/Unity.app/Contents/MacOS/Unity
LOG="$ROOT/Logs/web-build.log"; mkdir -p Logs
if [ "${1:-}" != "--no-build" ]; then
  "$UNITY" -batchmode -buildTarget WebGL -projectPath "$ROOT" -executeMethod ProjectSetup.BuildWeb -logFile "$LOG" </dev/null || { echo "웹 빌드 실패: $LOG"; grep -E "error CS|Exception" "$LOG" | head -5; exit 1; }
fi
[ -f Build/Web/index.html ] || { echo "Build/Web/index.html 없음"; exit 1; }
sha=$(git rev-parse --short HEAD)
# 데이터 파일이 100MB를 넘어 git 으로는 못 올린다 → 릴리스(web-latest)에 zip 으로 올리고 Actions 가 Pages 에 배포
zip="$ROOT/Logs/web.zip"; rm -f "$zip"; (cd Build/Web && zip -qr -0 "$zip" .)
repo=Se-Hyeon-Jo/TokyoCorrespondent
gh release view web-latest -R "$repo" >/dev/null 2>&1 || gh release create web-latest -R "$repo" --prerelease --title "웹 빌드 (자동)" --notes "Tools/deploy-web.sh 가 매번 덮어쓴다. 게임: https://se-hyeon-jo.github.io/TokyoCorrespondent/3d/" >/dev/null
gh release upload web-latest "$zip" -R "$repo" --clobber
gh workflow run deploy-web.yml -R "$repo" --ref main
echo "배포 시작: https://se-hyeon-jo.github.io/TokyoCorrespondent/3d/ (main $sha, 1~3분 뒤 반영)"
