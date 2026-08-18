using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class SajeongjeonManager : MonoBehaviour
{
    [Header("UI 요소")]
    public GameObject puzzleCanvas;
    public TMP_InputField answerInputField;
    public Button submitButton;
    
    [Header("퍼즐 설정")]
    public string correctAnswer = "세종대왕"; // 실제 정답으로 수정 요망

    void Start()
    {
        puzzleCanvas.SetActive(false);
        submitButton.onClick.AddListener(CheckAnswer);
    }

    void Update()
    {
        // UI가 활성화된 상태에서는 3D 터치 무시
        if (puzzleCanvas.activeSelf) return;

        // 에디터 마우스 & 기기 터치 입력 처리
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
        if (answerInputField.text.Trim() == correctAnswer)
        {
            Debug.Log("[시스템] 정답입니다! 사정전 퍼즐 클리어.");
            puzzleCanvas.SetActive(false);
            // TODO: 수호령 강화 및 다음 내비게이션 활성화 연동
        }
        else
        {
            Debug.Log("[시스템] 오답입니다.");
            // TODO: 수호령 힌트 유도 로직
            answerInputField.text = "";
        }
    }
}