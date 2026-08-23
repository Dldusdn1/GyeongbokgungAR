using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.InputSystem;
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
    [SerializeField] private bool openPuzzleWhenActivated;

    void Start()
    {
        puzzleCanvas.SetActive(openPuzzleWhenActivated);
        submitButton.onClick.AddListener(CheckAnswer);
    }

    void Update()
    {
        if (puzzleCanvas.activeSelf) return;

        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;
            if (touch.press.isPressed)
            {
                if (touch.press.wasPressedThisFrame)
                {
                    ProcessTouch(touch.position.ReadValue());
                }

                return;
            }
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            ProcessTouch(Mouse.current.position.ReadValue());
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
        bool matches = correctAnswers.Contains(input);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log($"[Sajeongjeon DEV] CheckAnswer entered. trimmedInput='{input}', matchesAnswer={matches}", this);
#endif

        // 입력값이 correctAnswers 배열에 포함되어 있는지 확인 (대소문자 구분 없음이 필요하다면 추가 처리 가능)
        if (matches)
        {
            Debug.Log("[시스템] 정답입니다! 사정전 퍼즐 클리어.");
            puzzleCanvas.SetActive(false);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log("[Sajeongjeon DEV] onPuzzleCleared.Invoke() is about to run.", this);
#endif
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
