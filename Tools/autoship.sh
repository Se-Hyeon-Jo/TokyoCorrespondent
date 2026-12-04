#!/usr/bin/env bash
# Claude Code 작업이 끝날 때(Stop 훅) 부른다.
#  ① 바뀐 것이 있으면 커밋해서 지금 브랜치(보통 main)에 올린다. 팀원이 먼저 올린 게 있으면 받아서 그 위에 얹는다
#  ② 게임 내용(Assets·ProjectSettings·Packages)이 바뀌었으면 뒤에서 웹 빌드 → GitHub Pages 배포
# 이 프로젝트 폴더 밖은 건드리지 않는다
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; cd "$ROOT" || exit 0
export PATH="$HOME/.local/bin:$PATH"
git rev-parse --git-dir >/dev/null 2>&1 || exit 0
case "$(git remote get-url origin 2>/dev/null)" in *Se-Hyeon-Jo/TokyoCorrespondent*) ;; *) exit 0 ;; esac   # 다른 저장소(한공간 등)면 아무것도 안 한다
git add -A
if git diff --cached --quiet; then exit 0; fi
files=$(git diff --cached --name-only)
game=$(printf '%s\n' "$files" | grep -E '^(Assets|ProjectSettings|Packages)/' | head -1)
summary=$(printf '%s\n' "$files" | sed 's|/[^/]*$||' | sort -u | head -4 | tr '\n' ' ')
git commit -q -m "자동 저장: ${summary}

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" || exit 0
mkdir -p Logs   # 푸시 기록을 남길 곳. Unity로 연 적 없는 새 클론·worktree에는 이 폴더가 없어서 예전엔 푸시가 아예 안 됐다
branch=$(git rev-parse --abbrev-ref HEAD)
git pull -q --rebase origin "$branch" 2>/dev/null || git rebase --abort 2>/dev/null   # 팀원이 먼저 올린 게 있으면 받아서 그 위에 얹는다. 충돌하면 되돌리고, 아래 푸시가 실패로 알린다
git push -q origin "HEAD:$branch" 2>"$ROOT/Logs/autoship-push.log" || { echo '{"systemMessage":"⚠️ 자동 푸시 실패: Logs/autoship-push.log"}'; exit 0; }
if [ -n "$game" ] && [ "$branch" = main ] && [ -x /Applications/Unity/Hub/Editor/6000.6.10f1/Unity.app/Contents/MacOS/Unity ]; then   # 웹 빌드는 Unity가 있는 이 맥의 main 에서만
  lock="$ROOT/Logs/web-deploy.lock"
  if [ -e "$lock" ] && kill -0 "$(cat "$lock")" 2>/dev/null; then touch "$ROOT/Logs/web-deploy.again"; echo '{"systemMessage":"올림 완료. 웹 빌드가 이미 도는 중이라 끝나면 한 번 더 배포합니다."}'; exit 0; fi
  nohup bash -c "echo \$\$ > '$lock'; while :; do rm -f '$ROOT/Logs/web-deploy.again'; bash '$ROOT/Tools/deploy-web.sh' >> '$ROOT/Logs/web-deploy.log' 2>&1; [ -e '$ROOT/Logs/web-deploy.again' ] || break; done; rm -f '$lock'" >/dev/null 2>&1 &
  echo '{"systemMessage":"GitHub에 올렸습니다. 웹 빌드·배포를 뒤에서 시작했습니다(5분 안팎)."}'
else
  echo '{"systemMessage":"GitHub에 올렸습니다."}'
fi
exit 0
