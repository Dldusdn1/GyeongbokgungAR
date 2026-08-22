using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Linq; 

public class SajeongjeonManager : MonoBehaviour
{
    [Header("UI 요소")]
    public GameObject puzzleCanvas;
    public TMP_InputField answerInputField;
    public Button submitButton;
    
    [Header("퍼즐 설정")]
    // 다중 정답 처리를 위해 배열로 변경
    public string[] correctAnswers = { "앙부일구", "해시계" }; 
    public MissionProgressUI missionProgressUI;
    public UnityEvent onPuzzleCleared;

    void Start()
    {
        puzzleCanvas.SetActive(false);
        submitButton.onClick.AddListener(CheckAnswer);
    }

    void Update()
    {
        if (puzzleCanvas.activeSelf) return;

        if (Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began))
        {
            Vector2 inputPos = Input.GetMouseButtonDown(0) ? (Vector2)Input.mousePosition : Input.GetTouch(0).position;
            ProcessTouch(inputPos);
        }
    }

    void ProcessTouch(Vector2 screenPos)
    {
        Ray ray = Camera.main.ScreenPointToRay(screenPos);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            if (hit.collider.CompareTag("SajeongDoc"))
            {
                OpenPuzzleUI();
            }
        }
    }

    void OpenPuzzleUI()
    {
        puzzleCanvas.SetActive(true);
        Debug.Log("[시스템] 사정전 문서 퍼즐 진입. AI 대화 대기 중.");
    }

    void CheckAnswer()
    {
        //Debug.Log($"입력된 값: [{answerInputField.text}]");
        // 입력값의 앞뒤 공백을 제거
        string input = answerInputField.text.Trim();

        // 입력값이 correctAnswers 배열에 포함되어 있는지 확인 (대소문자 구분 없음이 필요하다면 추가 처리 가능)
        if (correctAnswers.Contains(input))
        {
            Debug.Log("[시스템] 정답입니다! 사정전 퍼즐 클리어.");
            puzzleCanvas.SetActive(false);
            onPuzzleCleared?.Invoke();
            missionProgressUI.CompleteSajeongjeon();
        }
        else
        {
            Debug.Log("[시스템] 오답입니다.");
            answerInputField.text = "";
        }
    }
}