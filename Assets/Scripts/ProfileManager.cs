using UnityEngine;
using TMPro;
using Firebase.Auth;
using Firebase.Extensions; 

public class ProfileManager : MonoBehaviour
{
    [Header("패널 연결")]
    public GameObject nicknamePanel;
    public GameObject myPagePanel;

    [Header("Mypage UI")]
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI emailText;

    [Header("Nickname Setting UI")]
    public TMP_InputField nicknameInput;

    public void CheckAndShowProfile()
    {
        FirebaseUser user = FirebaseAuth.DefaultInstance.CurrentUser;
        if (user == null) 
        {
            Debug.LogWarning("로그인된 유저가 없습니다.");
            return;
        }

        if (string.IsNullOrEmpty(user.DisplayName))
        {
            Debug.Log("신규 유저입니다. 닉네임 설정 패널을 엽니다.");
            nicknamePanel.SetActive(true);
            myPagePanel.SetActive(false);
        }
        else
        {
            Debug.Log("기존 유저입니다. 마이페이지를 엽니다.");
            ShowMyPage(user);
        }
    }

    private void ShowMyPage(FirebaseUser user)
    {
        nicknamePanel.SetActive(false);
        myPagePanel.SetActive(true);

        nameText.text = $"NickName: {user.DisplayName}";
        if (string.IsNullOrEmpty(user.Email))
        {
            emailText.text = "Email: Guest";
        }
        else {
            emailText.text = $"Email: {user.Email}";
        }
        //uidText.text = $"UID: {user.UserId}";
    }

    public void SaveNickname()
    {
        FirebaseUser user = FirebaseAuth.DefaultInstance.CurrentUser;
        string newName = nicknameInput.text.Trim();

        if (user != null && !string.IsNullOrEmpty(newName))
        {
            UserProfile profile = new UserProfile { DisplayName = newName };
            
            user.UpdateUserProfileAsync(profile).ContinueWithOnMainThread(task => 
            {
                if (task.IsCanceled || task.IsFaulted) 
                {
                    Debug.LogError("닉네임 저장 실패: " + task.Exception);
                    return;
                }
                
                Debug.Log("닉네임 저장 성공!");
                ShowMyPage(user); 
            });
        }
    }
}
//CloseAllPanels();

/*
  
    public GameObject loginPanel;
    public GameObject signupPanel;
    public GameObject nicknamePanel;
   

    private void CloseAllPanels()
    {
        
        loginPanel.SetActive(false);
        signupPanel.SetActive(false);
        nicknamePanel.SetActive(false);
        
    }
 
 */