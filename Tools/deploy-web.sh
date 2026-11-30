#!/usr/bin/env bash
# 웹 빌드(Build/Web)를 gh-pages 브랜치에 올린다 → https://se-hyeon-jo.github.io/TokyoCorrespondent/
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
big=$(find Build/Web -type f -size +95M | head -1); [ -z "$big" ] || { echo "100MB 넘는 파일이 있어 GitHub에 못 올림: $big"; exit 1; }
sha=$(git rev-parse --short HEAD)
tmp="$(mktemp -d)"; cp -R Build/Web/. "$tmp/"; touch "$tmp/.nojekyll"
cd "$tmp"; git init -q -b gh-pages; git config user.name "$(git -C "$ROOT" config user.name)"; git config user.email "$(git -C "$ROOT" config user.email)"
git add -A; git commit -q -m "웹 빌드 ($sha)"
git push -q -f "$(git -C "$ROOT" remote get-url origin)" gh-pages
cd "$ROOT"; rm -rf "$tmp"
echo "배포함: https://se-hyeon-jo.github.io/TokyoCorrespondent/ (main $sha)"
