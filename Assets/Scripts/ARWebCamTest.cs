using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class ARWebCamTest : MonoBehaviour
{
    void Start()
    {
        WebCamTexture webcamTex = new WebCamTexture();
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material.mainTexture = webcamTex;
        }
        webcamTex.Play();
        Debug.Log("[AR Test] 웹캠 피드 강제 출력 시작");
    }
}