# tftrv441421
롤체 복기 프로그램

## Windows 데스크톱

[최신 설치 파일](https://github.com/lywjkl2-rgb/tftrv441421/releases/latest/download/TFTReviewLab-Setup.exe) · [버전과 SHA-256](https://github.com/lywjkl2-rgb/tftrv441421/releases/latest/download/desktop.json)

Windows 10/11 x64. 따로 설치할 것은 없습니다. 설치에 동의하면 현재 사용자의 LocalAppData 내 TFTReviewLab 폴더에 설치하고 바탕화면과 시작 메뉴에 바로 가기를 만듭니다. 코드 서명 인증서가 없는 개인 빌드입니다. 경기가 끝난 뒤 복기하는 용도이며 게임 중에는 조언하지 않습니다.

- **경기 녹화**: 처음 한 번 FFmpeg를 내려받습니다. **10초 테스트**로 화면과 목소리를 확인한 뒤 **녹화 시작**을 눌러 두면 게임 창이 열릴 때 시작하고 닫히면 끝납니다. 화면이 검으면 게임을 테두리 없는 창 모드로 바꾸거나 호환 모드를 켜세요. 게임 창을 최소화하면 녹화가 끝납니다. 선택한 마이크만 녹음하고 게임 소리는 녹음하지 않습니다.
- **타임라인**: 녹화가 끝나면 영상에서 라운드, 레벨, 경험치, 골드, 체력을 읽어 표로 만들고 다시 볼 만한 장면을 표시합니다. 16:9 화면만 읽습니다. 한 경기의 화면으로 만든 인식이라 다른 해상도나 스킨에서는 빈칸이 생길 수 있습니다.
- **장면**: 상황, 선택, 대안, 실수 유형을 적습니다. 자동으로 저장됩니다.
- **AI 분석**: ZIP을 만들어 AI 채팅에 올리고, 답변을 붙여 넣으면 분석과 장면으로 저장됩니다. 화면에는 다른 플레이어의 닉네임이 보이니 공개된 곳에 올리지 마세요.
- **통계와 판단 훈련**: 등수, 덱별 성적, 실수 유형을 모으고 지난 장면을 문제로 다시 냅니다.
- **Riot 경기 결과 (선택)**: 설정에 Riot ID와 API 키를 넣으면 최종 등수와 덱을 가져옵니다. 키는 이 PC의 settings.json에 암호화하지 않고 저장합니다.
- 앱 시작 시 GitHub Releases를 확인합니다. 업데이트를 승인하면 해시와 시작 상태를 확인한 뒤 다음 실행부터 적용합니다. 설정에서 이전 버전으로 되돌릴 수 있습니다.
- 기록은 %LOCALAPPDATA%\TFTReviewLab\Notes의 library.json에 있습니다. 1.x의 games.json은 첫 실행 때 불러오며 원본은 그대로 둡니다. 녹화는 동영상 폴더 아래 TFT Review Lab에 있습니다.
- 제거할 때는 앱 종료 후 바로 가기와 설치 폴더를 삭제합니다. 기록이 필요하면 Notes 폴더는 남겨 주세요.

### 개발

.NET 10과 Avalonia로 만듭니다. `src/TftReview.Core`는 화면 없는 로직, `src/TftReview.App`은 앱입니다.

```bash
dotnet test tests/TftReview.Tests
dotnet test tests/TftReview.UiTests
```

새 버전은 `src/TftReview.App/TftReview.App.csproj`의 Version을 올려 main에 커밋하면 Windows 빌드와 검사를 통과한 뒤 GitHub Release로 배포됩니다.

# TFT Review Lab · Windows 실행기

개인용 설치 ZIP을 쓰기 가능한 새 폴더에 풀고 START.cmd를 실행합니다. GitHub에서 직접 받으면 base.cmd, START.cmd, Updater.ps1을 같은 폴더에 두고 4번 메뉴용 웹 바로 가기 Review.url을 직접 추가합니다.

시작할 때 공개 저장소의 latest.json을 조회합니다. Y를 입력하면 안내된 버전의 app.cmd를 받아 SHA-256 및 버전과 시작 응답을 확인합니다. N이나 네트워크 오류 시 로컬 버전을 사용합니다. 5번으로 재확인하고 6번으로 직전 파일을 복원합니다. 복원 후 다음 실행에서는 업데이트 제안에 N을 입력하면 됩니다.

첫 실행에서 base.cmd를 current.cmd로 복사합니다. current.cmd와 previous.cmd는 실행기가 관리하므로 직접 수정하지 마세요. 업데이트 대상은 메뉴와 기능이 포함된 app.cmd입니다. START.cmd와 Updater.ps1은 고정 런처입니다. 기존 녹화본이나 설정을 여기에 넣을 필요가 없습니다. 마이크 녹음은 재생 후 임시 파일을 삭제합니다.

## 배포 방법

1. app.cmd의 버전 헤더와 표시 버전을 함께 올리고 커밋합니다. 기존 --health와 종료 코드 51, 52 규약을 유지합니다.
2. 해당 커밋의 원본 바이트로 SHA-256을 계산합니다. 줄바꿈을 바꾸지 마세요.
3. latest.json에 버전, app.cmd의 40자리 커밋 ID, SHA-256을 넣고 마지막으로 커밋합니다.
4. Windows update smoke test의 설치 및 복원 결과를 확인합니다. GitHub 캐시 때문에 새 목록 반영에 시간이 걸릴 수 있습니다.

저장소 쓰기 권한자는 배포할 코드를 변경할 수 있습니다. 체크섬은 전송된 파일이 목록과 일치하는지 확인하며 독립적인 코드 서명은 아닙니다. 공개 저장소에 개인 주소, 키, 녹화본을 올리지 마세요.
