# 편의점 참교육 (Convenience Store Showdown)

편의점 알바생이 진상 손님을 **상상 속 격투게임**으로 참교육하는 코믹 액션 게임. Unity 6로 혼자 만든 프로토타입입니다.

### ▶ [웹에서 바로 플레이하기](https://kingsoopark.github.io/convenience-store-showdown/)
PC 브라우저(키보드 필요)에서 바로 실행됩니다. 처음 로딩에 몇 초 걸려요(약 65MB).

![타이틀](docs/images/title.png)
![최종 보스전](docs/images/final-boss.png)
![코인 상점](docs/images/shop.png)

## 게임 소개
하루 2분 동안 진상 손님이 계속 찾아옵니다. 손님은 자기 대사에 맞는 행동(카운터 내리치기, 지폐 던지기, 술 마시기…)을 한 뒤, 알바생의 상상 속 **격투 화면**으로 넘어갑니다.

- **자유 공격 + 스타일 랭크**: 펀치·킥·무기·띄우기·공중 콤보·꽂기를 섞어 끊김 없이 때릴수록 랭크(D~SS)가 올라가 데미지와 점수가 커집니다.
- **진상도 반격**: 머리 위에 "!"가 뜨면 곧 공격합니다. 맞기 직전에 피하면 헛방 후 **반격 기회**.
- **진상 6종 + 약점 무기 6종**: 반말 갑질 · 더럽게 먹는 빌런 · 돈 던지는 빌런 · 구걸 빌런 · 술 취한 진상 · 신권 거스름돈 빌런.
- **코인 상점**: 무기 강화, 체력 단련, 눈치 훈련, 가게 꾸미기(네온 간판·화분·마네키네코).
- **엔딩**: 5일차에 진상 대마왕을 쓰러뜨리면 엔딩. 진행은 저장됩니다.

### 조작
| 키 | 동작 |
|---|---|
| Z / X / C | 펀치 / 킥 / 무기 |
| 방향키 위 | 진상 띄우기 (공중 콤보) |
| 방향키 아래 | 공중의 진상 꽂기 |
| 방향키 좌·우 (WASD) | 대시 |
| 좌·아래·위 | 진상 공격 피하기 |
| Tab / M / Esc | 콤보표 / 음악 / 메뉴 |

## 직접 빌드
- Unity 6000.3.12f1로 프로젝트를 열어 빌드합니다(Windows 빌드 / WebGL 모듈이 있으면 웹 빌드).
- **웹 빌드 후 처리**: WebGL을 압축 없이(`Compression Format: Disabled`) 빌드한 뒤, [`web/index.html`](web/index.html)을 빌드 폴더의 `index.html`로 덮어쓰면 창 크기에 맞는 페이지가 됩니다. 웹 버전은 `gh-pages` 브랜치에 올려 GitHub Pages로 서비스합니다.
- 테스트용 실행 옵션(Windows): `-finalday`(최종일로 점프), `-reset`(저장 삭제), `-notitle`(타이틀 건너뛰기).

## 다른 컴퓨터에서 이어서 작업하기
1. **설치**: Git, Unity Hub, Unity **6000.3.12f1**(모듈: *Windows Build Support*, 웹 빌드도 하려면 *WebGL Build Support*).
2. **내려받기**: `git clone https://github.com/kingsoopark/convenience-store-showdown.git`
3. **열기**: Unity Hub → Add → 받은 폴더 선택 → 열기. 처음 열 때 `Library` 폴더를 새로 만들어서 몇 분 걸립니다(저장소에는 `Library`·`Builds`가 없어요).
4. **작업 흐름**: 작업 전 `git pull`, 작업 후 `git add -A` → `git commit` → `git push`.
5. 코인·날짜 같은 **게임 저장(PlayerPrefs)은 컴퓨터마다 따로**입니다. 설계 문서는 `docs/기획서.md`에 있어요.
6. **웹 배포 갱신**: WebGL로 다시 빌드한 뒤 `web/index.html`로 `index.html`을 덮어쓰고, 빌드 결과(`Build/`, `TemplateData/`, `index.html`, 빈 `.nojekyll`)만 `gh-pages` 브랜치에 푸시하면 GitHub Pages가 자동으로 갱신됩니다.
7. Claude Code로 이어서 작업한다면 저장소 폴더에서 실행하세요. 프로젝트 규칙은 [`CLAUDE.md`](CLAUDE.md)에 정리해 뒀습니다(이전 컴퓨터의 대화 기록은 따라오지 않아요).

## 기술 메모
- Unity 6000.3.12f1, URP, 새 Input System, TextMeshPro. 장면과 캐릭터는 모두 코드로 만든 기본 도형입니다(`Assets/Scripts`).
- 캐릭터 동작은 관절이 꺾이는 2단 사지 IK와 코루틴 기반 애니메이션으로, 효과음과 배경음악은 코드로 합성했습니다(임시 에셋).
- 한글 글꼴: Black Han Sans (SIL OFL, [`Assets/Fonts`](Assets/Fonts)).
- 설계 문서와 개발 기록: [`docs/기획서.md`](docs/기획서.md), 테스트 안내: [`PLAYTEST.md`](PLAYTEST.md).

## 라이선스
코드는 [MIT License](LICENSE)입니다. 한글 글꼴 Black Han Sans는 별도로 SIL Open Font License를 따릅니다(`Assets/Fonts`의 라이선스 파일 참고).

## 상태
**프로토타입 완성**: 처음부터 엔딩까지 한 번에 플레이할 수 있습니다(자동 플레이로 1~5일차와 엔딩을 확인). 재미·난이도·가격 같은 수치는 추측값이라 계속 조정이 필요하고, 그림과 소리는 임시입니다.
