using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 비하인드 갤러리(목록) + 상세 보기 화면을 관리한다.
// 실제 비하인드 이미지/텍스트가 아직 준비되지 않아, entries가 비어있으면 12일치 임시
// 데이터(제목만 "1일차".."12일차", 본문은 안내 문구, 이미지는 없음)로 채워서 보여준다.
// 나중에 실제 콘텐츠가 준비되면 인스펙터의 entries 리스트를 채워 넣으면 된다.
public class BehindGalleryUI : MonoBehaviour
{
    [System.Serializable]
    public class BehindEntry
    {
        public string title;
        [TextArea(3, 8)] public string body;
        public Sprite image;
    }

    [Header("갤러리(목록) 화면")]
    [SerializeField] GameObject galleryPanel;
    [SerializeField] Transform contentParent;
    [SerializeField] GameObject itemPrefab;
    [SerializeField] GameObject galleryCloseButton;

    [Header("상세 보기 화면")]
    [SerializeField] GameObject detailPanel;
    [SerializeField] Image detailImage;
    [SerializeField] TextMeshProUGUI detailTitleText;
    [SerializeField] TextMeshProUGUI detailBodyText;
    [SerializeField] GameObject detailCloseButton;

    [Header("비하인드 목록 (비어있으면 12일치 임시 데이터로 자동 채움)")]
    [SerializeField] List<BehindEntry> entries = new List<BehindEntry>();

    const int PLACEHOLDER_DAY_COUNT = 12;

    void Awake()
    {
        if (galleryPanel != null) galleryPanel.SetActive(false);
        if (detailPanel != null) detailPanel.SetActive(false);

        AttachClick(galleryCloseButton, CloseGallery);
        AttachClick(detailCloseButton, CloseDetail);

        if (entries.Count == 0)
            entries = BuildPlaceholderEntries();

        EnsureGridLayout();
    }

    // contentParent에 GridLayoutGroup이 없으면 코드에서 직접 추가한다 (RecipeBookManager와 동일한 패턴)
    void EnsureGridLayout()
    {
        if (contentParent == null) return;

        var grid = contentParent.GetComponent<GridLayoutGroup>();
        if (grid == null)
        {
            grid = contentParent.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(220, 240);
            grid.spacing = new Vector2(16, 16);
            grid.padding = new RectOffset(16, 16, 16, 16);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.constraint = GridLayoutGroup.Constraint.Flexible;
        }
    }

    List<BehindEntry> BuildPlaceholderEntries()
    {
        var list = new List<BehindEntry>();
        for (int i = 1; i <= PLACEHOLDER_DAY_COUNT; i++)
        {
            list.Add(new BehindEntry
            {
                title = $"{i}일차",
                body = "아직 준비 중인 비하인드입니다.\n실제 이미지와 내용은 추후 추가될 예정입니다.",
                image = null
            });
        }
        return list;
    }

    public void Open()
    {
        if (galleryPanel != null) galleryPanel.SetActive(true);
        RefreshGrid();
    }

    void RefreshGrid()
    {
        if (contentParent == null || itemPrefab == null) return;

        for (int i = contentParent.childCount - 1; i >= 0; i--)
            Destroy(contentParent.GetChild(i).gameObject);

        foreach (var entry in entries)
        {
            GameObject item = Instantiate(itemPrefab, contentParent);
            item.SetActive(true);

            var label = item.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
            if (label != null) label.text = entry.title;

            var icon = item.transform.Find("Icon")?.GetComponent<Image>();
            if (icon != null) icon.sprite = entry.image;

            var handler = item.GetComponent<BehindGalleryItem>();
            if (handler == null) handler = item.AddComponent<BehindGalleryItem>();
            handler.Setup(entry, OpenDetail);
        }
    }

    void OpenDetail(BehindEntry entry)
    {
        if (detailPanel == null) return;

        if (detailImage != null) detailImage.sprite = entry.image;
        if (detailTitleText != null) detailTitleText.text = entry.title;
        if (detailBodyText != null) detailBodyText.text = entry.body;

        detailPanel.SetActive(true);
    }

    void CloseDetail()
    {
        if (detailPanel != null) detailPanel.SetActive(false);
    }

    // 갤러리 자체를 닫을 때(X) - 목록 화면으로 돌아가는 게 아니라 로비로 완전히 돌아간다
    void CloseGallery()
    {
        CloseDetail();
        if (galleryPanel != null) galleryPanel.SetActive(false);
    }

    void AttachClick(GameObject go, System.Action action)
    {
        if (go == null) return;
        var relay = go.GetComponent<UiClickAction>();
        if (relay == null) relay = go.AddComponent<UiClickAction>();
        relay.onClick = action;
    }
}
