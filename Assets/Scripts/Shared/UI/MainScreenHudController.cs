using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메인 탐험 화면 HUD(촬영, AR, 음성, 빠른질문 등) 표시를 일괄 제어한다.
/// </summary>
public static class MainScreenHudController
{
    private static readonly string[] HudObjectNames =
    {
        "Btn_AR",
        "Btn_Capture_Main",
        "Btn_Gallery_Open",
        "Btn_Refresh",
        "Btn_Menu_Leaf",
        "Text_Accuracy",
    };

    private static readonly string[] AlwaysInactiveObjectNames =
    {
        "Bottom_Bar_Panel",
        "Btn_Ask_Dandelion",
        "Btn_Ask_Rose",
        "Plant_Status_Bubble",
        "Bottom_Notice_Panel",
        "Status_Feedback_Panel",
        "Voice_Search_Panel",
        "STT_Trigger_Button",
    };

    private static bool m_IsHudHidden;

    public static bool IsHudHidden => m_IsHudHidden;

    public static void SetHudVisible(bool visible)
    {
        m_IsHudHidden = !visible;

        foreach (string objectName in HudObjectNames)
        {
            GameObject target = SceneObjectFinder.Find(objectName);
            if (target == null)
                continue;

            target.SetActive(visible && (objectName != "Text_Accuracy" || Application.isEditor));
        }

        if (visible)
            EnsureVoiceSearchPanelClickable();

        EnforceAlwaysInactivePanels();
    }

    public static void HideForOverlay()
    {
        SetHudVisible(false);
    }

    public static void RestoreAfterOverlay()
    {
        SetHudVisible(true);
    }

    public static void EnforceAlwaysInactivePanels()
    {
        foreach (string objectName in AlwaysInactiveObjectNames)
        {
            GameObject target = SceneObjectFinder.Find(objectName);
            if (target != null && target.activeSelf)
                target.SetActive(false);
        }
    }

    private static void EnsureVoiceSearchPanelClickable()
    {
        GameObject voicePanel = SceneObjectFinder.Find("Voice_Search_Panel");
        if (voicePanel == null)
            return;

        voicePanel.SetActive(false);
        Image panelImage = voicePanel.GetComponent<Image>();
        if (panelImage != null)
            panelImage.raycastTarget = false;
    }
}
