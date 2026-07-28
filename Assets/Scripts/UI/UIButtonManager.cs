using UnityEngine;

public class UIButtonManager : MonoBehaviour
{
    public GameObject splashPanel;
    public GameObject startPanel;
    public GameObject cameraPanel;
    public GameObject locationPanel;
    public GameObject loginPanel;

    private void CloseAllPanels()
    {
        splashPanel.SetActive(false);
        startPanel.SetActive(false);
        cameraPanel.SetActive(false);
        locationPanel.SetActive(false);
        loginPanel.SetActive(false);
    }

    public void OpenStartPanel()
    {
        CloseAllPanels();
        startPanel.SetActive(true);
    }

    public void OpenCameraPanel()
    {
        CloseAllPanels();
        cameraPanel.SetActive(true);
    }

    public void OpenLocationPanel()
    {
        CloseAllPanels();
        locationPanel.SetActive(true);
    }

    public void OpenLoginPanel()
    {
        CloseAllPanels();
        loginPanel.SetActive(true);
    }
}