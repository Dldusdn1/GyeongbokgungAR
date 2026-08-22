using System;
using System.IO;
using System.Text;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using Firebase.Auth;

/// <summary>
/// 2026 VR 프로젝트 - Spatial RAG 서버 테스트용 Unity 클라이언트 스크립트
/// 에디터에서는 로컬 파일 경로를, 실제 기기(빌드)에서는 카메라 등에서 캡처한 Texture2D를 사용합니다.
///
/// [수정 이력]
/// - GPS 위치 서비스를 실제로 시작(Start)시키는 코루틴 추가.
/// - SpatialRequest에 has_location 필드 추가 — 위치 유무를 명시적으로 서버에 전달.
/// - SpatialResponse/TargetInfo에 서버가 실제로 보내는 나머지 필드를 추가.
/// - [신규] image_ref가 null일 때 JsonUtility가 이를 빈 문자열("")로 직렬화해버리는 문제 수정.
///   JsonUtility.ToJson()은 string 필드가 null이어도 JSON에서 키 자체를 생략하지 않고
///   "" (빈 문자열)로 채워서 내보낸다. 서버 쪽이 image_ref를 "None인지" 확인하는 로직이라면,
///   빈 문자열은 None이 아니므로 "이미지가 있다"고 잘못 판단해 스몰토크 분기(스몰토크/정보질문
///   분류)를 건너뛰는 원인이 되었다. 이를 막기 위해 전송 직전 image_ref가 null이거나 빈
///   문자열이면 요청 JSON에서 해당 필드를 아예 제거하는 방식으로 바꿨다(문자열 치환 기반).
/// </summary>
public class SpatialRAGClient : MonoBehaviour
{
    [Header("Server Settings")]
    public string serverUrl = "https://removable-dis-olympus-bottles.trycloudflare.com/query-spatial";

    [Header("Test Payload Settings")]
    [Tooltip("위도 (소수점 6자리까지 자동 반올림되어 전송됩니다). GPS 서비스가 꺼져 있으면 무시됩니다.")]
    public double latitude = 0;

    [Tooltip("경도 (소수점 6자리까지 자동 반올림되어 전송됩니다). GPS 서비스가 꺼져 있으면 무시됩니다.")]
    public double longitude = 0;

    public float accuracyMeters = 12.5f;
    public string queryText = "이 건물은 뭐야? 어떤 이야기가 숨겨져 있어?";

    [Header("Location Service Settings")]
    [Tooltip("GPS 위치 서비스 시작을 몇 초까지 기다릴지")]
    public int locationInitTimeoutSeconds = 20;

    [Header("Image Settings")]
    [Tooltip("에디터 테스트용 로컬 이미지 절대 경로")]
    public string localImagePath = @"D:\project\2026_VR_spatialRAG\Sajeongjeon.jpg";

    [Tooltip("기기 빌드용 카메라 캡처 텍스처 (실시간 할당 시 인스펙터 선택 에러가 날 수 있으나 실제 빌드엔 무관합니다)")]
    public Texture2D cameraTexture;

    public string currentSessionId = "";

    private bool isRequesting = false; // 중복 클릭 방지용 플래그
    private bool locationServiceReady = false; // GPS 서비스가 실제로 Running 상태인지

    //유민
    public System.Action<string> onAnswerReceived;
    //

    void Start()
    {
        // 앱 실행(테스트) 시 고유한 세션 ID(UUID) 생성
        //currentSessionId = Guid.NewGuid().ToString();

        // GPS 위치 서비스를 실제로 시작시킨다.
        StartCoroutine(StartLocationService());
    }

    /// <summary>
    /// GPS 위치 서비스를 시작하고, 준비될 때까지 대기한다.
    /// 사용자가 위치 권한을 껐거나 기기가 GPS를 지원하지 않으면 locationServiceReady는
    /// false로 남고, 이후 요청은 위치 없이(has_location=false) 전송된다.
    /// </summary>
    private IEnumerator StartLocationService()
    {
        if (!Input.location.isEnabledByUser)
        {
            Debug.LogWarning("⚠️ [Spatial RAG] 사용자가 위치 서비스를 껐습니다. 위치 없이 동작합니다.");
            locationServiceReady = false;
            yield break;
        }

        Input.location.Start();

        int maxWait = locationInitTimeoutSeconds;
        while (Input.location.status == LocationServiceStatus.Initializing && maxWait > 0)
        {
            yield return new WaitForSeconds(1);
            maxWait--;
        }

        if (Input.location.status == LocationServiceStatus.Running)
        {
            locationServiceReady = true;
            Debug.Log("✅ [Spatial RAG] 위치 서비스 시작됨.");
        }
        else
        {
            locationServiceReady = false;
            Debug.LogError($"⚠️ [Spatial RAG] 위치 서비스 시작 실패: {Input.location.status}. 위치 없이 동작합니다.");
        }
    }

    /// <summary>
    /// UI 버튼의 OnClick() 이벤트에 연결할 public 메서드입니다.
    /// </summary>
    public void SendQueryFromButton()
    {
        if (isRequesting)
        {
            Debug.LogWarning("⚠️ 현재 서버와 통신 중입니다. 잠시만 기다려주세요.");
            return;
        }

        // 버튼을 누르면 코루틴 시작
        StartCoroutine(SendSpatialQueryCoroutine());
    }

    //유민
    public void SendQuery(string message)
    {
        if (isRequesting)
        {
            Debug.LogWarning("현재 서버와 통신 중입니다.");
            return;
        }

        queryText = message;
        StartCoroutine(SendSpatialQueryCoroutine());
    }
    //

    //연우
    //firebase에서 이메일 받아오는 함수
    private void UpdateSessionIdFromFirebase()
    {
        FirebaseUser firebaseUser =
            FirebaseAuth.DefaultInstance.CurrentUser;

        if (firebaseUser == null)
        {
            currentSessionId = "guest";
        }
        else if (firebaseUser.IsAnonymous)
        {
            currentSessionId = "guest";
        }
        else if (!string.IsNullOrEmpty(firebaseUser.Email))
        {
            currentSessionId = firebaseUser.Email;
        }
        else
        {
            currentSessionId = "guest";
        }

        Debug.Log($"현재 session_id: {currentSessionId}");
    }

    private IEnumerator SendSpatialQueryCoroutine()
    {
        isRequesting = true;
        //연우
        UpdateSessionIdFromFirebase();

        // 위치 서비스가 실제로 Running 상태일 때만 좌표를 유효한 것으로 취급한다.
        bool hasValidLocation = locationServiceReady
            && Input.location.status == LocationServiceStatus.Running;

        double currentLatitude = 0;
        double currentLongitude = 0;

        if (hasValidLocation)
        {
            LocationInfo currentLocation = Input.location.lastData;
            currentLatitude = currentLocation.latitude;
            currentLongitude = currentLocation.longitude;
        }
        else
        {
            Debug.LogWarning("[Spatial RAG] 유효한 위치 정보가 없습니다 — 위치 없이 요청을 보냅니다.");
        }

        Debug.Log($"[디버그] GPS 상태: {Input.location.status}, hasValidLocation={hasValidLocation}, lat={currentLatitude}, lon={currentLongitude}");
        Debug.Log($"🚀 서버({serverUrl})에 테스트 요청을 전송합니다...");

        // 1. 이미지 인코딩 (에디터/모바일 기기 분기 처리)
        string imageBase64 = EncodeImageToBase64();

        // 신규: 이미지가 실제로 있는지(null도 아니고 빈 문자열도 아닌지) 별도 플래그로 명확히 판단.
        // 이후 JSON 직렬화 단계에서 이 플래그로 image_ref 필드 자체를 제거할지 결정한다.
        bool hasImage = !string.IsNullOrEmpty(imageBase64);
        Debug.Log($"[디버그] 이미지 첨부 여부: hasImage={hasImage}");

        // 2. 요청 Payload 데이터 구성 (소수점 6자리로 강제 반올림 처리)
        SpatialRequest payload = new SpatialRequest
        {
            has_location = hasValidLocation,
            latitude = hasValidLocation ? Math.Round(currentLatitude, 6) : 0,
            longitude = hasValidLocation ? Math.Round(currentLongitude, 6) : 0,
            accuracy_meters = this.accuracyMeters,
            query_text = this.queryText,
            session_id = this.currentSessionId,
            // JsonUtility가 null을 ""로 만들어버리므로, 우선 빈 문자열이 아닌 임시 마커를
            // 넣어뒀다가 아래 BuildRequestJson()에서 실제로 필드를 제거하는 방식으로 처리한다.
            image_ref = hasImage ? imageBase64 : null
        };

        // 신규: JsonUtility 직렬화 + image_ref 필드 정리를 함께 수행하는 헬퍼로 교체.
        // hasImage가 false면 "image_ref":"" 자체를 문자열 치환으로 제거해,
        // 서버가 image_ref 값을 그대로 None/null로 받을 수 있게 한다.
        string jsonPayload = BuildRequestJson(payload, hasImage);

        // (디버그용) 콘솔에 너무 긴 Base64가 출력되지 않도록 잘라서 출력
        string debugJson = jsonPayload.Length > 300 ? jsonPayload.Substring(0, 300) + "...[생략]" : jsonPayload;
        Debug.Log($"📦 요청 데이터:\n{debugJson}");

        // 3. UnityWebRequest POST 설정
        using (UnityWebRequest request = new UnityWebRequest(serverUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            // 타임아웃 60초 설정 (VLM 추론 시간 고려)
            request.timeout = 60;

            // 4. 요청 전송 및 대기
            yield return request.SendWebRequest();

            isRequesting = false; // 통신 완료 시 플래그 해제

            // 5. 결과 처리
            if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogError($"❌ [오류] 서버 통신 실패: {request.error}\n응답 내용: {request.downloadHandler.text}");
            }
            else
            {
                Debug.Log("✅ 서버 응답 수신 성공!");
                string jsonResponse = request.downloadHandler.text;
                Debug.Log($"📩 원본 응답 데이터:\n{jsonResponse}");

                // JSON 역직렬화 및 요약 출력
                try
                {
                    SpatialResponse result = JsonUtility.FromJson<SpatialResponse>(jsonResponse);
                    Debug.Log("--------------------------------------------------");
                    Debug.Log($"🎯 확정된 대상: {result.target.display_name} (신뢰도: {result.target.confidence})");
                    Debug.Log($"🗣️ 서버의 답변: {result.answer}");

                    // 모호한 경우(ambiguous) 처리
                    if (result.ambiguous && result.clarification_options != null && result.clarification_options.Length > 0)
                    {
                        Debug.LogWarning($"⚠️ 위치가 애매합니다. 후보: {string.Join(", ", result.clarification_options)}");
                        // TODO: 여기서 선택 UI(버튼 등)를 띄우는 로직 연결
                    }

                    // 참조 이미지가 있으면 AR 트리거 검증 등에 활용 가능
                    if (result.reference_images != null && result.reference_images.Length > 0)
                    {
                        Debug.Log($"📷 참조 이미지 {result.reference_images.Length}개 수신됨");
                    }

                    //유민
                    onAnswerReceived?.Invoke(result.answer);
                    //
                }
                catch (Exception e)
                {
                    Debug.LogError($"❌ [JSON 파싱 오류] {e.Message}");
                }
            }
        }
    }

    /// <summary>
    /// 신규: SpatialRequest를 JSON으로 직렬화하되, 이미지가 없을 때 image_ref 필드를
    /// 완전히 제거한다. JsonUtility.ToJson()은 string 필드가 null이어도 "" (빈 문자열)로
    /// 채워서 내보내는데, 서버가 image_ref를 "빈 문자열이 아니면 이미지가 있다"고 판단하면
    /// 스몰토크 분류(안녕/고마워 등)를 건너뛰는 문제가 생긴다. 이를 방지하기 위해
    /// 직렬화 결과에서 ,"image_ref":"" 패턴을 찾아 제거한다.
    /// </summary>
    private string BuildRequestJson(SpatialRequest payload, bool hasImage)
    {
        string json = JsonUtility.ToJson(payload);

        if (!hasImage)
        {
            // "image_ref":"" 패턴을 통째로 제거한다. JsonUtility의 필드 순서는 선언 순서를
            // 그대로 따르므로, image_ref는 마지막 필드라 앞에 콤마가 붙은 형태로 나온다.
            json = json.Replace(",\"image_ref\":\"\"", "");
            // 혹시 순서가 바뀌어 맨 앞/유일 필드로 나오는 극단적인 경우까지 방어
            json = json.Replace("\"image_ref\":\"\",", "");
            json = json.Replace("\"image_ref\":\"\"", "");
        }

        return json;
    }

    /// <summary>
    /// 플랫폼에 따라 로컬 경로 또는 Texture2D를 읽어 API 규격에 맞는 Base64 포맷으로 변환합니다.
    /// </summary>
    private string EncodeImageToBase64()
    {
#if UNITY_EDITOR
        // ==========================================
        // 유니티 에디터 환경: 로컬 파일 경로에서 읽기
        // ==========================================
        if (!File.Exists(localImagePath))
        {
            Debug.LogWarning($"⚠️ [경고] 에디터 테스트 - 이미지 파일을 찾을 수 없습니다: {localImagePath}\n이미지 없이 텍스트/위치만으로 요청을 시도합니다.");
            return null;
        }

        try
        {
            byte[] imageBytes = File.ReadAllBytes(localImagePath);
            string encodedString = Convert.ToBase64String(imageBytes);
            return $"data:image/jpeg;base64,{encodedString}";
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ [파일 읽기 오류] {e.Message}");
            return null;
        }
#else
        // ==========================================
        // 실제 기기 빌드 환경 (Android, iOS 등): Texture2D 사용
        // ==========================================
        if (cameraTexture == null)
        {
            Debug.LogWarning("⚠️ [경고] 기기 환경 - cameraTexture가 할당되지 않았습니다. 이미지 없이 요청을 시도합니다.");
            return null;
        }

        try
        {
            // 텍스처를 JPG 바이트 배열로 변환 (품질: 80)
            byte[] imageBytes = cameraTexture.EncodeToJPG(80);
            string encodedString = Convert.ToBase64String(imageBytes);
            return $"data:image/jpeg;base64,{encodedString}";
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ [텍스처 인코딩 오류] {e.Message}\n텍스처의 Read/Write 설정이 켜져 있는지 확인하세요.");
            return null;
        }
#endif
    }
}

#region JSON 데이터 모델 (JsonUtility용)
// JsonUtility의 안정적인 동작을 위해 MonoBehaviour 외부의 public 클래스로 분리했습니다.

[Serializable]
public class SpatialRequest
{
    // 위치가 유효한지를 명시적으로 전달한다. JsonUtility는 double에 null을 담을 수
    // 없어서(항상 0이 채워짐) "위치 없음"과 "좌표 0,0"을 서버가 구분할 방법이 없었다.
    public bool has_location;

    // JsonUtility 직렬화 시 소수점 정밀도를 유지하기 위해 double 사용
    public double latitude;
    public double longitude;
    public float accuracy_meters;
    public string query_text;
    public string session_id;

    // image_ref는 반드시 마지막 필드로 유지할 것 — BuildRequestJson()의 문자열 치환 로직이
    // "이 필드가 콤마 뒤에 온다"는 걸 전제로 하고 있다. 필드 순서를 바꾸면 그 함수도 같이 손봐야 한다.
    public string image_ref; // Base64 문자열, 없으면 null(직렬화 시 필드 자체가 제거됨)
}

[Serializable]
public class SpatialResponse
{
    public string answer;
    public TargetInfo target;
    public SourceInfo[] sources;                 // 근거 문서 목록
    public string follow_up;
    public bool used_location;                    // 이번 응답에 위치를 실제로 썼는지
    public bool ambiguous;                         // 여러 건물 후보가 겹쳐 애매했는지
    public string[] clarification_options;         // ambiguous일 때 사용자에게 보여줄 선택지
    public string spatial_mode;
    public string[] spatial_candidates;             // 위치로 좁혀진 후보 건물 이름들
    public ImageRefInfo[] reference_images;         // 확정된 건물의 참조 이미지들
}

[Serializable]
public class TargetInfo
{
    public string artifact_id;
    public string display_name;
    public float confidence;
    public string resolved_by;
}

[Serializable]
public class SourceInfo
{
    public string doc_id;
    public string type;   // "internal" | "external"
    public float score;
}

[Serializable]
public class ImageRefInfo
{
    public string shot_type;
    public string url;
    public string license;
    public string credit;
}
#endregion