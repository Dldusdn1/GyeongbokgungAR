using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ARScreenCapture : MonoBehaviour
{
    public GameObject mainPanel;
    public GameObject chatPanel;
    public RawImage capturedImage;

    public SpatialRAGClient spatialRAGClient;

    private Texture2D capturedTexture;

    public void CaptureAndOpenChat()
    {
        StartCoroutine(CaptureAndOpen());
    }

    private IEnumerator CaptureAndOpen()
    {
        // MainPanel을 잠시 숨겨서 AR 화면만 캡처
        mainPanel.SetActive(false);

        yield return new WaitForEndOfFrame();

        // 이전 사진이 있다면 삭제
        if (capturedTexture != null)
        {
            Destroy(capturedTexture);
        }

        // 현재 AR 화면 캡처
        capturedTexture =
            ScreenCapture.CaptureScreenshotAsTexture();

        // SpatialRAGClient에 캡처 이미지 전달
        if (spatialRAGClient != null)
        {
            spatialRAGClient.cameraTexture = capturedTexture;
        }

        // 캡처 사진 표시
        capturedImage.texture = capturedTexture;
        capturedImage.gameObject.SetActive(true);

        // 챗 패널 열기
        chatPanel.SetActive(true);
    }

    public void ClearCapturedImage()
    {
        if(spatialRAGClient != null)
        {
            spatialRAGClient.cameraTexture = null;
        }
        
        if (capturedImage != null)
        {
            capturedImage.texture = null;
            capturedImage.gameObject.SetActive(false);
        }

        if (capturedTexture != null)
        {
            Destroy(capturedTexture);
            capturedTexture = null;
        }
    }

    public void CloseChat()
    {
        chatPanel.SetActive(false);
        mainPanel.SetActive(true);

        ClearCapturedImage();
    }
}