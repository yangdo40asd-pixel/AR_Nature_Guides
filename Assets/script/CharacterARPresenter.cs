using UnityEngine;

/// <summary>
/// Week 3: 캐릭터 표정은 채팅창 안 초상화에서 바꾼다. 별도 큰 캐릭터는 띄우지 않는다.
/// </summary>
public class CharacterARPresenter : MonoBehaviour
{
    public static CharacterARPresenter Instance { get; private set; }

    public const string AnchorName = "Character_AR_Anchor";

    private enum CharacterState { Hidden, Idle, Success, Fail }
    private CharacterState currentState = CharacterState.Hidden;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void ShowSuccess()
    {
        currentState = CharacterState.Success;
        if (CharacterChatController.Instance != null)
            CharacterChatController.Instance.SetPortraitSuccess();
    }

    public void ShowFail()
    {
        currentState = CharacterState.Fail;
        if (CharacterChatController.Instance != null)
            CharacterChatController.Instance.SetPortraitFail();
    }

    public void ShowIdle()
    {
        currentState = CharacterState.Idle;
        if (CharacterChatController.Instance != null)
            CharacterChatController.Instance.SetPortraitIdle();
    }

    public void ShowExplorer() => ShowIdle();
    public void ShowSprout() => ShowSuccess();
    public void ShowDetective() => ShowFail();

    public void Hide()
    {
        currentState = CharacterState.Hidden;
        if (SpeechBubbleView.Instance != null)
            SpeechBubbleView.Instance.Hide();
    }

    public void RefreshVisibility()
    {
        if (AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.MainExplore &&
            currentState == CharacterState.Hidden)
        {
            ShowIdle();
        }
    }
}
