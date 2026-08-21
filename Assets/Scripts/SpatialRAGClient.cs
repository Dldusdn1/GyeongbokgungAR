using System;
using System.IO;
using System.Text;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 2026 VR 프로젝트 - Spatial RAG 서버 테스트용 Unity 클라이언트 스크립트
/// 에디터에서는 로컬 파일 경로를, 실제 기기(빌드)에서는 카메라 등에서 캡처한 Texture2D를 사용합니다.
/// </summary>
public class SpatialRAGClient : MonoBehaviour
{
    [Header("Server Settings")]
    public string serverUrl = "https://removable-dis-olympus-bottles.trycloudflare.com/query-spatial";

    [Header("Test Payload Settings")]
    [Tooltip("위도 (소수점 6자리까지 자동 반올림되어 전송됩니다)")]
    public double latitude = 37.579170;
    
    [Tooltip("경도 (소수점 6자리까지 자동 반올림되어 전송됩니다)")]
    public double longitude = 126.976940;
    
    public float accuracyMeters = 12.5f;
    public string queryText = "이 건물은 뭐야? 어떤 이야기가 숨겨져 있어?";
    
    [Header("Image Settings")]
    [Tooltip("에디터 테스트용 로컬 이미지 절대 경로")]
    public string localImagePath = @"D:\project\2026_VR_spatialRAG\Sajeongjeon.jpg";

    [Tooltip("기기 빌드용 카메라 캡처 텍스처 (실시간 할당 시 인스펙터 선택 에러가 날 수 있으나 실제 빌드엔 무관합니다)")]
    public Texture2D cameraTexture;

    private string currentSessionId;
    private bool isRequesting = false; // 중복 클릭 방지용 플래그
    
    //유민
    public System.Action<string> onAnswerReceived;
    //

    void Start()
    {
        // 앱 실행(테스트) 시 고유한 세션 ID(UUID) 생성
        currentSessionId = Guid.NewGuid().ToString();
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

    private IEnumerator SendSpatialQueryCoroutine()
    {
        isRequesting = true;

        if (Input.location.status != LocationServiceStatus.Running)
        {
            Debug.LogError("[Spatial RAG] 사용자 단말의 현재 위치를 가져올 수 없습니다.");
            isRequesting = false;
            yield break;
        }

        LocationInfo currentLocation = Input.location.lastData;
        double currentLatitude = currentLocation.latitude;
        double currentLongitude = currentLocation.longitude;
        Debug.Log($"🚀 서버({serverUrl})에 테스트 요청을 전송합니다...");

        // 1. 이미지 인코딩 (에디터/모바일 기기 분기 처리)
        string imageBase64 = EncodeImageToBase64();

        // 2. 요청 Payload 데이터 구성 (소수점 6자리로 강제 반올림 처리)
        SpatialRequest payload = new SpatialRequest
        {
            latitude = Math.Round(currentLatitude, 6),
            longitude = Math.Round(currentLongitude, 6),
            accuracy_meters = this.accuracyMeters,
            query_text = this.queryText,
            session_id = this.currentSessionId,
            image_ref = imageBase64
        };

        // 객체를 JSON 문자열로 직렬화
        string jsonPayload = JsonUtility.ToJson(payload);
        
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

            // 타임아웃 30초 설정 (VLM 추론 시간 고려)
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
    // JsonUtility 직렬화 시 소수점 정밀도를 유지하기 위해 double 사용
    public double latitude;
    public double longitude; // 수정됨: double이 중복되지 않도록 고쳤습니다.
    public float accuracy_meters;
    public string query_text;
    public string session_id;
    public string image_ref; // Base64 문자열
}

[Serializable]
public class SpatialResponse
{
    public string answer;
    public TargetInfo target;
    public string follow_up;
    public string spatial_mode;
}

[Serializable]
public class TargetInfo
{
    public string artifact_id;
    public string display_name;
    public float confidence;
    public string resolved_by;
}
#endregion
