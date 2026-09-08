using UnityEngine;

public class KeyboardAvoidance : MonoBehaviour
{
    [SerializeField] private RectTransform inputArea;

    private Vector2 originalPosition;
    private Canvas canvas;

    void Start()
    {
        originalPosition = inputArea.anchoredPosition;
        canvas = inputArea.GetComponentInParent<Canvas>();
    }

    void Update()
    {
#if UNITY_ANDROID && !UNITY_EDITOR

        int keyboardHeight = GetAndroidKeyboardHeight();

        if (keyboardHeight > 0)
        {
            float height = keyboardHeight / canvas.scaleFactor;

            inputArea.anchoredPosition =
                originalPosition + new Vector2(0, height);
        }
        else
        {
            inputArea.anchoredPosition = originalPosition;
        }

#endif
    }

    private int GetAndroidKeyboardHeight()
    {
#if UNITY_ANDROID && !UNITY_EDITOR

        using (AndroidJavaClass unityPlayer =
               new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        {
            AndroidJavaObject activity =
                unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");

            AndroidJavaObject window =
                activity.Call<AndroidJavaObject>("getWindow");

            AndroidJavaObject view =
                window.Call<AndroidJavaObject>("getDecorView");

            AndroidJavaObject rect =
                new AndroidJavaObject("android.graphics.Rect");

            view.Call("getWindowVisibleDisplayFrame", rect);

            int visibleHeight =
                rect.Get<int>("bottom") - rect.Get<int>("top");

            return Screen.height - visibleHeight;
        }

#else
        return 0;
#endif
    }
}