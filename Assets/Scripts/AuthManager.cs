using UnityEngine;
using Firebase;
using Firebase.Auth;
using Firebase.Extensions;
using Google; 
using System.Threading.Tasks;

public class AuthManager : MonoBehaviour
{
    public ProfileManager profileManager;
    public static AuthManager Instance;
    public FirebaseAuth auth;
    public FirebaseUser user;

    [Header("Google Login Settings")]
    [Tooltip("파이어베이스 콘솔 -> Authentication -> Sign-in method -> Google -> 웹 클라이언트 ID")]
    public string webClientId = "여기에_웹_클라이언트_ID를_붙여넣으세요";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        initializeFirebase();
    }

    private void initializeFirebase()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            Firebase.DependencyStatus dependencyStatus = task.Result;
            if (dependencyStatus == Firebase.DependencyStatus.Available)
            {
                InitializeAuth();
                Debug.Log("파이어베이스 초기화 성공!");
            }
            else
            {
                Debug.LogError($"파이어베이스 초기화 실패: {dependencyStatus}");
            }
        });
    }

    private void InitializeAuth()
    {
        auth = FirebaseAuth.DefaultInstance;
        auth.StateChanged += AuthStateChanged;
        AuthStateChanged(this, null);

        InitializeGoogleSignIn();
    }

    private void InitializeGoogleSignIn()
    {
        GoogleSignIn.Configuration = new GoogleSignInConfiguration
        {
            RequestIdToken = true, 
            RequestEmail = true,   
            WebClientId = webClientId
        };
    }

    private void AuthStateChanged(object sender, System.EventArgs eventArgs)
    {
        if (auth.CurrentUser != user)
        {
            bool signedIn = user != auth.CurrentUser && auth.CurrentUser != null;
            if (!signedIn && user != null)
            {
                Debug.Log("로그아웃 상태입니다.");
            }
            
            user = auth.CurrentUser;
            
            if (signedIn)
            {
                Debug.Log($"로그인 성공! 유저 ID: {user.UserId}");
            }
        }
    }

// ------------------- 구글 로그인 (PC / 에디터 겸용 분기) -------------------
public void LoginWithGoogle()
{
    Debug.Log("로그인 시도 중...");

#if UNITY_EDITOR || UNITY_STANDALONE
    Debug.LogWarning("현재 PC 환경입니다. PC 에디터에서는 모바일 구글 로그인 플러그인이 동작하지 않습니다.");
    TestLoginForEditor();
    return;
#endif

    GoogleSignIn.DefaultInstance.SignIn().ContinueWithOnMainThread(task =>
    {
        if (task.IsCanceled)
        {
            Debug.LogError("구글 로그인이 취소되었습니다.");
            return;
        }
        if (task.IsFaulted)
        {
            Debug.LogError($"구글 로그인 에러: {task.Exception.GetBaseException().Message}");
            return;
        }

        string idToken = task.Result.IdToken;
        if (!string.IsNullOrEmpty(idToken))
        {
            Debug.Log("구글 토큰 발급 성공. 파이어베이스 인증으로 넘어갑니다...");
            
            Credential credential = GoogleAuthProvider.GetCredential(idToken, null);
            
            auth.SignInWithCredentialAsync(credential).ContinueWithOnMainThread(authTask =>
            {
                if (authTask.IsFaulted)
                {
                    Debug.LogError($"파이어베이스 구글 인증 실패: {authTask.Exception.GetBaseException().Message}");
                    return;
                }

                FirebaseUser newUser = auth.CurrentUser;
                if (newUser != null)
                {
                    Debug.Log($"구글 로그인 성공! 환영합니다: {newUser.DisplayName} ({newUser.Email})");
                    profileManager.CheckAndShowProfile();
                }
            });
        }
        else
        {
            Debug.LogError("id 토근을 받아오지 못함.");
        }
    });
}

// PC 에디터에서 테스트할 때 인증 건너뛰기용 임시 함수
private void TestLoginForEditor()
{
    auth.SignInAnonymouslyAsync().ContinueWithOnMainThread(task => {
        if (task.IsFaulted)
        {
            Debug.LogError($"에디터 테스트 로그인 실패: {task.Exception}");
            return;
        }

        FirebaseUser newUser = auth.CurrentUser;
        Debug.Log($"[PC 에디터 테스트] 임시 로그인 성공! 유저 ID: {newUser.UserId}");
        profileManager.CheckAndShowProfile();
    });
}

    // ------------------- 이메일/비밀번호 회원가입 -------------------
    public void RegisterWithEmail(string email, string password)
    {
        Debug.Log("회원가입 시도 중...");
        
        auth.CreateUserWithEmailAndPasswordAsync(email, password).ContinueWithOnMainThread((Task<AuthResult> task) =>
        {
            if (task.IsCanceled)
            {
                Debug.LogError("회원가입이 취소되었습니다.");
                return;
            }
            if (task.IsFaulted)
            {
                Debug.LogError($"회원가입 실패: {task.Exception.GetBaseException().Message}");
                return;
            }

            AuthResult result = task.Result;
            Debug.Log($"회원가입 성공! 환영합니다: {result.User.Email}");
            profileManager.CheckAndShowProfile();
        });
    }

    // ------------------- 게스트 로그인 -------------------
    public void LoginAsGuest()
    {
        FirebaseAuth.DefaultInstance.SignOut();
        
        FirebaseAuth.DefaultInstance.SignInAnonymouslyAsync().ContinueWithOnMainThread((Task<AuthResult> task) => {
            if (task.IsCanceled || task.IsFaulted)
            {
                Debug.LogError("게스트 로그인 실패");
                return;
            }

            AuthResult result = task.Result;
            Debug.Log("게스트 로그인 성공! 발급된 UID: " + result.User.UserId);
            profileManager.CheckAndShowProfile();
        });
    }

    // ------------------- 이메일/비밀번호 로그인 -------------------
    public void LoginWithEmail(string email, string password)
    {
        Debug.Log("로그인 시도 중...");

        auth.SignInWithEmailAndPasswordAsync(email, password).ContinueWithOnMainThread((Task<AuthResult> task) =>
        {
            if (task.IsCanceled)
            {
                Debug.LogError("로그인이 취소되었습니다.");
                return;
            }
            if (task.IsFaulted)
            {
                Debug.LogError($"로그인 실패: {task.Exception.GetBaseException().Message}");
                return;
            }

            AuthResult result = task.Result;
            Debug.Log($"로그인 성공! 유저 이메일: {result.User.Email}");
            profileManager.CheckAndShowProfile();
        });
    }
}