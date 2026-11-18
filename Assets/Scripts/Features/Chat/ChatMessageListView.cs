using System;

using UnityEngine;

using UnityEngine.UI;

using TMPro;

using System.Collections.Generic;

using System.Collections;


/// <summary>Owns rendered message cards and preserves reading position on updates.</summary>
internal sealed class ChatMessageListView
{
    private readonly ScrollRect scrollRect;
    private readonly List<string> renderedMessages = new List<string>();
    public ChatMessageListView(ScrollRect scrollRect) { this.scrollRect = scrollRect; }

    public void RefreshDisplay(IReadOnlyList<string> chatHistory, TextMeshProUGUI chatText, bool scrollToLatest)
    {
        if (chatText == null || scrollRect == null) return;
        float previousHeight = scrollRect.content.rect.height;
        float previousOffset = scrollRect.content.anchoredPosition.y;
        bool follow = NatureChatLayout.FollowNewMessage(scrollToLatest, scrollRect.verticalNormalizedPosition);
        chatText.text = string.Join("\n", chatHistory);
        bool prefix = renderedMessages.Count <= chatHistory.Count;
        for (int i = 0; prefix && i < renderedMessages.Count; i++) prefix = renderedMessages[i] == chatHistory[i];
        float removedHeight=0;
        if(!prefix)
        {
            int removed=chatHistory.Count==0?-1:renderedMessages.IndexOf(chatHistory[0]);
            if(removed<0)removedHeight=previousHeight;
            else
            {
                float spacing=scrollRect.content.GetComponent<VerticalLayoutGroup>().spacing;
                foreach(Transform child in scrollRect.content)
                    if(removed>0&&child.gameObject.activeSelf){removedHeight+=((RectTransform)child).rect.height+spacing;removed--;}
            }
        }
        if (!prefix) { NatureUiTheme.Clear(scrollRect.content); renderedMessages.Clear(); }
        for (int i = renderedMessages.Count; i < chatHistory.Count; i++)
        {
            string message = chatHistory[i];
            NatureChatLayout.SplitMessage(message, out string author, out string body, out bool user);
            var card = NatureUiTheme.Panel(user ? "User_Message" : "Character_Message", scrollRect.content,
                user ? NatureUiTheme.Pale : Color.white);
            NatureUiTheme.Vertical(card, 24, 12);
            var name = NatureUiTheme.Text("Author", card, author, 26, NatureUiTheme.Muted);
            name.alignment = user ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft;
            var text = NatureUiTheme.Text("Message", card, body, NatureChatLayout.BodySize);
            text.enableAutoSizing = false; text.lineSpacing = 6; text.paragraphSpacing = 14;
            text.alignment = user ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft;
            renderedMessages.Add(message);
        }
        Canvas.ForceUpdateCanvases();
        if (follow) scrollRect.verticalNormalizedPosition = 0f;
        else
        {
            float lost = removedHeight;
            scrollRect.content.anchoredPosition = new Vector2(0, Mathf.Clamp(previousOffset - lost, 0, Mathf.Max(0, scrollRect.content.rect.height - scrollRect.viewport.rect.height)));
        }

    }

}
