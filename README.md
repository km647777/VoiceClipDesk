# Voice Clip Desk

선택한 오디오 폴더의 `*.wav`를 읽어 대사 중심으로 음성 파일을 탐색하고, 선택한 구간을 WAV로 잘라 FL Studio 같은 DAW에 파일 드롭으로 끌어낼 수 있는 Windows 데스크톱 앱입니다. 대사 TXT는 선택 사항이며, 나중에 연결하거나 앱 안에서 새로 만들 수 있습니다.

## 다운로드
[여기서 받으시면 됩니다](https://github.com/km647777/VoiceClipDesk/releases/latest)

## 실행

1. `VoiceClipDesk/build.ps1`을 실행해 `VoiceClipDesk.exe`를 만듭니다.
2. 생성된 `VoiceClipDesk.exe`를 실행합니다.
3. 오디오 파일 폴더를 선택한 뒤 `라이브러리 열기`를 누릅니다. 대사 TXT는 필요할 때 설정 메뉴에서 연결할 수 있습니다.

## 공개 배포

1. `VoiceClipDesk/release.ps1`을 실행해 `dist/VoiceClipDesk-버전-windows-x64.zip`을 만듭니다.
2. `dist/*-SHA256SUMS.txt`의 해시를 다운로드 페이지에 함께 게시합니다.
3. Windows Defender 또는 SmartScreen이 다운로드를 차단하면 `dist/*-MicrosoftSubmission.txt`의 내용을 참고해 Microsoft Security Intelligence 포털에 오탐 분석을 요청합니다.
4. 코드 서명 인증서가 있다면 `SIGNTOOL_PATH`, `VOICECLIPDESK_SIGN_CERT_THUMBPRINT` 또는 `VOICECLIPDESK_SIGN_PFX` 환경 변수를 설정한 뒤 릴리스 스크립트를 실행합니다.

## 사용

- 검색창에서 대사, 파일명, 에피소드를 검색할 수 있습니다.
- 우측 설정 버튼에서 대사 TXT 연결/해제와 분류 세부 설정을 관리할 수 있습니다.
- 대사를 수정하면 바로 저장되지 않고 변경 바에서 `적용` 또는 `취소`를 선택할 수 있습니다.
- 리스트에서 클립을 선택하면 하단 내장 에디터에 파형이 표시됩니다.
- 리스트에서 더블클릭하면 원본 클립을 바로 들어볼 수 있습니다.
- 하단 에디터의 파형을 드래그해 구간을 잡고, 양쪽 핸들로 시작/끝을 조정합니다.
- 하단 에디터의 재생/정지 버튼으로 선택 구간을 확인합니다.
- `드래그 내보내기` 버튼을 누른 채 FL Studio 등에 끌어놓으면 잘린 WAV 파일이 보관되고, DAW에는 내부 전달용 복사본이 전달됩니다. 같은 이름이 있으면 새 번호를 붙여 기존 클립을 덮어쓰지 않습니다.
- `파일로 저장`으로 원하는 위치에 잘린 WAV를 저장할 수도 있습니다.
