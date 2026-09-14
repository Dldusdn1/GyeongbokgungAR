# AR 퍼즐 문제 원인 및 작업 이력

작성 기준: 2026-09-14
대상 프로젝트: `C:\unityPJT\AR`
현재 브랜치: `codex/ar-puzzle-placement-fixes`
현재 기준 커밋: `62cb8bc feat: 퍼즐 클리어 메세지 삭제`

## 1. 결론

### 1.1 드므가 떠 있고 휴대폰을 따라오는 것처럼 보이는 이유

현재 확인된 가장 중요한 사실은 다음과 같다.

1. **기준 커밋 `62cb8bc`의 `develop`에는 VPS 실패 시 로컬 AR 바닥 배치로 자동 전환하는 우회가 없었다.**
   - 수정 전에는 실제 VPS가 실패하면 `PuzzleIntegrationFlow`가 퍼즐을 만들지 않고 `Arrived` 상태로 돌아가 스캔 버튼을 다시 켰다.
   - 예전 자동 우회는 로컬 브랜치 `feat/vps-local-placement-fallback`의 커밋 `806ea47`에만 남아 있었다.
   - 현재 작업 브랜치에는 그 브랜치를 통째로 병합하지 않고, 실제 VPS/Geospatial 실패 또는 9초 hard deadline에서 장소별 Local AR 복사본으로 전환하는 핵심 로직을 현행 코드에 이식했다.

2. **수정 전 새 바닥 배치는 `DevelopmentMock`에서만 사용됐다.**
   - 현재 작업 브랜치에서는 `Real` 모드의 VPS 실패 또는 Geospatial 배치 실패가 발생하면 `CreateLocalFallbackCopy()`로 전환된다.

3. **AR Plane만으로 실제 ‘지면’의 의미를 완전히 보장할 수는 없다.**
   - 휴대폰 전방 1.5m 지점에서 아래로 AR Raycast를 쏜다.
   - `HorizontalUp`, `Tracking`, 카메라보다 0.5m 이상 낮다는 조건만 검사한다.
   - 수정 전에는 첫 적격 수평면을 사용해 테이블, 계단, 낮은 구조물을 고를 수 있었다.
   - 현재는 Raycast에 잡힌 적격 평면 중 Y가 가장 낮은 평면을 선택한다. 다만 제한된 시야에서 실제 바닥 Plane이 아직 검출되지 않았다면 의미론적 바닥 판별까지 보장되지는 않는다.

4. **수정 전 새 배치는 AR Anchor에 고정하지 않았다.**
   - 수정 전에는 Raycast 결과 Pose를 `LocalPuzzleFixedRoot`라는 일반 GameObject에 한 번 복사했다.
   - 현재는 바닥 배치에서 `ARAnchorManager.AttachAnchor(plane, pose)`를 우선 사용하고, 실패하면 `TryAddAnchorAsync()`를 사용한다. 사정전 시점 배치도 일반 GameObject가 아니라 ARAnchor 아래에 생성한다.

5. **`DumuManager`의 world Y → local Y 변경은 전체 드므 배치 문제를 고치지 않는다.**
   - 이 변경은 터치할 때 올라가는 내부 `targetObject`의 좌표계만 수정한다.
   - Encounter 루트의 생성 높이와 휴대폰 추적에는 영향을 주지 않는다.

6. **구형 CameraRelative 경로가 실행되면 실제로 휴대폰 높이 근처에 생성된다.**
   - 배치식은 `카메라 위치 + 수평 전방 2m - 위쪽 0.25m`이다.
   - 잘못된 모드, 다른 APK 또는 로컬 배치 플래그가 없는 정의가 실행되면 드므가 휴대폰 높이에 보이는 것이 정상이다.

현재 코드에는 퍼즐 전체 Transform을 카메라 높이에 맞춰 계속 갱신하는 루프가 없다. 따라서 사용자가 말한 “휴대폰을 위아래로 움직이면 드므가 따라온다”는 현상은 소스만으로 하나로 확정할 수 없다. 다음 셋을 런타임 로그로 구분해야 한다.

- 실제로 구형 CameraRelative 경로가 실행됨
- 새 바닥 경로가 높은 수평면을 바닥으로 선택함
- AR 카메라의 위치 추적이 제대로 갱신되지 않아 화면 고정처럼 보임

현재 씬의 `ARSession.m_TrackingMode`는 `2`로, 설정상 Position And Rotation이다. 설정 자체가 회전 전용으로 되어 있는 것은 아니다.

### 1.2 경회루 용이 안 보이는 이유

“용”은 두 종류를 나눠서 봐야 한다.

#### 과거에 잘못 변경했던 작은 용 수집 아이템

작은 용은 원 기획이 아니며, 현재처럼 항아리가 나오는 것이 맞다.

- 현재 `GyeonghoeruPuzzleManager.prefab`의 `patternPrefab`은 여전히 `유뮬.prefab`이다.
- 이전 Codex 작업에서 요구를 잘못 해석해 `SM_GHR_DragonCollectible.prefab`을 만들고 작은 용 5개가 나오도록 바꾼 적이 있다.
- 그 작업은 커밋되지 않은 상태였다.
- 이번 작업 초반 사용자의 요청에 따라 `develop`을 `origin/develop`로 강제 초기화하고 미추적 파일을 정리하면서 사라졌다.
- 현재 디스크에 `SM_GHR_DragonCollectible.prefab`과 당시 추가한 PlayMode 테스트가 모두 없다.

즉, **현재 항아리 수집이 올바른 구현이며 작은 용 변경은 복구 대상이 아니다.**

#### 퍼즐 완료 후 나오는 큰 용

현재 소스는 큰 용을 생성한다.

1. 다섯 번째 수집 완료
2. `ClearPuzzle()` 실행
3. 카메라 전방 10m, 카메라 Y 높이에 `SM_GHR_Dragon` 생성
4. `onPuzzleCleared` 호출

처음 확인한 문제는 완료 이벤트 직후 `lifecycle.Complete()`가 호출되어 Encounter 전체와 용이 같은 프레임에 제거되는 것이었다. 현재 작업 브랜치에서는 용을 만든 뒤 5초 동안 Encounter를 유지하고, 완료 UI/진행도 보고도 그 대기 뒤에 실행하도록 바꿨다.

그러나 지금도 보이지 않을 수 있는 원인이 남아 있다.

1. **수정 전에는 완료 UI가 용보다 먼저 화면을 덮을 수 있었다.**
   - 현재는 `PalacePuzzleRuntimeFeedback.ReportCompletion()`과 `lifecycle.Complete()`를 모두 용 표시 5초 뒤로 옮겼다.

2. **수정 전 큰 용 크기와 생성 거리가 맞지 않았다.**
   - 이전 Unity 실측에서 새 용의 렌더러 크기는 약 `2.227 × 3.7 × 14.914m`였다.
   - 수정 전 생성 거리는 카메라 전방 3m였다.
   - 현재 작업 브랜치에서는 10m로 늘렸다.
   - 이전 용의 가장 긴 축만 맞췄을 뿐 화면상 폭과 높이는 같지 않았다.

3. **퍼즐 완료 지점까지 실제로 도달했는지 확인되지 않았다.**
   - 현재 휴대폰이 연결되어 있지 않아 최신 실행의 Logcat을 확인하지 못했다.
   - `[시스템] 경회루 퍼즐 클리어. 청동 용이 등장했습니다.` 로그가 없다면 생성 문제가 아니라 수집/입력 단계 문제다.

4. **프리팹에 무효 Persistent UnityEvent가 남아 있다.**
   - `onPuzzleCleared`에 `null.ShowGyeonghoeruMessage` 참조가 직렬화되어 있다.
   - 런타임 어댑터 리스너는 별도로 등록되므로 용 생성 자체의 직접 원인으로 보기는 어렵지만 정리 대상이다.

현재 5초 지연 코드는 최신 `FullBuildTest_debugmode.apk`보다 먼저 저장·컴파일되었다. 파일 시각은 어댑터 01:57, Player Assembly 02:02, APK 02:05이므로 “최신 APK에 지연 코드가 안 들어갔다”가 원인은 아니다.

### 1.3 VPS에 대한 핵심 오해

- 2026-09-13 Galaxy S23 실기기 진단에서 경복궁 세 좌표는 모두 `Available`이었다.
- Geospatial 상태도 `EarthState=Enabled`, `EarthTrackingState=Tracking`이었다.
- 다만 일반 실행의 `ArCoreVpsLocalizer`는 선택한 경복궁 좌표가 아니라 **현재 휴대폰 GPS 좌표**로 `CheckVpsAvailabilityAsync()`를 호출한다.
- 경복궁 밖에서 실행하면 현재 휴대폰 위치가 `Unavailable`일 수 있다.
- 현재 `requireVpsCoverage=true`이므로 `Unavailable`이면 실패하고 퍼즐은 생성되지 않는다.
- 기준 커밋에서는 이 실패가 로컬 바닥 배치로 자동 전환되지 않았다. 현재 작업 브랜치에서는 장소별 Local AR 설정이 있으면 자동 전환된다.

따라서 “VPS가 안 되므로 서브 경로로 자동 실행된다”는 전제는 기준 `develop`에는 맞지 않았지만, 현재 작업 브랜치에서는 실제 실패 이벤트와 우회 경로를 연결했다.

## 2. 현재 실행 경로

### Real 모드

```text
도착
→ 스캔
→ 현재 휴대폰 GPS 좌표로 VPS 가용성 검사
→ Available이면 Earth Tracking 정확도 대기
→ 선택된 장소의 Terrain/WGS84 Anchor 생성
→ 퍼즐 생성

Unavailable/인증/네트워크/타임아웃
→ Failed
→ Arrived로 복귀
→ 스캔 버튼 재활성화
→ 퍼즐 생성 안 함
```

현재 씬의 직렬화 기본값은 `localizationMode: 0`, 즉 Real이다. `DevelopmentVpsTestModeController.Start()`도 개발 빌드 시작 시 Mock을 꺼 Real로 돌린다.

### DevelopmentMock 모드

```text
사용자가 개발용 모드 토글
→ 0.25초 후 가짜 Localized 신호
→ EncounterDefinition을 CameraRelative 개발 복사본으로 생성
→ 이번에 추가한 localFloorPlacement/localViewpointPlacement 플래그 검사
```

- 근정전/드므: 전방 1.5m 지점 아래의 첫 HorizontalUp Plane에 배치
- 사정전: 카메라 전방 2m, 카메라 높이에 TargetCamera를 맞춤
- 플래그가 없으면 기존 CameraRelative 식인 전방 2m, 카메라보다 0.25m 아래에 배치

이 모드는 개발 빌드 전용이고 Real 실패의 자동 fallback이 아니다.

### DevelopmentFieldSeedWgs84 모드

원래 구현은 다음과 같았다.

```text
ARCore VPS/Geospatial 로컬라이징 성공 대기
→ 경복궁 고정 위도/경도 사용
→ 높이는 현재 휴대폰 CameraGeospatialPose.Altitude 사용
→ WGS84 Anchor 생성
```

따라서 이 방식도 VPS 자체를 건너뛰지 않는다. 현장이 아닌 곳의 휴대폰 고도를 경복궁 좌표에 붙이는 구조라 높이 검증용으로 위험하다.

현재 스테이징 변경에서는 근정전만 Field Seed 경로에서 Terrain Anchor, 지면 위 0m, 스케일 1로 바꿨다. 사정전과 경회루는 여전히 WGS84 + 현재 휴대폰 고도를 사용한다.

최신 `FullBuildTest_debugmode.apk`의 Player define에는 `DEVELOPMENT_BUILD`는 있지만 `GYEONGBOKGUNG_FIELD_SEED_FULL_FLOW`는 없다. 따라서 이 APK는 Field Seed 강제 빌드가 아니다.

## 3. 이번 작업에서 시도한 내용

아래 변경은 현재 브랜치에 스테이징되어 있지만 아직 커밋되지 않았다.

### 3.1 `Assets/Scripts/VPS/EncounterDefinition.cs`

추가한 직렬화 값:

- `localFloorPlacement`
- `localViewpointPlacement`
- `localViewpointDistance`
- `localScaleMultiplier`

변경 목적:

- DevelopmentMock에서 장소별 로컬 배치 방식을 구분
- 근정전은 바닥, 사정전은 카메라 높이의 목표 시점 사용
- 로컬 모드 전용 스케일 사용

추가한 Field Seed Terrain 복사본:

- 고정 위도/경도
- `Terrain` anchor
- `altitudeAboveSurface=0`
- `positionOffset=0`
- 지정 스케일 사용

### 3.2 `Assets/Scripts/VPS/EncounterController.cs`

시도한 변경:

- AR Session이 Tracking이 될 때까지 최대 30초 대기
- 필요 시 `ARPlaneManager`, `ARRaycastManager`를 런타임에 추가
- 근정전은 카메라 전방에서 아래로 Raycast
- 사정전은 전방 목표 Pose 생성
- 수정 전에는 생성 Pose를 일반 GameObject `LocalPuzzleFixedRoot`에 복사
- 현재는 바닥 Plane 부착 ARAnchor 또는 일반 ARAnchor를 생성하고 그 아래에 퍼즐을 배치
- 사정전의 내부 `TargetCamera`가 사용자 카메라 전방 2m, 동일 높이에 오도록 래퍼 이동
- 추적 진단 로그를 5초에서 최대 120초로 확대

판정:

- 컴파일은 통과했다.
- 최초 스테이징 버전은 바닥 고정 요구를 완전히 충족하지 못했다.
- 후속 수정에서 실제 ARAnchor 사용, 가장 낮은 적격 Plane 선택, 실제 VPS/Geospatial 실패 자동 전환을 추가했다.
- 실기기에서 장시간 anchor 안정성과 잘못된 평면 선택 여부는 다시 확인해야 한다.

### 3.3 `Assets/VpsPuzzleIntegration/Encounters/GeunjeongjeonEncounter.asset`

현재 스테이징 값:

- `localFloorPlacement: true`
- `localViewpointPlacement: false`
- `localViewpointDistance: 1.5`
- `localScaleMultiplier: (1,1,1)`

작업 중 한때 2배 확대를 적용했으나 사용자 요청으로 다시 1배로 되돌렸다.

### 3.4 `Assets/Scripts/DumuManager.cs`

변경:

- `targetObject.position.y`를 `targetObject.localPosition.y`로 교체
- 개발 로그도 `currentLocalY`로 변경

목적:

- 부모가 이동/회전된 상태에서도 드므 내부 상승 애니메이션이 월드 Y가 아닌 프리팹 로컬 Y를 사용하도록 함

한계:

- 전체 퍼즐의 생성 높이나 카메라 추적 문제는 해결하지 않는다.

### 3.5 `Assets/Scripts/VPS/Integration/PuzzleIntegrationFlow.cs`

변경:

- Field Seed 모드에서 근정전만 WGS84 + 휴대폰 고도 대신 Terrain 지면 0m 사용
- 근정전 스케일은 최종 1배
- 진단 로그에 anchor altitude, surface offset, scale 추가

한계:

- 일반 Real 모드의 VPS 실패를 로컬 배치로 넘기지 않는다.
- 최신 일반 디버그 APK에는 Field Seed 강제 define이 없다.

### 3.6 사정전 관련 파일

`Assets/VpsPuzzleIntegration/Encounters/SajeongjeonEncounter.asset`

- `localViewpointPlacement: true`
- `localViewpointDistance: 2`
- 로컬 스케일 `0.5`

`Assets/VpsPuzzleIntegration/Encounters/SajeongjeonEncounterWrapper.prefab`

- 내부 퍼즐 루트 Y를 `7.1388826`에서 `0`으로 변경

`Assets/Editor/VpsPuzzleIntegrationSetup.cs`

- 래퍼 재생성 시 TargetCamera 높이를 기준으로 퍼즐을 다시 내리도록 보정 추가

주의:

- 2026-09-09의 기존 ground alignment는 사정전 렌더러 바닥을 0에 맞추는 과정에서 루트를 Y `7.1388826`으로 올린 것이다.
- 단순히 이를 0으로 바꾸면 목표 시점뿐 아니라 거대한 이미지 묶음도 약 7.14m 내려간다.
- 로컬 viewpoint 정렬에서는 TargetCamera를 카메라 높이에 맞추지만, Real Terrain 경로의 결과는 별도 현장 검증이 필요하다.

### 3.7 `Assets/Scripts/VPS/Integration/GyeonghoeruIntegrationAdapter.cs`

변경:

- `lifecycle.Complete()`를 즉시 호출하지 않고 5초 후 호출

한계:

- `PalacePuzzleRuntimeFeedback.ReportCompletion()`과 lifecycle 완료를 모두 용 표시 5초 뒤로 이동했다.
- 작은 용 수집 아이템 변경은 기획이 아니므로 포함하지 않았다. 항아리 수집을 유지한다.
- 큰 용 생성 거리를 카메라 전방 3m에서 10m로 늘렸다.

### 3.8 사용자가 요청하지 않은 안내 문구

작업 중 로컬 바닥 인식 실패 안내와 퍼즐 시작 안내 문구를 추가한 적이 있다. 사용자가 요청하지 않은 문구라고 지적한 뒤 해당 문구 추가는 제거했다. 현재 스테이징 파일에는 그 안내 문구 변경이 포함되어 있지 않다.

### 3.9 Git/빌드 작업

- 사용자의 요청에 따라 `develop` 로컬 변경과 미추적 파일을 제거하고 `origin/develop`을 pull했다.
- SourceTree가 남긴 0바이트 `.git/index.lock`을 Git 프로세스가 없는 것을 확인한 뒤 제거했다.
- `codex/ar-puzzle-placement-fixes` 브랜치를 생성했다.
- 요청 범위의 코드·프리팹·설정·이 문서만 스테이징했다.
- 최신 APK: `Builds/Android/FullBuildTest_debugmode.apk`
- APK 시각: 2026-09-14 02:05:21
- 현재 변경은 아직 커밋/푸시되지 않았다.

## 4. 이전 Codex 작업에서 했던 내용

### 관련 Codex 작업 목록

확인 가능한 현재 프로젝트 관련 Codex 작업은 다음과 같다.

- `Connect Unity to MCP` (`01a080b5-58d4-78a0-9eee-3b27711bde75`)
  - MCP for Unity v10 설치 및 Codex 연결 방법 확인
  - HTTP 8085 연결 확인
  - 퍼즐 코드 수정은 하지 않음

- `Unity MCP와 퍼즐 프리팹 확인` (`01a080c6-4101-7660-bda4-93fc957e2295`)
  - 작업 목록의 제목/요약에는 Unity MCP와 퍼즐 프리팹 확인으로 남아 있음
  - 현재 불러온 상세 기록은 다른 작업 내용과 섞여 있어 이 문서의 변경 근거로 사용하지 않음

- `Document main scene roles` (`01a08656-4b35-76f0-a2bf-b4aec6a8ac87`)
  - 프로젝트 루트 `README.md` 작성 및 보강
  - GPS → 내비게이션 → 도착 → VPS → Encounter → 퍼즐 완료 흐름 문서화
  - 실제 메인 경로는 `PuzzleIntegrationFlow`와 `EncounterController`이며 `MainScenePuzzleHost`는 이전/테스트 경로라는 점을 확인
  - 퍼즐 완료 이벤트와 UI 활성/비활성 시점을 문서화
  - 런타임 코드 수정은 하지 않음

- `유니티 프로젝트 연결 확인` (`01a0902d-eef1-7e93-b964-1bc3f4672d7d`)
  - 드므/사정전/경회루 프리팹 연결 점검
  - 경회루 수집 아이템을 작은 용으로 잘못 바꿨고, 큰 용 표시 지연을 수정
  - 사정전 높이 조정 및 PlayMode 테스트 추가
  - 해당 변경은 미커밋 상태에서 이후 초기화로 사라짐

- `CheckVpsAvailabilityAsync 기록 찾기` (`01a0944e-eb44-7e70-9854-4f7216b98585`, 현재 작업)
  - 과거 VPS 기록 검색
  - 실기기 커버리지 재검사
  - Git 강제 동기화
  - 퍼즐 높이/우회 경로 분석과 관련 파일 수정
  - 최신 Development APK 빌드
  - 본 원인 조사 문서 작성

관련 작업: `유니티 프로젝트 연결 확인` (`01a0902d-eef1-7e93-b964-1bc3f4672d7d`)

### 확인했던 문제

- 근정전은 드므 퍼즐로 연결됨
- 사정전은 파일명에 근정전이 들어간 오봉도 시점 퍼즐로 연결됨
- 경회루는 항아리 5개를 수집한 뒤 큰 용을 생성함
- 큰 용 생성 직후 Encounter가 제거되어 같은 프레임에 사라짐
- 사정전 렌더러 전체 크기 약 `19.62 × 15.11 × 20.61m`
- 근정전 드므 렌더러 크기 약 `1.16 × 0.74 × 1.11m`

### 당시 적용했던 변경(작은 용 변경은 요구 해석 오류)

1. `Assets/Prefabs/Puzzle/경회루/SM_GHR_DragonCollectible.prefab`
   - 요구를 잘못 해석해 작은 수집용 용 프리팹 생성
   - `Pattern` 태그와 BoxCollider 추가

2. `Assets/Prefabs/Puzzle/경회루/GyeonghoeruPuzzleManager.prefab`
   - `patternPrefab`을 `유뮬.prefab`에서 작은 용으로 변경

3. `Assets/Scripts/VPS/Integration/GyeonghoeruIntegrationAdapter.cs`
   - 큰 용을 3초 보여준 뒤 Encounter 완료

4. `Assets/VpsPuzzleIntegration/Encounters/GyeonghoeruEncounterWrapper.prefab`
   - 3초 지연 값 직렬화

5. `Assets/VpsPuzzleIntegration/Encounters/SajeongjeonEncounter.asset`
   - `altitudeAboveSurface`를 1.5m에서 1.0m로 변경

6. `Assets/Tests/PlayMode/GyeonghoeruIntegrationPlayModeTests.cs`
   - 용 표시 중 Encounter 유지 및 지연 완료 테스트 추가
   - 당시 PlayMode 테스트 7/7, 컴파일 오류 0

### 현재 상태

이 변경들은 커밋되지 않았고 이후 강제 초기화에서 사라졌다. 작은 용 변경은 원 기획과 다르므로 복구하지 않는다. 테스트 7/7은 당시 로직/수명주기 검증일 뿐 현재 휴대폰 화면에서 큰 용이 보인다는 시각 검증이 아니었다.

## 5. 과거 Git 이력에서 확인된 VPS/배치 작업

### 2026-08-08 — `1256708`

`XR Simulation 기반 VPS 로컬 테스트 및 Encounter 구조 구현`

- `EncounterController`, `EncounterDefinition`, `MockVpsLocalizer`, `PerspectivePuzzle` 최초 추가
- `VpsLocalTest` 씬과 테스트 Encounter 추가

### 2026-08-11 — `da90b8f`

`GPS-VPS-Encounter 공통 흐름 및 VPS 상태 관리 구현`

- `EncounterLifecycle`, `ExplorationFlowController`, `VpsLocalizationProvider`, `VpsLocalizationState` 추가
- GPS 감지부터 VPS, Encounter로 이어지는 공통 상태 흐름 구성

### 2026-08-14 — `8c6889f`

`ARCore Geospatial VPS localization`

- `ArCoreVpsLocalizer`와 `GeospatialConfig` 추가
- 실기기용 `VpsDeviceTest` 씬 추가

### 2026-08-17 — `6e10d3a`

`VPS device tracking diagnostics`

- VPS와 카메라 추적 상태 로그 강화
- GPS 초기화 컴포넌트 추가

### 2026-08-19 — `5a9f10a`, `18902aa`

`VPS-driven palace puzzle encounters`

- 근정전·사정전·경회루 Encounter asset/wrapper 생성
- 장소 카탈로그와 어댑터, 통합 Flow 추가
- 위치 기반 선택 연결

### 2026-08-23 — `d2e509e`, `8dd6ea3`, `0ba8665`

- `Test_AR_UI`의 지도/도착/스캔과 VPS 퍼즐 연결
- Geospatial Fixed/Terrain/WGS84 배치 지원 추가
- 현장 캘리브레이션 컨트롤러 추가

### 2026-08-24 — `2613e80`, `28b6a24`, `4776890`

- 단일 메인 씬 안에서 퍼즐 실행
- DevelopmentMock 반복 테스트 모드 추가
- 사정전 입력 연결 수정
- 경회루 생성물 정리

### 2026-08-25 — `9e14428`, `0988401`, `8233454`, `35189db`

- 경회루 Input System 호환 수정
- 경복궁 VPS 커버리지 확인 UI/코드 추가
- 임시 WGS84 Seed 전체 흐름 빌드 추가
- 캘리브레이션 APK 빌드 도구와 `UnverifiedPlaceSeeds.json` 추가

### 2026-08-26 — `be7ad8c`, `6f9c338`

- 세 궁궐 Encounter를 Terrain Anchor로 설정
- 실제 스캔 지점과 VPS 로컬라이저/내비게이션 좌표 수정

### 2026-08-27 — 자동 로컬 fallback 브랜치 `806ea47`

브랜치: `feat/vps-local-placement-fallback`
상태: 로컬 브랜치는 남아 있으나 remote는 gone, `develop`에 미병합

구현 내용:

- `PlacementDecisionCoordinator`
  - AR Tracking 준비 최대 12초
  - 6초에 로컬 Plane 후보가 있으면 조기 fallback
  - Geospatial 9초 hard deadline
  - 전체 15초 deadline
  - 커버리지/로컬라이징/Terrain 실패 원인을 구분
  - Geospatial과 Local 결과 중 하나만 commit하는 race 관리

- `LocalAnchorPlacementService`
  - 화면 중앙 Raycast로 수평 Plane 후보 선택
  - `ARAnchorManager.AttachAnchor()` 우선
  - 실패하면 `TryAddAnchorAsync()` 사용
  - 실제 ARAnchor 아래에 로컬 퍼즐 생성

- 장소별 `LocalPlacementProfile`과 로컬 wrapper 추가
- 기존 `DevelopmentMockVpsLocalizer`, 테스트 모드 컨트롤러 제거
- 기존 `MainScenePuzzleHost` 제거
- Mission progress persistence bridge 추가

이 구조는 최초 스테이징된 임시 방식보다 자동 fallback과 앵커 소유권이 명확했다. 다만 당시에도 화면 중앙에서 만나는 첫 수평면을 사용하고 `HorizontalDown`까지 허용했기 때문에 실제 바닥 판별은 충분히 엄격하지 않았다.

당시 로그/빌드 흔적:

- `local-anchor-scene-setup.log`
- `local-anchor-validation.log`
  - `anchors=1, planes=1, raycasts=1, services=1, referencesValid=True`
  - 동시에 `missingScripts=1`, `missingButtonEvents=4`도 기록됨
- `placement-decision-setup.log`
- `placement-timing-verify.log`
- `local-validation.log`
  - 세 LocalPlacementProfile은 valid
  - 씬에는 `missingScripts=1`, `missingButtonEvents=3` 기록
- `remove-legacy-host.log`
  - Legacy host 1개 제거
- `fix-sajeong-local.log`
  - 사정전 매니저 활성 및 책 오브젝트 확인
- `remove-root-book.log`
  - 중복 루트 책 1개 제거
- `attach-progress.log`
  - 미션 진행 bridge 연결
- `geun-measure.log`, `geun-normalize.log`
  - 당시 오봉도 시점 퍼즐 bounds 측정
  - 정규화 scale `0.07279301`, 목표 시점 `(0,1.5,-2.37)` 계산
- `Builds/LocalAR/` 아래 다수 Development APK 생성

### 2026-09-08 — `46ce5d5`

`swap palace puzzle prefabs and wire encounter lifecycle`

- 현재 구성으로 퍼즐 교체
  - 근정전: 드므
  - 사정전: 오봉도 시점 퍼즐
  - 경회루: 수집/용 퍼즐
- `DumuIntegrationAdapter`, `SajeongjeonViewpointIntegrationAdapter`, `PalacePuzzleRuntimeFeedback` 추가
- 완료 이벤트와 EncounterLifecycle 연결

### 2026-09-09 — `f1b8d0d`, `b0a7748`

`align encounter prefabs to ground`

- 재생성 도구에 렌더러 bounds 기반 바닥 정렬 추가
- 근정전 `altitudeAboveSurface: 1.5 → 0`
- 근정전 내부 루트 약 `(-0.0013, -0.0086, -0.0328)`로 미세 정렬
- 사정전 내부 루트 `(8.16, -3.87, -29.97)`에서 `(3.296, 7.1389, -38.6145)`로 이동
- 사정전 Terrain 높이 1.5m 유지

이 커밋 때문에 사정전의 `7.1389m`는 임의의 추가 높이가 아니라 거대한 렌더러 묶음의 바닥을 anchor Y=0에 맞춘 결과였다.

## 6. VPS 진단 이력

### 과거 기록 확인

이 작업 시작 시 이전 대화에는 경복궁 좌표가 `Available`이었다는 답변만 있었고 원본 Logcat은 남아 있지 않았다. 따라서 다시 실기기 진단을 진행했다.

### 2026-09-13 실기기 재검사

- 기기: Galaxy S23, `SM-S911N`
- Geospatial: `Enabled / Tracking`
- 근정전 `37.5783960, 126.9769900`: `Available`
- 사정전 `37.5790020, 126.9770200`: `Available`
- 경회루 `37.5791510, 126.9760740`: `Available`
- 세 요청 모두 `promiseCompleted=True`

남아 있는 진단 APK:

- `Builds/Calibration/GyeongbokgungVpsCoverageDiagnostic-20260913.apk`
- SHA-256: `327B5268A44CE2B6B0836279A17E73A1D118925F9FFD94A55CBD8F35FDBF2E94`

당시 생성해 전달했던 JSON 경로:

- `Builds/Calibration/GyeongbokgungVpsCoverageDiagnostic-20260913.json`

현재 파일 시스템에는 이 JSON이 없다. 이후 Git 정리 과정에서 제거됐거나 저장이 유지되지 않은 것으로 보인다. 진단 결과 자체는 현재 Codex 작업 기록에 남아 있다.

이 검사는 해당 좌표의 VPS 커버리지 존재를 확인한 것이며, 경복궁 현장에서 실제 카메라 로컬라이징이 성공하는 것까지 검증한 것은 아니다.

## 7. 현재 스테이징 상태

스테이징된 파일 13개:

1. `AR_PUZZLE_ROOT_CAUSE_AND_CHANGE_HISTORY.md`
2. `Assets/Editor/VpsPuzzleIntegrationSetup.cs`
3. `Assets/Prefabs/Puzzle/경회루/GyeonghoeruPuzzleManager.prefab`
4. `Assets/Scripts/DumuManager.cs`
5. `Assets/Scripts/GyeonghoeruPuzzleManager.cs`
6. `Assets/Scripts/VPS/EncounterController.cs`
7. `Assets/Scripts/VPS/EncounterDefinition.cs`
8. `Assets/Scripts/VPS/Integration/GyeonghoeruIntegrationAdapter.cs`
9. `Assets/Scripts/VPS/Integration/PuzzleIntegrationFlow.cs`
10. `Assets/VpsPuzzleIntegration/Encounters/GeunjeongjeonEncounter.asset`
11. `Assets/VpsPuzzleIntegration/Encounters/GyeonghoeruEncounter.asset`
12. `Assets/VpsPuzzleIntegration/Encounters/SajeongjeonEncounter.asset`
13. `Assets/VpsPuzzleIntegration/Encounters/SajeongjeonEncounterWrapper.prefab`

Unity/Android Resolver가 만든 다른 변경 파일들은 스테이징하지 않았다.

## 8. 원인 확정에 필요한 로그

현재 수정분을 새 APK로 빌드한 뒤 아래 로그를 한 번 수집해야 한다.

### 드므

- 실제 `localizationMode`
- `Camera-relative placement` 로그 발생 여부
- `Local AR anchor created` 로그와 trackableId
- 선택한 ARPlane의 hit Y
- 생성 직후 puzzle world position, camera world position
- 1~10초 동안 각각의 delta position
- `ARSession.state`, Earth tracking state

판정 기준:

- CameraRelative 로그 + 카메라 Y 근처 생성: 구형 배치 경로 실행
- Local AR anchor + hit Y가 높음: 바닥보다 높은 Plane만 검출됐거나 구조물을 바닥으로 오인
- puzzle delta 0, camera position delta도 거의 0: 휴대폰 translation tracking 실패
- puzzle world position 자체가 변함: 다른 스크립트/부모/세션 reset 영향 추가 조사

### 경회루

- 다섯 번째 수집이 실제 완료됐는지
- `[시스템] 경회루 퍼즐 클리어. 청동 용이 등장했습니다.` 존재 여부
- dragon instance position/bounds
- `EndingPanel1.activeSelf`가 같은 프레임에 true가 되는지
- 5초 후에만 lifecycle complete가 호출되는지

## 9. 현재 상태에서 확정할 수 있는 것과 없는 것

### 확정

- 기준 `develop`에는 자동 VPS→Local fallback이 없었다.
- 이전 자동 fallback 구현은 미병합 로컬 브랜치에만 있었고, 현재 작업 브랜치에는 실패/9초 deadline 전환과 ARAnchor 로직을 현행 구조에 이식했다.
- 현재 수집 아이템은 작은 용이 아니라 항아리다.
- 항아리가 원래 기획이며, 이전 작은 용 변경은 요구 해석 오류였다.
- 현재 큰 용은 10m 앞에서 생성되고 완료 UI/진행도 및 lifecycle 완료는 5초 지연된다.
- 새 드므/경회루 바닥 배치는 가장 낮은 적격 수평면에 실제 ARAnchor를 만든다.
- DumuManager localPosition 변경은 내부 상승 오브젝트에만 적용된다.
- 최신 일반 디버그 APK에는 Field Seed 강제 define이 없다.
- 경복궁 세 좌표의 VPS coverage는 실기기 조회에서 Available이었다.

### 아직 확정 불가

- 사용자 실행에서 실제 선택된 모드
- 드므가 선택한 Plane의 실제 종류와 높이
- AR 카메라 translation tracking이 정상인지
- 경회루 완료 로그까지 도달했는지
- 새 10m 거리에서 큰 용의 실제 화면 구도

Unity MCP 재연결 후 기존 PlayMode 테스트 6/6 통과를 확인했다. 이후 9초 deadline을 추가한 최종 소스도 재컴파일 및 대상 스크립트 검증에서 오류 0건이었다. 최종 PlayMode 재실행은 Unity Test Runner가 테스트 시작 전에 초기화 timeout으로 멈춰 테스트가 0개 실행됐고, 임시 씬을 제거한 뒤 원래 `Test_AR_UI` 씬으로 복구했다. 휴대폰 실기기 로그는 아직 새 수정분으로 확보하지 못했다.
