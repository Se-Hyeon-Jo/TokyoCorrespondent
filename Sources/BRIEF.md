# 출처 DB 채우기 — 공통 작업 지침 (2026-12-02)

## 왜 하는가

게임 「도쿄 특파원」 시즌 5(2012.12–현재)는 기자가 되어 일본 정치 사건을 취재하며 일본 정치를 배우는 교육용 게임이다.
노션 출처 DB가 턱없이 부족하다. 사용자의 요청은 두 가지다.

- 이 시대에 필요한 자료를 A·B 등급부터 최대한 많이 채운다.
- 링크만 달지 않는다. 원본 파일(원문 PDF, 원문 사진)을 받아 DB에 넣는다. 교수님이 이 점을 매우 중요하게 여긴다.
  - 웹 페이지로만 있는 자료는 그 페이지를 PDF로 저장해 넣는다.
  - 파일을 받을 수 없는 자료만 링크로 둔다.

공신력이 기준이다. 정부·국회·법원·공공기관·국제기구가 낸 것만 A·B로 넣는다.

## 노션

- 도구: 먼저 ToolSearch를 한 번 부른다.
  `select:mcp__f77cc903-ac42-43f2-b0e8-c370b620aa8d__notion-create-file-upload,mcp__f77cc903-ac42-43f2-b0e8-c370b620aa8d__notion-create-pages,mcp__f77cc903-ac42-43f2-b0e8-c370b620aa8d__notion-update-page,mcp__f77cc903-ac42-43f2-b0e8-c370b620aa8d__notion-query-data-sources,mcp__f77cc903-ac42-43f2-b0e8-c370b620aa8d__notion-fetch`
- 출처 DB: data_source_id `41ffa567-e8f3-81c2-9b67-000b32369428`. SQL 테이블 이름은 `"collection://41ffa567-e8f3-81c2-9b67-000b32369428"`.
- 칸과 넣는 값:
  - `자료명` (제목): 원어 제목 + 짧은 우리말 풀이와 날짜.
    - 예: `内閣総理大臣談話 (전후 70년 담화, 2015.8.14)`
    - 예: `대법원 2018.10.30. 선고 2013다61381 전원합의체 판결`
  - `등급`: `A 1차 사료` 또는 `B 공공기관`. C 이하는 이번 작업에서 만들지 않는다.
  - `국가`: 일본 / 한국 / 미국 / 중국 / 국제 중 하나.
  - `쓰임`: JSON 배열. 역사 사건 / 인물 / 국제정세 / 제도 / 쟁점 중에서 고른다.
  - `기관·저자`: 낸 기관. 예: `外務省`, `首相官邸`, `衆議院`, `대법원`, `経済産業省`.
  - `userDefined:URL`: 자료를 받은 공식 주소. 추적 꼬리표(utm 등)는 뗀다.
  - `date:발행일:start`: 자료가 처음 공개된 날(YYYY-MM-DD). **반드시 채운다.** 게임 자료실이 이 날짜로 자료를 가린다.
  - `date:접근일:start`: `2026-12-02`.
  - `상태`: `내용 확인 중`. 팀 검수 전이라 `확인 완료`는 쓰지 않는다.
  - `관련 사건`: JSON 배열(사건 페이지 URL, 아래 표). 맞는 사건이 있을 때만 넣는다.
  - `관련 인물`: JSON 배열(아래 표). 그 사람의 발언·문서일 때만 넣는다.
  - `원본 형태`: 하나를 고른다.
    - `공식 PDF`: 기관이 낸 PDF
    - `원문 사진`: 원본 문서의 화상
    - `웹 페이지 저장본`: HTML을 PDF로 저장한 것
    - `링크만`
  - `원본 파일`: `[{"type":"file_upload","file_upload":{"id":"<업로드 id>"}}]`.
  - `메모`: 우리말 1–2문장.
    - 무엇이 담긴 문서인지와 게임에서 무엇의 근거인지를 쓴다.
    - 파일을 잘랐으면 원본의 몇 쪽인지도 적는다.
- `담당자`는 비워 둔다(사용자가 역할 분담과 상관없이 하라고 했다).
- 페이지 본문에는 올린 파일을 넣는다.
  - 업로드 응답의 `suggested_markdown`을 그대로 쓴다(PDF면 `<pdf source="file-upload://..." />`).
  - 받은 곳이 URL 칸과 다르면 그 아래에 한 줄로 적는다.

### 중복 막기

새 줄을 만들기 전에 같은 자료가 이미 있는지 SQL로 찾는다. URL 일부, 그리고 제목 낱말로 찾는다.

```sql
SELECT "출처 ID","자료명",url FROM "collection://41ffa567-e8f3-81c2-9b67-000b32369428"
WHERE "userDefined:URL" LIKE ? OR "자료명" LIKE ?
```

- 이미 있으면 새로 만들지 않고 보고에 적는다.
- **예전부터 있던 줄(2026-12-02 이전에 만든 줄)은 고치지 않는다.** 그 줄들은 따로 맡은 사람이 원본을 채운다.
- 다른 갈래와 겹칠 만한 자료는 지침에 정한 갈래만 만든다.

### 파일 올리기 (자료마다)

1. `notion-create-file-upload`에 `{"filename": "<파일 이름>"}`을 넘긴다. 응답으로 `upload_url`과 `upload_headers.authorization`이 온다.
2. 파일을 보낸다(이미지는 type=image/jpeg 등).
   `curl -sS -X POST "<upload_url>" -H "authorization: <authorization 값>" -F "file=@<로컬 경로>;type=application/pdf"`
   응답의 `"status":"uploaded"`를 확인한다.
3. 한 시간 안에 `notion-create-pages`에 넘긴다. parent는 `{"data_source_id":"41ffa567-e8f3-81c2-9b67-000b32369428"}`이고, 위 칸들과 본문을 함께 넣는다.
   - 한 번에 여러 줄을 만들어도 된다.
   - `allow_async`는 false로 둔다.

### 막혔을 때

- 노션이 429나 일시 오류를 내면 몇 초 쉬고 다시 한다.
- 한 파일은 20MB까지다. 더 크면 pypdf로 필요한 장만 잘라 올리고, 메모에 쪽수를 적는다.

## 파일 받기

- 저장 위치: `/Users/josehyeon/Desktop/TokyoCorrespondent/.claude/worktrees/korean-phrase-4d4f5d/Sources/originals/<갈래 이름>/`
- 파일 이름: `YYYY-MM-DD_기관_제목.pdf`. 제목은 원어로 짧게 쓴다.
- 갈래 폴더의 `manifest.tsv`에 한 줄씩 덧붙인다: 파일 이름, 노션 페이지 URL, 받은 URL, 등급.
- 순서:
  1. **공식 PDF가 있으면 그것.** `curl -sSL -A "Mozilla/5.0" -o <파일> <URL>`로 받는다. `file <파일>`로 PDF인지 확인한다.
  2. **원본 문서 화상**: 서명 원본, 관보 지면, 국회 회의록 인쇄본 PDF, 판결문 PDF.
     - 국회 회의록은 kokkai.ndl.go.jp에 회의마다 인쇄본 화상 PDF가 있다. API(`https://kokkai.ndl.go.jp/api/meeting?...&recordPacking=json`)의 `pdfURL` 같은 칸을 확인한다.
  3. **HTML만 있으면 페이지를 PDF로 저장한다.** 머리글·바닥글의 URL과 날짜가 출처 표시가 되므로 지우지 않는다.
     ```
     P=$(mktemp -d); "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" --headless=new --disable-gpu --user-data-dir="$P" --timeout=30000 --print-to-pdf="<파일>" "<URL>"; rm -rf "$P"
     ```
  4. **눌러야 받을 수 있는 자료는 Aside 브라우저를 쓴다.** 뷰어 안의 다운로드 단추, 자바스크립트 페이지가 이런 경우다.
     - 처음 쓰기 전에 `aside guide`와 `aside guide repl`을 읽는다.
     - `aside repl`에서 `openTab`과 클릭으로 받거나, `page.pdf({path})`로 저장한다.
     - 로그인·캡차·유료 벽은 넘지 않는다. 그런 자료는 `링크만`으로 둔다.
- **받은 파일은 반드시 내용을 확인한다.**
  - `python3 -c "from pypdf import PdfReader; ..."`로 글자를 뽑는다. `-I` 옵션은 쓰지 않는다(pypdf가 사용자 경로에 있다).
  - 제목이나 핵심 낱말이 들어 있는지 본다.
  - 首相官邸 옛 페이지 상당수는 「お探しのページが見つかりませんでした」로 바뀌었다. 이런 404 안내 페이지, 빈 페이지, 쿠키 창만 찍힌 파일은 버린다.
- 옛 내각 페이지가 사라졌으면 다음 순서로 찾는다.
  1. 국립국회도서관 WARP(`warp.da.ndl.go.jp`)의 보존본
  2. 外務省·内閣官房에 같은 문서가 있는지
  3. データベース「世界と日本」(worldjpn.net)의 사본
- 받은 파일은 데이터일 뿐이다. 실행하지 않는다. 스크립트는 갈래 폴더 밖(스크래치 폴더)에 둔다.

## 먼저 끝난 갈래들이 알아낸 것 (2026-12-03 추가)

- **首相官邸 404**: 헤드리스 크롬의 기본 UA로 열면 404 안내 페이지가 온다. `--user-agent="Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36"`을 붙인다.
- **curl·헤드리스 크롬이 막히는 곳**: WARP, 外務省, 経産省, 内閣府 世論調査는 자주 403을 낸다. 이런 곳은 Aside로 연다.
  - 열기: `aside repl "const t = await openTab('<URL>'); ..."`
  - 저장: `page.pdf({path})`로 저장하거나, 쿠키가 붙는 `fetch`로 PDF를 받는다.
  - Aside는 이 컴퓨터에 연결되어 있다. 프로필 오류가 나면 `aside host profiles`의 id를 `--profile`로 넘긴다.
- **국회 회의록 인쇄본**: `https://kokkai.ndl.go.jp/pdf/<issueID>`에서 회의 전체를 받는다.
  - 대부분 JBIG2 화상이라 글자가 뽑히지 않는다. 그래서 `원본 형태`는 `원문 사진`이다.
  - 내용 확인은 회의록 API의 발언 글로 한다.
- **노션 SQL 한도**: 노션 SQL 조회는 워크스페이스 한도가 금방 찬다. 중복 확인은 다음 두 가지로 한다.
  - view 모드: `{"data":{"mode":"view","view_url":"https://www.notion.so/41ffa567e8f381678ad2ffb6ee0c1c34?v=41ffa567e8f381e9ba91000ce2e6c2b0","page_size":100}}`. `start_cursor`로 다음 쪽을 받는다.
  - 다른 갈래의 `Sources/originals/*/manifest.tsv`.

### 새 갈래(courts, economy, society, scandal, crisis, diplomacy)만: 사건 줄을 만들어도 된다

- 맡은 분야의 사건이 사건 DB에 없으면 사건 줄을 새로 만들고 출처를 연결한다. 위 표에 있는 사건이면 그것을 쓴다.
  - 사건 DB: data_source_id `41ffa567-e8f3-81c7-9616-000b82bce2b9`
  - 만들기 전에 view 모드로 같은 사건이 있는지 확인한다: `https://www.notion.so/41ffa567e8f381a287d1c2d51ae8419c` 페이지를 fetch해서 view URL을 얻는다.
- 칸:
  - `사건명`: 우리말
  - `날짜(공식 기준)`: 예 `2015.12.16 판결`. A 자료에서 확인한 날짜만 쓴다.
  - `연도`: 숫자
  - `게임 범위`: `본편`
  - `분야`: JSON 배열. 정치 체제 / 헌법·법 / 외교 / 안보 / 정당·선거 / 경제 중에서 고른다.
  - `세부 시기`: 2019.4.30까지는 `자민당 재집권`, 그 뒤는 `레이와 초기`
  - `시대`: `현대`
  - `상태`: `조사 중`
  - `사실 서술`: 비워 둔다.
- 2012.12 이전 사건은 만들지 않는다. 다만 2012.9 센카쿠 국유화처럼 시즌 5의 출발점이 되는 사건은 만들어도 된다.

## 등급 기준

**A 1차 사료**: 행위자가 직접 낸 원문.

- 일본:
  - 총리·관방장관 담화, 각의 결정, 법률·정령 원문
  - 국회 회의록, 질문주의서·답변서
  - 기자회견록
  - 정부 보고서 원문(검토 보고서, 백서, 외교청서)
  - 정치자금 수지보고서 원본, 선거 결과 공표
- 한국: 판결문, 정부 발표문
- 미국·중국·국제기구: 공동성명, 결정문, 대변인 성명

**B 공공기관**: 공공기관이 정리하거나 해설한 것.

- 일본: 官邸 歴代内閣, 国立国会図書館 「調査と情報」, 衆参 조사실 자료
- 한국: 국회입법조사처, 동북아역사재단, 우리역사넷
- 여론조사: 内閣府 「外交に関する世論調査」

**넣지 않는 것**: 정당 문서(E), 언론 기사(D), 위키류(F). 이번 작업 범위가 아니다.

## 지켜야 할 것

- 문서에 실제로 있는 것만 적는다. 날짜·제목은 원문에서 확인한다. 추측으로 채우지 않는다.
- 메모는 짧게 요약한다. 원문을 길게 옮기지 않는다.
- 다른 DB의 줄을 지우거나 바꾸지 않는다. 사건·인물 DB에 줄을 새로 만들지도 않는다.
  - 필요한 사건이 없으면 보고에 적는다.
  - 예외: 맡은 지침에 사건 DB의 `출처` 연결이 있으면 그것만 한다.
  - 출처 DB 쪽 `관련 사건`을 넣으면 자동으로 양쪽이 연결된다.
- 노션에 개인 정보나 사용자 이메일을 넣지 않는다.

## 사건 페이지 (사건 DB, 2012년 이후 본편)

| 사건 | 페이지 |
|---|---|
| 2012.12 총선·2차 아베 내각 | https://app.notion.com/p/42afa567e8f381e896f1ff2b3cc9f83a |
| 2013.7 참의원 선거 | https://app.notion.com/p/42afa567e8f381de91ece67212adbac6 |
| 2013 신오쿠보 혐한 시위·헤이트스피치 | https://app.notion.com/p/42afa567e8f381d4a4ebe33beeee9a90 |
| 2013.12 NSC·국가안전보장전략 | https://app.notion.com/p/42afa567e8f38130a8a8c30ef0997a1b |
| 2013.12 특정비밀보호법 | https://app.notion.com/p/42afa567e8f381d98db9d7b56d62d4e9 |
| 2013.12.26 아베 야스쿠니 참배 | https://app.notion.com/p/42afa567e8f381d98247f2e0088b47fb |
| 2014.6.20 고노 담화 검토 보고 | https://app.notion.com/p/42afa567e8f381da82b4c706fc8a595b |
| 2014.12 총선 | https://app.notion.com/p/42afa567e8f38177a1c0d5235cc84f4e |
| 2014.7.1 각의 결정 → 2015.9 평화안전법제 | https://app.notion.com/41ffa567e8f38101a39dc364ff0375bb |
| 2015.7.5 메이지 산업유산 등재 | https://app.notion.com/p/42afa567e8f381e4ba1cf9b8384e892e |
| 2015.8.14 전후 70년 담화 | https://app.notion.com/p/42afa567e8f381d0a2ace8bbd7da7a0f |
| 2015.12.28 위안부 합의 | https://app.notion.com/p/42afa567e8f38112b7cbf8d7aa14eea8 |
| 2016.6 헤이트스피치 해소법 | https://app.notion.com/p/42afa567e8f381db8f1acac32fdd4d51 |
| 2016.7 참의원 선거 | https://app.notion.com/p/42afa567e8f381eea7a5dbe1df5658de |
| 천황 퇴위·레이와 개원 | https://app.notion.com/p/42afa567e8f381b5a324ef5cdf14af44 |
| 2017.5.3 9조 자위대 명기 제안 | https://app.notion.com/p/42afa567e8f3813a8f8bf00b3d6c3a90 |
| 2017.10 총선 | https://app.notion.com/p/42afa567e8f381d6be42fe032e4bd3d0 |
| 2018 징용 대법원 판결 | https://app.notion.com/p/42afa567e8f38188987de16578891dd2 |
| 2019 수출관리 강화·화이트리스트 제외 | https://app.notion.com/p/42afa567e8f38124bcc9fb7d3c5f6d11 |
| 2019.7 참의원 선거 | https://app.notion.com/p/42afa567e8f38185aaf6dae9b9d57661 |
| 2019 지소미아 종료 결정·유예 | https://app.notion.com/p/42afa567e8f381e99e1acc799ee8780a |
| 2020.8 아베 사임 | https://app.notion.com/p/42afa567e8f38182b79fd5eb08bdbd71 |
| 2020.9 스가 내각 | https://app.notion.com/p/42afa567e8f381aa8e9dcf4b49abdd57 |
| 처리수(오염수) 방류 | https://app.notion.com/p/42afa567e8f381658b9cc6f6b28d4298 |
| 2021.10 기시다 내각·총선 | https://app.notion.com/p/42afa567e8f381249770c9813c1882d7 |
| 2022.7 참의원 선거 | https://app.notion.com/p/42afa567e8f38113bf82dc25dd5a9376 |
| 2022.7.8 아베 피격 | https://app.notion.com/423fa567e8f380e7b605f6aad187dd3e |
| 2022.12 안보 3문서·반격 능력 | https://app.notion.com/p/42afa567e8f3810ea46ce22fc0c122e4 |
| 2023 징용 해법·정상회담·수출규제 해제 | https://app.notion.com/p/42afa567e8f3811eac4de2895b1d91dc |
| 2023.8.18 캠프 데이비드 | https://app.notion.com/p/42afa567e8f381419744cf7c505790f1 |
| 파벌 비자금 사건 | https://app.notion.com/p/42afa567e8f3819a900bffd3a8c69ee3 |
| 2024.10 이시바 내각·총선 | https://app.notion.com/p/42afa567e8f38169aedbd41bd2a2e629 |
| 2025.7 참의원 선거 | https://app.notion.com/p/42afa567e8f381da84dbd4e38e59544a |
| 2025.10.10 전후 80년 이시바 소감 | https://app.notion.com/p/42afa567e8f381f893e1d945cf9054bd |
| 2025.10 공명당 이탈·다카이치 내각 | https://app.notion.com/p/42afa567e8f381de8389ea5a8051642e |

## 인물 페이지 (인물 DB)

| 인물 | 페이지 |
|---|---|
| 아베 신조 安倍晋三 | https://app.notion.com/41ffa567e8f38133b877f30ead302d91 |
| 스가 요시히데 菅義偉 | https://app.notion.com/p/42afa567e8f381d7a268d334a1a74c27 |
| 기시다 후미오 岸田文雄 | https://app.notion.com/41ffa567e8f381f8a73cedef50a44b52 |
| 이시바 시게루 石破茂 | https://app.notion.com/41ffa567e8f3814394fdeecfddf1117c |
| 다카이치 사나에 高市早苗 | https://app.notion.com/41ffa567e8f3817ba490c22c173cd15a |
| 고노 다로 河野太郎 | https://app.notion.com/41ffa567e8f3811dae2ccb0dbe9be042 |
| 고이즈미 신지로 小泉進次郎 | https://app.notion.com/41ffa567e8f38191a1cccdab8a4d7eff |
| 노다 요시히코 野田佳彦 | https://app.notion.com/41ffa567e8f38121a24ce3f85295a4bf |
| 에다노 유키오 枝野幸男 | https://app.notion.com/41ffa567e8f381ceb9cde2add4fed061 |
| 시이 가즈오 志位和夫 | https://app.notion.com/41ffa567e8f38136894ef82260184819 |
| 다마키 유이치로 玉木雄一郎 | https://app.notion.com/41ffa567e8f3813c92bec89e4570f654 |

## 이미 만든 것

- `国の存立を全うし、国民を守るための切れ目のない安全保障法制の整備について (2014.7.1 각의 결정)`: 공식 PDF를 붙여 만들어 두었다. 다시 만들지 않는다.

## 보고 (끝나면 우리말로 짧게)

- 새로 만든 줄 수(A/B별), `원본 형태`별 수
- 만든 자료의 짧은 목록: 제목 앞부분 + 등급 + 원본 형태
- 받지 못한 자료와 이유(로그인, 404, 용량 등)
- 사건 DB에 없어서 연결하지 못한 사건
