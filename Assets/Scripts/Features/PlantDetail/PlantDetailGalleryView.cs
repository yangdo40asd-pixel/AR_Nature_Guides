using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Display-only photographs and observations for the selected dictionary entry.</summary>
public class PlantDetailGalleryView : MonoBehaviour
{
    private static int nextSelectionOwner;
    private int selectionOwner;
    private RectTransform root, heroArea, photoBorder, photoMask, observationPanel;
    private Transform overlayHost;
    private Image mainImage;
    private TextMeshProUGUI badge, noPhoto, date;
    private Button photoButton;
    private Button sourceButton, expandButton;
    private Button retryButton;
    private Action retryReferences;
    private GameObject overlay;
    private Sprite originalPhoto;
    private RectTransform thumbnailViewport, thumbnailContent;
    private readonly Thumbnail[] thumbnails = new Thumbnail[4];
    private readonly PlantDetailGallerySelection selection = new PlantDetailGallerySelection();
    private PlantPhotoPart restorePart;
    private string restoreId;
    private string originalDate;
    private float thumbnailWidth = -1f;
    private float measuredWidth = -1f, measuredHeight = -1f, measuredAspect = -1f;
    private ObservationPoint[] observations;
    private int observationColumns = -1;

    public PlantPhotoPart SelectedPart => selection.SelectedPart;
    public string SelectedId => selection.SelectedId;
    public string PlantKey { get; private set; }

    public static PlantDetailGalleryView Create(RectTransform content, Transform overlayHost, PlantSaveEntry entry)
    {
        var rect = NatureUiTheme.Rect("Detail_Gallery", content);
        NatureUiTheme.Vertical(rect, 0, 18);
        var view = rect.gameObject.AddComponent<PlantDetailGalleryView>();
        view.root = rect;
        view.overlayHost = overlayHost;
        view.PlantKey = PlantDetailIdentity.Key(entry.plantName, entry.scientificName);
        view.selectionOwner = ++nextSelectionOwner;
        view.selection.Bind(view.selectionOwner, view.PlantKey);
        view.BuildPhoto(entry);
        return view;
    }

    private sealed class Thumbnail
    {
        public PlantPhotoPart Part;
        public RectTransform Cell, Frame;
        public RawImage Image;
        public GameObject ReferenceBadge;
        public Button Button;
        public TextMeshProUGUI Status;
        public Sprite Sprite;
        public PlantReferencePhoto Photo;
        public PlantDetailLoadState State;
    }

    private void BuildPhoto(PlantSaveEntry entry)
    {
        originalPhoto = DecodeOriginal(entry.capturedPhotoBase64);
        heroArea = NatureUiTheme.Rect("Main_Photo_Area", root);
        NatureUiTheme.Height(heroArea, 400);
        var touchSurface = heroArea.gameObject.AddComponent<Image>();
        touchSurface.color = new Color(1f, 1f, 1f, .001f);
        photoButton = heroArea.gameObject.AddComponent<Button>();
        photoButton.targetGraphic = touchSurface;
        photoButton.onClick.AddListener(OpenPhoto);
        photoBorder = NatureUiTheme.Panel("Photo_Border", heroArea, NatureUiTheme.Pale);
        photoBorder.anchorMin = photoBorder.anchorMax = new Vector2(.5f, .5f);
        photoBorder.pivot = new Vector2(.5f, .5f);
        photoBorder.GetComponent<Graphic>().raycastTarget = false;
        photoMask = NatureUiTheme.Panel("Photo_Mask", photoBorder, Color.white);
        NatureUiTheme.Stretch(photoMask, 8, 8, 8, 8);
        photoMask.GetComponent<Graphic>().raycastTarget = false;
        photoMask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        var imageRect = NatureUiTheme.Rect("Photo", photoMask);
        NatureUiTheme.Stretch(imageRect);
        mainImage = imageRect.gameObject.AddComponent<Image>();
        mainImage.preserveAspect = true;
        mainImage.raycastTarget = false;
        var badgeRect = NatureUiTheme.Panel("Photo_Kind", photoBorder, NatureUiTheme.Green);
        badgeRect.anchorMin = badgeRect.anchorMax = new Vector2(0f, 1f);
        badgeRect.pivot = new Vector2(0f, 1f);
        badgeRect.anchoredPosition = new Vector2(18, -18);
        badgeRect.sizeDelta = new Vector2(220, 52);
        badgeRect.GetComponent<Graphic>().raycastTarget = false;
        badge = NatureUiTheme.Text("Kind", badgeRect, "내가 찍은 사진", 26, Color.white);
        NatureUiTheme.Stretch(badge.rectTransform, 10, 7, 10, 7);
        badge.alignment = TextAlignmentOptions.Center;
        noPhoto = NatureUiTheme.Text("No_Photo", photoBorder, "아직 관찰 사진이 없어요.", 30, NatureUiTheme.Muted);
        NatureUiTheme.Stretch(noPhoto.rectTransform, 24, 24, 24, 24);
        noPhoto.alignment = TextAlignmentOptions.Center;
        expandButton = NatureUiTheme.Button(photoBorder, "크게 보기", OpenPhoto, false);
        var expandRect = (RectTransform)expandButton.transform;
        expandRect.sizeDelta = new Vector2(144, 64);
        // Keep the enlargement action at the bottom-right of the photograph.
        expandRect.anchorMin = expandRect.anchorMax = new Vector2(1, 0);
        expandRect.pivot = new Vector2(1, 0);
        expandRect.anchoredPosition = new Vector2(-18, 18);
        originalDate = string.IsNullOrWhiteSpace(entry.discoveredDate) ? "내가 발견한 식물" : entry.discoveredDate + " 발견";
        date = NatureUiTheme.Text("Photo_Date", root, originalDate, 25, NatureUiTheme.Muted);
        date.alignment = TextAlignmentOptions.Center;
        mainImage.sprite = originalPhoto;
        mainImage.color = originalPhoto != null ? Color.white : Color.clear;
        noPhoto.gameObject.SetActive(originalPhoto == null);
        badgeRect.gameObject.SetActive(originalPhoto != null);
        photoButton.interactable = expandButton.interactable = originalPhoto != null;
        RefreshPhotoLayout();
    }

    private Sprite DecodeOriginal(string encoded)
    {
        if (string.IsNullOrWhiteSpace(encoded) || encoded.Length > 16 * 1024 * 1024) return null;
        Texture2D texture = null;
        try
        {
            byte[] bytes = Convert.FromBase64String(encoded);
            if (!PlantImageHeader.TrySize(bytes, out int width, out int height, 8 * 1024 * 1024) ||
                width > 4096 || height > 4096 || (long)width * height > 8 * 1024 * 1024) return null;
            texture = new Texture2D(2, 2);
            if (!texture.LoadImage(bytes)) throw new FormatException();
            var owner = gameObject.AddComponent<NaturePhotoOwner>();
            owner.Texture = texture;
            owner.Sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
            return owner.Sprite;
        }
        catch (Exception)
        {
            if (texture != null) Destroy(texture);
            return null;
        }
    }

    public void BuildReferenceStrip()
    {
        var scrollArea = NatureUiTheme.Rect("Detail_Photo_Choices", root);
        NatureUiTheme.Height(scrollArea, 230);
        var dragSurface = scrollArea.gameObject.AddComponent<Image>();
        dragSurface.color = new Color(1, 1, 1, .001f);
        var scroll = scrollArea.gameObject.AddComponent<PlantDetailThumbnailScroll>();
        scroll.horizontal = true; scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 25;
        thumbnailViewport = NatureUiTheme.Rect("Viewport", scrollArea);
        NatureUiTheme.Stretch(thumbnailViewport);
        thumbnailViewport.gameObject.AddComponent<RectMask2D>();
        thumbnailContent = NatureUiTheme.Rect("Thumbnails", thumbnailViewport);
        thumbnailContent.anchorMin = Vector2.zero; thumbnailContent.anchorMax = new Vector2(0, 1);
        thumbnailContent.pivot = new Vector2(0, .5f);
        var row = thumbnailContent.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 14; row.padding = new RectOffset(2, 2, 2, 2);
        row.childControlWidth = false; row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        scroll.viewport = thumbnailViewport; scroll.content = thumbnailContent;
        string[] labels = { "내 사진", "꽃", "잎", "전체 모습" };
        for (int i = 0; i < thumbnails.Length; i++)
        {
            var part = (PlantPhotoPart)i;
            var cell = NatureUiTheme.Rect("Choice_" + part, thumbnailContent);
            NatureUiTheme.Vertical(cell, 3, 8);
            var frame = NatureUiTheme.Panel("Frame", cell, NatureUiTheme.Pale);
            var mask = NatureUiTheme.Panel("Photo_Mask", frame, Color.white);
            NatureUiTheme.Stretch(mask, 6, 6, 6, 6);
            mask.GetComponent<Graphic>().raycastTarget = false;
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var imageRect = NatureUiTheme.Rect("Photo", mask);
            NatureUiTheme.Stretch(imageRect);
            var image = imageRect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            var status = NatureUiTheme.Text("State", frame, i == 0 ? "사진 없음" : "준비 중", 23, NatureUiTheme.Muted);
            NatureUiTheme.Stretch(status.rectTransform, 8, 8, 8, 8);
            status.alignment = TextAlignmentOptions.Center;
            var button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = frame.GetComponent<Graphic>();
            button.interactable = false;
            button.onClick.AddListener(() =>
            {
                restorePart = PlantPhotoPart.MyPhoto; restoreId = null;
                SelectPhoto(part);
            });
            var label = NatureUiTheme.Text("Label", cell, labels[i], 27);
            label.alignment = TextAlignmentOptions.Center;
            NatureUiTheme.Height(label, 40);
            GameObject referenceBadge = null;
            if (i > 0)
            {
                var pill = NatureUiTheme.Panel("Reference_Badge", frame, NatureUiTheme.Background);
                pill.anchorMin = pill.anchorMax = Vector2.one;
                pill.pivot = Vector2.one;
                pill.anchoredPosition = new Vector2(-10, -10);
                pill.sizeDelta = new Vector2(64, 34);
                pill.GetComponent<Graphic>().raycastTarget = false;
                var hint = NatureUiTheme.Text("Reference", pill, "참고", 22, NatureUiTheme.Ink);
                hint.alignment = TextAlignmentOptions.Center;
                NatureUiTheme.Stretch(hint.rectTransform, 4, 2, 4, 2);
                referenceBadge = pill.gameObject;
                referenceBadge.SetActive(false);
            }
            thumbnails[i] = new Thumbnail
            {
                Part = part, Cell = cell, Frame = frame, Image = image, Button = button,
                Status = status, ReferenceBadge = referenceBadge
            };
        }
        thumbnails[0].Sprite = originalPhoto;
        RefreshThumbnail(thumbnails[0], originalPhoto == null ? PlantDetailLoadState.Empty : PlantDetailLoadState.Ready);
        NatureUiTheme.Text("Compare_Hint", root, "작은 사진을 누르면 크게 볼 수 있어요.", 24, NatureUiTheme.Muted);
        sourceButton = NatureUiTheme.Button(root, "사진 출처 보기", OpenSource, false);
        sourceButton.gameObject.SetActive(false);
        retryButton = NatureUiTheme.Button(root, "참고 사진 다시 불러오기", () =>
        {
            restorePart = PlantPhotoPart.MyPhoto; restoreId = null;
            SelectPhoto(PlantPhotoPart.MyPhoto);
            ClearReferences();
            retryButton.gameObject.SetActive(false);
            retryReferences?.Invoke();
        }, false);
        retryButton.gameObject.SetActive(false);
        thumbnailWidth = -1;
        RefreshPhotoLayout();
    }

    public void SetReferenceRetry(Action retry) => retryReferences = retry;

    public void ApplyReference(PlantPhotoPart part, PlantReferencePhoto photo, Sprite sprite, PlantDetailLoadState state)
    {
        if (!isActiveAndEnabled || part < PlantPhotoPart.Flower || part > PlantPhotoPart.Whole) return;
        var cell = thumbnails[(int)part];
        if (cell == null) return;
        bool accepted = photo != null && photo.IsValid(PlantKey);
        cell.Photo = accepted ? photo : null;
        cell.Sprite = accepted ? sprite : null;
        RefreshThumbnail(cell, accepted ? state : PlantDetailLoadState.Empty);
        cell.State = state;
        bool failed = false;
        foreach (var item in thumbnails) failed |= item.State == PlantDetailLoadState.Failed;
        retryButton.gameObject.SetActive(failed);
        if (SelectedPart == part && (cell.Sprite == null || cell.Photo == null || cell.Photo.Id != SelectedId))
        {
            TryCloseOverlay(); SelectPhoto(PlantPhotoPart.MyPhoto);
        }
        if (restorePart == part && photo != null && photo.Id == restoreId)
        {
            if (state == PlantDetailLoadState.Ready && cell.Sprite != null) SelectPhoto(part);
            if (state != PlantDetailLoadState.Loading) { restorePart = PlantPhotoPart.MyPhoto; restoreId = null; }
        }
    }

    public void RestoreSelection(PlantPhotoPart part, string id)
    {
        if (part < PlantPhotoPart.Flower || part > PlantPhotoPart.Whole || string.IsNullOrEmpty(id)) return;
        restorePart = part; restoreId = id;
        var cell = thumbnails[(int)part];
        if (cell != null && cell.Photo != null && cell.Photo.Id == id && cell.Sprite != null) SelectPhoto(part);
    }

    private void RefreshThumbnail(Thumbnail cell, PlantDetailLoadState state)
    {
        bool available = cell.Sprite != null;
        cell.Image.texture = available ? cell.Sprite.texture : null;
        if (available)
        {
            Rect source = cell.Sprite.rect;
            var crop = PlantDetailSquareCrop.Measure(source.width, source.height);
            cell.Image.uvRect = new Rect(
                (source.x + crop.X * source.width) / cell.Sprite.texture.width,
                (source.y + crop.Y * source.height) / cell.Sprite.texture.height,
                crop.Width * source.width / cell.Sprite.texture.width,
                crop.Height * source.height / cell.Sprite.texture.height);
        }
        cell.Image.color = available ? Color.white : Color.clear;
        if (cell.ReferenceBadge != null) cell.ReferenceBadge.SetActive(available);
        cell.Button.interactable = available;
        cell.Status.gameObject.SetActive(!available);
        cell.Status.text = state == PlantDetailLoadState.Loading ? "불러오는 중" :
            state == PlantDetailLoadState.Failed ? "불러오기 실패" : "사진 없음";
        cell.Frame.GetComponent<Graphic>().color = SelectedPart == cell.Part ? NatureUiTheme.Green : NatureUiTheme.Pale;
    }

    private void SelectPhoto(PlantPhotoPart part)
    {
        var cell = thumbnails[(int)part];
        bool available = cell.Sprite != null || part == PlantPhotoPart.MyPhoto;
        string id = cell.Photo != null ? cell.Photo.Id : "";
        if (!selection.Select(selectionOwner, PlantKey, part, id, available)) return;
        TryCloseOverlay();
        mainImage.sprite = cell.Sprite;
        mainImage.color = cell.Sprite != null ? Color.white : Color.clear;
        noPhoto.gameObject.SetActive(cell.Sprite == null);
        badge.transform.parent.gameObject.SetActive(cell.Sprite != null);
        badge.text = part == PlantPhotoPart.MyPhoto ? "내가 찍은 사진" : "참고 사진";
        date.text = part == PlantPhotoPart.MyPhoto ? originalDate : cell.Photo.Creator + " · " + cell.Photo.License;
        photoButton.interactable = expandButton.interactable = cell.Sprite != null;
        sourceButton.gameObject.SetActive(part != PlantPhotoPart.MyPhoto && cell.Photo != null);
        foreach (var thumbnail in thumbnails)
            thumbnail.Frame.GetComponent<Graphic>().color = thumbnail.Part == part ? NatureUiTheme.Green : NatureUiTheme.Pale;
        measuredAspect = -1;
        RefreshPhotoLayout();
    }

    private void LateUpdate()
    {
        RefreshPhotoLayout();
        RefreshObservations();
    }

    private void RefreshPhotoLayout()
    {
        if (root == null || heroArea == null) return;
        var safe = overlayHost as RectTransform;
        float width = root.rect.width;
        float height = safe != null ? safe.rect.height : 1920;
        float aspect = mainImage.sprite != null ? mainImage.sprite.rect.width / mainImage.sprite.rect.height : 1f;
        bool thumbnailLayoutPending = thumbnailViewport != null && thumbnailWidth < 0f;
        if (width <= 0 || (!thumbnailLayoutPending && Mathf.Abs(width - measuredWidth) < .5f && Mathf.Abs(height - measuredHeight) < .5f &&
            Mathf.Abs(aspect - measuredAspect) < .001f)) return;
        measuredWidth = width; measuredHeight = height; measuredAspect = aspect;
        var layout = PlantDetailPhotoLayout.Measure(width, height, aspect);
        photoBorder.sizeDelta = new Vector2(layout.Width + 16, layout.Height + 16);
        NatureUiTheme.Height(heroArea, Mathf.Max(96f, layout.Height + 16));
        badge.transform.parent.gameObject.SetActive(mainImage.sprite != null && layout.Width >= 260 && layout.Height >= 110);
        expandButton.gameObject.SetActive(mainImage.sprite != null && layout.Width >= 180 && layout.Height >= 100);
        if (thumbnailViewport != null)
        {
            float itemWidth = Mathf.Clamp((width - 46) / 4f, 132, 220);
            if (Mathf.Abs(itemWidth - thumbnailWidth) > .5f)
            {
                thumbnailWidth = itemWidth;
                NatureUiTheme.Height(thumbnailViewport.parent.GetComponent<RectTransform>(), itemWidth + 58);
                thumbnailContent.sizeDelta = new Vector2(itemWidth * 4 + 46, 0);
                foreach (var cell in thumbnails)
                {
                    cell.Cell.sizeDelta = new Vector2(itemWidth, 0);
                    NatureUiTheme.Height(cell.Frame, itemWidth);
                }
            }
        }
    }

    public void SetObservations(ObservationPoint[] points)
    {
        if (!PlantObservationPolicy.IsValid(points)) points = PlantObservationPolicy.Fallback;
        observations = points;
        observationColumns = -1;
        if (observationPanel == null)
        {
            observationPanel = NatureUiTheme.Panel("Observation_Points", root, Color.white);
            NatureUiTheme.Vertical(observationPanel, 26, 16);
        }
        RefreshObservations();
    }

    private void RefreshObservations()
    {
        if (observationPanel == null || observations == null || root == null) return;
        int columns = PlantDetailObservationLayout.Columns(root.rect.width, observations.Length);
        if (columns == observationColumns) return;
        observationColumns = columns;
        NatureUiTheme.Clear(observationPanel);
        NatureUiTheme.Text("Title", observationPanel, "이렇게 관찰해 봐요", 34);
        for (int start = 0; start < observations.Length; start += columns)
        {
            var row = NatureUiTheme.Rect("Observation_Row", observationPanel);
            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 20;
            rowLayout.childControlWidth = rowLayout.childControlHeight = true;
            // Only observation cells share spare width; forcing every child to expand
            // also grows the two-pixel dividers into blocks and squeezes the text.
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = true;
            rowLayout.childAlignment = TextAnchor.UpperLeft;
            int end = Mathf.Min(start + columns, observations.Length);
            for (int index = start; index < end; index++)
            {
                if (index > start)
                {
                    var separator = NatureUiTheme.Panel("Point_Separator", row, NatureUiTheme.Pale, false);
                    separator.GetComponent<Graphic>().raycastTarget = false;
                    var separatorLayout = separator.gameObject.AddComponent<LayoutElement>();
                    separatorLayout.minWidth = separatorLayout.preferredWidth = 2;
                    separatorLayout.flexibleWidth = 0;
                }
                BuildObservation(row, observations[index]);
            }
        }
    }

    private static void BuildObservation(Transform row, ObservationPoint point)
    {
        var item = NatureUiTheme.Rect("Observation_" + point.Title, row);
        NatureUiTheme.Vertical(item, 0, 10);
        var itemLayout = item.gameObject.AddComponent<LayoutElement>();
        itemLayout.minWidth = itemLayout.preferredWidth = 0;
        itemLayout.flexibleWidth = 1;
        var titleRow = NatureUiTheme.Rect("Title_Row", item);
        NatureUiTheme.Height(titleRow, 44);
        var titleLayout = titleRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        titleLayout.childControlWidth = titleLayout.childControlHeight = true;
        titleLayout.childForceExpandWidth = titleLayout.childForceExpandHeight = false;
        var chip = NatureUiTheme.Panel("Title_Chip", titleRow, NatureUiTheme.Pale);
        chip.GetComponent<Graphic>().raycastTarget = false;
        var chipLayout = NatureUiTheme.Height(chip, 44);
        chipLayout.minWidth = 0;
        chipLayout.preferredWidth = Mathf.Min(300, 28 + point.Title.Length * 29);
        var title = NatureUiTheme.Text("Point_Title", chip, point.Title, 29);
        NatureUiTheme.Stretch(title.rectTransform, 12, 4, 12, 4);
        title.alignment = TextAlignmentOptions.Center;
        title.enableAutoSizing = true;
        title.fontSizeMin = 22;
        title.fontSizeMax = 29;
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.overflowMode = TextOverflowModes.Ellipsis;
        NatureUiTheme.Text("Point_Text", item, point.Text, 28, NatureUiTheme.Muted);
    }

    private void OpenPhoto()
    {
        if (mainImage == null || mainImage.sprite == null || !isActiveAndEnabled) return;
        TryCloseOverlay();
        var modal = NatureUiTheme.Panel("Detail_Photo_Expanded", overlayHost, new Color(.04f, .08f, .06f, .96f), false);
        NatureUiTheme.Stretch(modal);
        overlay = modal.gameObject;
        var close = NatureUiTheme.Button(modal, "X", () => TryCloseOverlay(), false);
        var closeRect = (RectTransform)close.transform;
        closeRect.anchorMin = closeRect.anchorMax = Vector2.one;
        closeRect.pivot = Vector2.one;
        closeRect.anchoredPosition = new Vector2(-24, -24);
        closeRect.sizeDelta = new Vector2(88, 76);
        var imageRect = NatureUiTheme.Rect("Expanded_Photo", modal);
        NatureUiTheme.Stretch(imageRect, 24, 96, 24, 124);
        var image = imageRect.gameObject.AddComponent<Image>();
        image.sprite = mainImage.sprite; image.preserveAspect = true; image.raycastTarget = false;
        var caption = NatureUiTheme.Text("Photo_Kind", modal, badge.text, 28, Color.white);
        caption.rectTransform.anchorMin = Vector2.zero; caption.rectTransform.anchorMax = new Vector2(1, 0);
        caption.rectTransform.offsetMin = new Vector2(24, 24); caption.rectTransform.offsetMax = new Vector2(-24, 80);
        caption.alignment = TextAlignmentOptions.Center;
        closeRect.SetAsLastSibling();
    }

    private void OpenSource()
    {
        var photo = thumbnails[(int)SelectedPart].Photo;
        if (photo == null || !photo.IsValid(PlantKey) || !isActiveAndEnabled) return;
        TryCloseOverlay();
        var modal = NatureUiTheme.Panel("Detail_Photo_Source", overlayHost, NatureUiTheme.Background, false);
        NatureUiTheme.Stretch(modal); overlay = modal.gameObject;
        var title = NatureUiTheme.Text("Title", modal, "참고 사진 출처", 38);
        title.rectTransform.anchorMin = new Vector2(0, 1); title.rectTransform.anchorMax = Vector2.one;
        title.rectTransform.offsetMin = new Vector2(30, -98); title.rectTransform.offsetMax = new Vector2(-140, -28);
        var close = NatureUiTheme.Button(modal, "X", () => TryCloseOverlay(), false);
        var closeRect = (RectTransform)close.transform;
        closeRect.anchorMin = closeRect.anchorMax = Vector2.one; closeRect.pivot = Vector2.one;
        closeRect.anchoredPosition = new Vector2(-24, -24); closeRect.sizeDelta = new Vector2(88, 76);
        var content = NatureUiTheme.Scroll(modal, 125, 28, out _);
        NatureUiTheme.Text("File", content, photo.FileTitle, 30);
        NatureUiTheme.Text("Creator", content, "제작자  " + photo.Creator, 28, NatureUiTheme.Muted);
        NatureUiTheme.Text("License", content, "이용 조건  " + photo.License, 28, NatureUiTheme.Muted);
        NatureUiTheme.Text("Reference_Hint", content, "다른 곳에서 촬영한 참고 사진이에요. 직접 발견한 모습과 비교해 보세요.", 28);
        NatureUiTheme.Button(content, "원본 사진 페이지 열기", () => Application.OpenURL(photo.SourcePage));
        NatureUiTheme.Button(content, "이용 조건 페이지 열기", () => Application.OpenURL(photo.LicenseUrl), false);
    }

    public bool TryCloseOverlay()
    {
        if (overlay == null) return false;
        overlay.SetActive(false);
        Destroy(overlay);
        overlay = null;
        return true;
    }

    public void Suspend()
    {
        TryCloseOverlay();
        if (mainImage != null) mainImage.sprite = null;
        ClearReferences();
        GetComponent<PlantReferencePhotoService>()?.Cancel();
        GetComponent<PlantObservationContentService>()?.Cancel();
    }

    public void ResumeContent()
    {
        if (!isActiveAndEnabled || thumbnails[0] == null) return;
        PlantPhotoPart previousPart = SelectedPart;
        string previousId = SelectedId;
        SelectPhoto(PlantPhotoPart.MyPhoto);
        RestoreSelection(previousPart, previousId);
        retryReferences?.Invoke();
    }

    private void ClearReferences()
    {
        foreach (var cell in thumbnails)
        {
            if (cell == null || cell.Part == PlantPhotoPart.MyPhoto) continue;
            cell.Image.texture = null; cell.Sprite = null;
            cell.Photo = null; cell.State = PlantDetailLoadState.Empty;
            if (cell.ReferenceBadge != null) cell.ReferenceBadge.SetActive(false);
            cell.Image.color = Color.clear;
            cell.Status.gameObject.SetActive(true);
            cell.Status.text = "불러오는 중";
            cell.Button.interactable = false;
        }
    }

    private void OnDisable() => Suspend();
    private void OnDestroy() => TryCloseOverlay();
}

/// <summary>Horizontal thumbnail drags stay local; vertical drags move the detail page.</summary>
public sealed class PlantDetailThumbnailScroll : ScrollRect
{
    private ScrollRect outerScroll;
    private bool forwardVertical;

    protected override void Awake()
    {
        base.Awake();
        outerScroll = transform.parent != null ? transform.parent.GetComponentInParent<ScrollRect>() : null;
    }

    public override void OnBeginDrag(PointerEventData eventData)
    {
        Vector2 gesture = eventData.position - eventData.pressPosition;
        forwardVertical = outerScroll != null && Mathf.Abs(gesture.y) > Mathf.Abs(gesture.x);
        if (forwardVertical) outerScroll.OnBeginDrag(eventData);
        else base.OnBeginDrag(eventData);
    }

    public override void OnInitializePotentialDrag(PointerEventData eventData)
    {
        base.OnInitializePotentialDrag(eventData);
        if (outerScroll != null) outerScroll.OnInitializePotentialDrag(eventData);
    }

    public override void OnScroll(PointerEventData eventData)
    {
        if (outerScroll != null) outerScroll.OnScroll(eventData);
        else base.OnScroll(eventData);
    }

    public override void OnDrag(PointerEventData eventData)
    {
        if (forwardVertical) outerScroll.OnDrag(eventData);
        else base.OnDrag(eventData);
    }

    public override void OnEndDrag(PointerEventData eventData)
    {
        if (forwardVertical && outerScroll != null) outerScroll.OnEndDrag(eventData);
        else base.OnEndDrag(eventData);
        forwardVertical = false;
    }
}
