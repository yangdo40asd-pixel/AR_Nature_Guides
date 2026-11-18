using System.Collections.Generic;

using TMPro;

using UnityEngine;

using UnityEngine.InputSystem;

using UnityEngine.UI;


/// <summary>Builds the explorer profile; voice controls and rebuilding stay with the coordinator.</summary>
internal static class ExplorerProfileView
{
    public static void BuildProfile(RectTransform content, System.Action refresh, System.Action<Transform> buildVoicePreferences)
    {

        int count = LocalDBManager.Instance != null ? LocalDBManager.Instance.GetFilledSlotCount() : 0;
        var hero = NatureUiTheme.Panel("Explorer_Card", content, Color.white); NatureUiTheme.Vertical(hero, 28, 16);
        var heroRow = NatureUiTheme.Row(hero, 200);
        heroRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
        var portrait = NatureUiTheme.Rect("Explorer_Portrait", heroRow);
        var portraitLayout = portrait.gameObject.AddComponent<LayoutElement>();
        portraitLayout.minWidth = portraitLayout.preferredWidth = 160; portraitLayout.flexibleWidth = 0;
        var image = portrait.gameObject.AddComponent<Image>(); image.preserveAspect = true; image.raycastTarget = false;
        Sprite original = Resources.Load<Sprite>("Character/char_idle");
        if (original != null)
        {
            Rect r = original.rect;
            var owner = portrait.gameObject.AddComponent<NaturePhotoOwner>();
            owner.Sprite = Sprite.Create(original.texture, new Rect(r.x + r.width * .215f, r.y + r.height * .07f,
                r.width * .63f, r.height * .875f), new Vector2(.5f,.5f), original.pixelsPerUnit);
            image.sprite = owner.Sprite; // Only this cropped Sprite is owned; keep the Resources texture.
        }
        else image.color = Color.clear;
        var intro = NatureUiTheme.Rect("Explorer_Introduction", heroRow); NatureUiTheme.Vertical(intro, 0, 14);
        intro.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        NatureUiTheme.Text("Explorer_Title", intro, ExplorerProgress.Title(count), 40);
        NatureUiTheme.Text("Explorer_Intro", intro, "작은 발견이 모여 자연과 더 가까워져요.", 29, NatureUiTheme.Muted);
        PlantDetailScreenView.DetailSection(content, $"함께 알아본 식물  {count}종", ExplorerProgress.Next(count));
        var settings = NatureUiTheme.Panel("Preferences", content, Color.white); NatureUiTheme.Vertical(settings, 28, 20);
        NatureUiTheme.Text("Settings_Title", settings, "탐험 설정", 36);
        NatureUiTheme.Button(settings, "음성 자동 재생  " + (ExplorerPreferences.AutoVoice ? "켜짐" : "꺼짐"), () =>
        { ExplorerPreferences.AutoVoice = !ExplorerPreferences.AutoVoice; if (!ExplorerPreferences.AutoVoice) CharacterDirector.Instance?.PauseSpeech(); refresh(); }, false);
        NatureUiTheme.Text("Voice_Hint", settings, "꺼 두어도 ‘설명 듣기’를 누르면 음성을 들을 수 있어요.", 26, NatureUiTheme.Muted);
        buildVoicePreferences(content);
        PlantDetailScreenView.DetailSection(content, "이렇게 탐험해요", "1. 꽃이나 잎을 화면에 담고 촬영해요.\n2. 캐릭터와 짧은 이야기를 살펴봐요.\n3. 자세히 보거나 궁금한 것을 질문해요.\n4. 탐험 기록에서 발견한 식물을 다시 만나요.");
    }

}
