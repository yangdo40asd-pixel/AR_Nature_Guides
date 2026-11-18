using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlantSlotUI : MonoBehaviour
{
    [Header("슬롯 내 UI 컴포넌트")]
    [SerializeField] private TextMeshProUGUI plantNameText;
    [SerializeField] private TextMeshProUGUI discoveredDateText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private Image plantPhotoImage;
    [SerializeField] private GameObject statusBadgeObject;

    [Header("시각 피드백")]
    [SerializeField] private CanvasGroup canvasGroup;

    private static readonly Color EmptyPhotoColor = new Color(0.9f, 0.9f, 0.9f, 1f);

    private string m_PlantName;
    private PlantSaveEntry m_CurrentEntry;
    private Texture2D m_RuntimePhotoTexture;
    private Sprite m_RuntimePhotoSprite;

    private void Start()
    {
        Button slotButton = GetComponent<Button>();
        if (slotButton != null)
        {
            slotButton.onClick.RemoveAllListeners();
            slotButton.onClick.AddListener(OnSlotClicked);
        }
    }

    private void OnDestroy()
    {
        ClearRuntimePhoto();
    }

    public void Setup(PlantSaveEntry entry, TMP_FontAsset customFont)
    {
        m_CurrentEntry = entry;
        m_PlantName = entry != null ? entry.plantName : string.Empty;

        ApplyFont(customFont);

        if (entry != null && entry.isFilled)
            ApplyFilledState(entry);
        else
            ApplyEmptyState();

        ConfigureDiscoveryDateText();
    }

    private void ApplyFilledState(PlantSaveEntry entry)
    {
        if (plantNameText != null)
            plantNameText.text = entry.plantName;

        if (discoveredDateText != null)
            discoveredDateText.text = $"{entry.discoveredDate} 발견 ({entry.discoveryCount}회)";

        if (descriptionText != null && !string.IsNullOrEmpty(entry.description))
            descriptionText.text = entry.description;

        if (statusBadgeObject != null)
            statusBadgeObject.SetActive(true);

        if (canvasGroup != null)
            canvasGroup.alpha = 1f;

        ApplyPhotoFromEntry(entry);
    }

    private void ApplyEmptyState()
    {
        m_PlantName = string.Empty;
        m_CurrentEntry = null;

        if (plantNameText != null)
            plantNameText.text = string.Empty;

        if (discoveredDateText != null)
            discoveredDateText.text = string.Empty;

        if (descriptionText != null)
            descriptionText.text = string.Empty;

        if (statusBadgeObject != null)
            statusBadgeObject.SetActive(false);

        if (canvasGroup != null)
            canvasGroup.alpha = 1f;

        ClearRuntimePhoto();

        if (plantPhotoImage != null)
        {
            plantPhotoImage.sprite = null;
            plantPhotoImage.color = EmptyPhotoColor;
        }
    }

    private void ApplyPhotoFromEntry(PlantSaveEntry entry)
    {
        if (plantPhotoImage == null)
            return;

        ClearRuntimePhoto();

        if (entry == null || !entry.HasPhoto)
        {
            plantPhotoImage.sprite = null;
            plantPhotoImage.color = EmptyPhotoColor;
            return;
        }

        try
        {
            byte[] imageBytes = Convert.FromBase64String(entry.capturedPhotoBase64);
            m_RuntimePhotoTexture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (!m_RuntimePhotoTexture.LoadImage(imageBytes))
            {
                plantPhotoImage.sprite = null;
                plantPhotoImage.color = EmptyPhotoColor;
                return;
            }

            m_RuntimePhotoSprite = Sprite.Create(
                m_RuntimePhotoTexture,
                new Rect(0f, 0f, m_RuntimePhotoTexture.width, m_RuntimePhotoTexture.height),
                new Vector2(0.5f, 0.5f));

            plantPhotoImage.sprite = m_RuntimePhotoSprite;
            plantPhotoImage.color = Color.white;
            plantPhotoImage.preserveAspect = true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[PlantSlotUI] 카드 사진 로드 실패: {ex.Message}");
            plantPhotoImage.sprite = null;
            plantPhotoImage.color = EmptyPhotoColor;
        }
    }

    private void ClearRuntimePhoto()
    {
        if (m_RuntimePhotoSprite != null)
        {
            Destroy(m_RuntimePhotoSprite);
            m_RuntimePhotoSprite = null;
        }

        if (m_RuntimePhotoTexture != null)
        {
            Destroy(m_RuntimePhotoTexture);
            m_RuntimePhotoTexture = null;
        }
    }

    private void ConfigureDiscoveryDateText()
    {
        if (discoveredDateText == null)
            return;

        discoveredDateText.textWrappingMode = TextWrappingModes.NoWrap;
        discoveredDateText.enableAutoSizing = true;
        discoveredDateText.fontSizeMin = 18;
        discoveredDateText.fontSizeMax = 30;
    }

    private void OnSlotClicked()
    {
        if (GeminiManager.Instance == null)
        {
            Debug.LogError("[PlantSlotUI] GeminiManager 인스턴스를 찾을 수 없습니다.");
            return;
        }

        if (m_CurrentEntry == null || !m_CurrentEntry.isFilled)
        {
            Debug.Log("[PlantSlotUI] 빈 카드입니다.");
            return;
        }

        GeminiManager.Instance.DisplayCachedPlantInfo(m_CurrentEntry);
    }

    private void ApplyFont(TMP_FontAsset font)
    {
        if (font == null)
            return;

        if (plantNameText != null) plantNameText.font = font;
        if (discoveredDateText != null) discoveredDateText.font = font;
        if (descriptionText != null) descriptionText.font = font;
    }
}