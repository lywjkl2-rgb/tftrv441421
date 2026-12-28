# tftrv441421
롤체 복기 프로그램

## Windows 데스크톱

[최신 설치 파일](https://github.com/lywjkl2-rgb/tftrv441421/releases/latest/download/TFTReviewLab-Setup.exe) · [버전과 SHA-256](https://github.com/lywjkl2-rgb/tftrv441421/releases/latest/download/desktop.json)

Windows 10/11 x64와 .NET Framework 4.8 권장. 설치에 동의하면 현재 사용자의 LocalAppData 내 TFTReviewLab 폴더에 설치하고 바탕화면과 시작 메뉴에 바로 가기를 만듭니다. 코드 서명 인증서가 없는 개인 빌드입니다.

- 덱과 등수를 입력하고 당시 상황, 판단, 대안, 과제를 기록합니다. Ctrl+S로 저장합니다.
- OBS를 기본 설치 위치에서 열고 직접 녹화합니다. 영상 및 음성 파일은 경로만 저장하며 기본 플레이어에서 재생합니다. 마이크 테스트는 8초간 임시 녹음 후 재생합니다.
- 앱 시작 시 GitHub Releases를 확인합니다. 업데이트를 승인하면 버전별 실행 파일의 해시와 시작 상태를 확인한 뒤 다음 실행부터 적용합니다. 버전 복원 버튼은 직전 실행 버전으로 변경합니다.
- 기록은 %LOCALAPPDATA%\\TFTReviewLab\\Notes 폴더에 있습니다. 백업 시 폴더와 녹화 원본을 따로 보관하세요. 웹앱 및 CMD와 독립적으로 동작합니다.
- 제거할 때는 앱 종료 후 바탕화면과 시작 메뉴의 바로 가기와 설치 폴더 안의 exe, active.txt 파일을 삭제합니다. Notes 폴더는 기록이 필요하면 남겨 주세요.
- 새 버전을 배포할 때 Desktop.cs의 Ver 값을 올려 main에 커밋합니다. Windows 빌드 및 테스트 성공 후 해당 버전의 GitHub Release를 만듭니다.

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
