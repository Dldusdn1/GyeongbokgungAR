using UnityEngine;
using TMPro; // TextMeshPro를 사용하기 위한 네임스페이스

public class UIDebugLog : MonoBehaviour
{
    public TextMeshProUGUI logText; // 화면에 띄울 텍스트 컴포넌트
    private string myLog = ""; // 누적될 로그 문자열

    // 스크립트가 활성화될 때 유니티 로그 이벤트에 함수를 연결합니다.
    void OnEnable()
    {
        Application.logMessageReceived += HandleLog;
    }

    // 스크립트가 비활성화될 때 연결을 해제합니다. (메모리 누수 방지)
    void OnDisable()
    {
        Application.logMessageReceived -= HandleLog;
    }

    // Debug.Log가 호출될 때마다 자동으로 실행되는 함수입니다.
    void HandleLog(string logString, string stackTrace, LogType type)
    {
        // 에러나 예외 발생 시 눈에 띄게 빨간색으로 표시합니다.
        string color = (type == LogType.Error || type == LogType.Exception) ? "red" : "white";
        
        // 최신 로그가 맨 위에 오도록 문자열을 더해줍니다.
        myLog = $"<color={color}>{logString}</color>\n" + myLog;

        // 텍스트가 너무 길어져서 렉이 걸리지 않도록 길이를 제한합니다.
        if (myLog.Length > 2000)
        {
            myLog = myLog.Substring(0, 2000);
        }

        // 텍스트 UI에 최종 문자열을 적용합니다.
        if (logText != null)
        {
            logText.text = myLog;
        }
    }
}