using UnityEngine;

public class UIButtonManager : MonoBehaviour
{
    [SerializeField] private TutorialDialogueManager tutorialDialogueManager;
    public GameObject videoPanel1;
    public GameObject splashPanel;
    public GameObject arrowPanel;
    public GameObject loginPanel;
    public GameObject signupPanel;
    public GameObject nicknamePanel;
    public GameObject videoPanel2;
    public GameObject startPanel;
    public GameObject explainPanel;
    public GameObject mainPanel;
    public GameObject chatPanel;
    public GameObject mapPanel;
    public GameObject questPanel;
    public GameObject settingPanel;
    public GameObject setting0Panel;
    public GameObject setting1Panel;
    public GameObject setting2Panel;
    public GameObject endingPanel1;
    public GameObject endingPanel2;
    public GameObject endingPanel3;
    public GameObject miniGamePanel;

    private void CloseAllPanels()
    {
        splashPanel.SetActive(false);
        videoPanel1.SetActive(false);
        arrowPanel.SetActive(false);
        loginPanel.SetActive(false);
        signupPanel.SetActive(false);
        nicknamePanel.SetActive(false);
        videoPanel2.SetActive(false);  
        startPanel.SetActive(false);
        explainPanel.SetActive(false);
        mainPanel.SetActive(false);
        chatPanel.SetActive(false);
        mapPanel.SetActive(false);
        questPanel.SetActive(false);
        settingPanel.SetActive(false);
        setting0Panel.SetActive(false);
        setting1Panel.SetActive(false);
        setting2Panel.SetActive(false);
        endingPanel1.SetActive(false);
        endingPanel2.SetActive(false);
        endingPanel3.SetActive(false);
        miniGamePanel.SetActive(false);
    }

    public void OpenVideoPanel1()
    {
        CloseAllPanels();
        videoPanel1.SetActive(true);
    }

    public void OpenSplashPanel()
    {
        CloseAllPanels();
        splashPanel.SetActive(true);
    }

    public void OpenArrowPanel()
    {
        CloseAllPanels();
        arrowPanel.SetActive(true);
    }

    public void OpenLoginPanel()
    {
        CloseAllPanels();
        loginPanel.SetActive(true);
    }

    public void OpenSignUPPanel()
    {
        CloseAllPanels();
        signupPanel.SetActive(true);
    }

    public void OpenNickNamePanel()
    {
        CloseAllPanels();
        nicknamePanel.SetActive(true);
    }

    public void OpenVideoPanel2()
    {
        CloseAllPanels();
        videoPanel2.SetActive(true);
    }

    public void OpenStartPanel()
    {
        CloseAllPanels();
        startPanel.SetActive(true);
    }

    public void OpenExplainPanel()
    {
        CloseAllPanels();
        explainPanel.SetActive(true);
        tutorialDialogueManager.BeginTutorial();
    }

    public void OpenMainPanel()
    {
        CloseAllPanels();
        mainPanel.SetActive(true);
    }

    public void OpenChatPanel()
    {
        CloseAllPanels();
        chatPanel.SetActive(true);
    }

    public void OpenMapPanel()
    {
        CloseAllPanels();
        mapPanel.SetActive(true);
    }

    public void OpenQuestPanel()
    {
        CloseAllPanels();
        questPanel.SetActive(true);
    }

    public void OpenSettingPanel()
    {
        CloseAllPanels();
        settingPanel.SetActive(true);
    }

    public void OpenSetting0Panel()
    {
        CloseAllPanels();
        setting0Panel.SetActive(true);
    }

    public void OpenSetting1Panel()
    {
        CloseAllPanels();
        setting1Panel.SetActive(true);
    }

    public void OpenSetting2Panel()
    {
        CloseAllPanels();
        setting2Panel.SetActive(true);
    }

    public void OpenEndingPanel1()
    {
        CloseAllPanels();
        endingPanel1.SetActive(true);
    }

    public void OpenEndingPanel2()
    {
        CloseAllPanels();
        endingPanel2.SetActive(true);
    }

    public void OpenEndingPanel3()
    {
        CloseAllPanels();
        endingPanel3.SetActive(true);
    }

    public void OpenMiniGamePanel()
    {
        CloseAllPanels();
        miniGamePanel.SetActive(true);
    }
}