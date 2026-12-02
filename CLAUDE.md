# 편의점 참교육 — 프로젝트 메모 (Claude Code용)

사용자는 한국어를 쓰므로 **답변은 한국어**로 합니다. 확인하지 못한 것(특히 "재미", 음악 소리, 사람이 직접 하는 플레이)은 확인했다고 말하지 말고 솔직하게 구분해서 알립니다. 바깥에 공개되는 동작(저장소 공개, 배포)은 먼저 허락을 받습니다.

## 구조
- Unity 6000.3.12f1, URP, 새 Input System, TextMeshPro. **장면은 거의 전부 코드로 만든다**(`Assets/Scripts`, 기본 도형 + `Palette.cs`의 색).
- 진입점: `StoreBootstrap`(매장 장면 구성) → `StoreManager`(하루 진행, 진상 스폰) → `ExplosionController`(도발 연출 → 격투 → 날아가기) → `FightStage`(격투 화면: 입력, 콤보, 스타일 랭크, 진상 반격, K.O.).
- 연출/UI: `TauntAct`(진상 대사 행동), `FighterRig`(관절 있는 팔다리), `FightHud`, `Hud`, `ResultsScreen`(결과+코인 상점), `EndingScreen`, `MenuScreen`(타이틀/일시정지), `Music`/`Sfx`(코드로 합성한 소리).
- 진행 저장: `Progress`(PlayerPrefs). 최종일 = `Progress.FinalDay`(5), 최종 보스 = `CustomerKind.King`.
- 머티리얼은 `Mats.Get(color)` 사용(빌드에서 기본 재질이 없어 분홍색이 되는 문제 때문에 `Resources/PaletteBase.mat`를 복사). 한글 글꼴(Black Han Sans)에 없는 기호(·, —, ●, ↑↓ 등)는 UI 문자열에 쓰지 말 것.

## 테스트 요령
- 실행 옵션(Windows 빌드): `-finalday`(5일차로 점프, 코인 3000), `-reset`(저장 삭제), `-notitle`/`-autofight`(타이틀 건너뛰기, `-autofight`는 자동 입력).
- 에디터는 로그에 **오류**가 찍히면 일시정지될 수 있다(Error Pause). 로그 오류를 만들지 않도록 주의.
- 스크린샷으로 화면을 확인한다(렌더링은 코드만으로 알 수 없음). 입력은 `FightStage.SimulateInput`으로 시뮬레이션 가능.

## 빌드
- Windows: `Builds/Win64/ConvenienceStoreShowdown.exe`(`Builds/`는 git 제외). 빌드 전 플레이 모드를 끄고 컴파일 오류가 없는지 확인.
- WebGL: 압축 `Disabled`로 빌드(GitHub Pages 때문), `web/index.html`로 `index.html`을 덮어쓴 뒤 `gh-pages` 브랜치(빌드 파일만 담은 orphan 브랜치)로 푸시. 웹에서는 종료 버튼이 없다(`#if !UNITY_WEBGL`).

## 커밋
- 커밋 메시지는 영어 한 줄 요약 + 아래 줄:
  `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`
- 설계 문서는 `docs/기획서.md`(별도 비공개 저장소 `convenience-store-game-design`에도 사본이 있음).
