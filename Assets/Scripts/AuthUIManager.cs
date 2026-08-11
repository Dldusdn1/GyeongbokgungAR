using UnityEngine;
using TMPro; 
using UnityEngine.UI;

public class AuthUIManager : MonoBehaviour
{
    [Header("패널 교체")]
    public GameObject loginPanel;     
    public GameObject signUpPanel;

    [Header("LoginPanel")]
    public TMP_InputField emailInputField;    
    public TMP_InputField passwordInputField; 
    public Button loginButton;                
    public Button registerButton;    
    public Button guestLoginButton;

    [Header("SignUpPanel")]
    public TMP_InputField signUpEmailInput;           
    public TMP_InputField signUpPasswordInput;        
    public TMP_InputField signUpPasswordConfirmInput; 
    public Button createAccountButton;                
    public Button backToLoginButton;     

    [Header("Auth Manager")]
    public AuthManager authManager;      

    void Start()
    {
        loginButton.onClick.AddListener(OnLoginButtonClicked);
        createAccountButton.onClick.AddListener(OnCreateAccountButtonClicked);
        
        registerButton.onClick.AddListener(ShowSignUpPanel);
        backToLoginButton.onClick.AddListener(ShowLoginPanel);
        guestLoginButton.onClick.AddListener(OnGuestLoginButtonClicked);
    }

    private void OnGuestLoginButtonClicked()
    {
        Debug.Log("게스트 로그인을 시도합니다...");
        authManager.LoginAsGuest();
    }
    
    // 1. 회원가입 창 열기 (로그인 창 끄고 회원가입 창 켜기)
    private void ShowSignUpPanel()
    {
        loginPanel.SetActive(false);
        signUpPanel.SetActive(true);
    }

    // 2. 로그인 창으로 돌아가기 (회원가입 창 끄고 로그인 창 켜기)
    private void ShowLoginPanel()
    {
        signUpPanel.SetActive(false);
        loginPanel.SetActive(true);
    }

    private void OnLoginButtonClicked()
    {
        string email = emailInputField.text;
        string password = passwordInputField.text;

        authManager.LoginWithEmail(email, password);
    }

    private void OnCreateAccountButtonClicked()
    {
        string email = signUpEmailInput.text;
        string password = signUpPasswordInput.text;
        string passwordConfirm = signUpPasswordConfirmInput.text;

        if (password == passwordConfirm)
        {
            Debug.Log("비밀번호 일치! 회원가입을 시도합니다.");
            authManager.RegisterWithEmail(email, password);
        }
        else
        {
            Debug.LogWarning("비밀번호가 일치하지 않습니다.");
        }
    }
}