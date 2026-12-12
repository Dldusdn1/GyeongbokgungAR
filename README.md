# 경복궁, 시간을 걷다

경복궁을 걸으며 사라진 역사 조각을 찾는 위치 기반 AR 앱입니다. 나침반을 따라 근정전, 사정전, 경회루로 이동하면 장소마다 AR 퍼즐이 열리고, 수호신 해치가 장소의 역사를 들려줍니다.

- 기간: 2026.07 – 2026.09
- 팀: 4명
- 기술: Unity, C#, AR Foundation (ARCore), Firebase Auth, Google Sign-In

## 이연우 담당

- 스토리 흐름과 모든 대사
- 사정전 시점 맞추기 퍼즐 (`Assets/Scripts/ViewpointPuzzleController.cs`)
- 경회루 유물 모으기 퍼즐 (`Assets/Scripts/GyeonghoeruPuzzleManager.cs`)
- 로그인과 마이페이지 (`Assets/Scripts/AuthManager.cs`, `AuthUIManager.cs`, `ProfileManager.cs`)
- AR 화면 캡처와 해치 채팅 연결, 튜토리얼·대사 재생, 에디터용 모의 AR 카메라

포트폴리오: https://dldusdn1.github.io

## 빌드 전 준비

이 공개 저장소에서는 보안을 위해 아래 파일을 커밋 기록에서 제거했습니다. 빌드하려면 직접 만든 Firebase 프로젝트의 설정 파일과 서명 키를 넣어야 합니다.

- `Assets/Assets/FirebaseSetting/google-services.json`, `GoogleService-Info.plist`
- `Assets/StreamingAssets/google-services-desktop.json`
- `Assets/Plugins/Android/FirebaseApp.androidlib/res/values/google-services.xml`
- 안드로이드 서명 키 (keystore)

Git LFS로 관리되던 Firebase 데스크톱 플러그인(`Assets/Firebase/Plugins/x86_64/*.bundle`)도 이 저장소에는 없습니다. macOS 에디터에서 실행하려면 Firebase Unity SDK를 다시 가져와 주세요.
