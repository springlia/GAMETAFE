using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 정산창(하루 결산 패널)의 빈 구역에 "내일 새로 해금되는 재료"를 아이콘+이름으로 미리 보여준다.
// SatisfactionManager.ShowDaySummary()에서 정산창을 띄울 때마다 Refresh()를 호출해 갱신한다.
public class UnlockedIngredientsUI : MonoBehaviour
{
    public static UnlockedIngredientsUI instance;

    [SerializeField] Transform contentParent;
    [SerializeField] GameObject itemPrefab;

    void Awake()
    {
        instance = this;
        EnsureGridLayout();
    }

    // contentParent에 GridLayoutGroup이 없으면 코드에서 직접 추가한다 (BehindGalleryUI/RecipeBookManager와 동일한 패턴)
    void EnsureGridLayout()
    {
        if (contentParent == null) return;

        var grid = contentParent.GetComponent<GridLayoutGroup>();
        if (grid == null)
        {
            grid = contentParent.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(160, 170);
            grid.spacing = new Vector2(12, 12);
            grid.padding = new RectOffset(8, 8, 8, 8);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.constraint = GridLayoutGroup.Constraint.Flexible;
        }
    }

    // 정산창은 "내일 해금되는 재료"를 하루 먼저 보여준다(예: 1일차 정산창에서 2일차에
    // 새로 풀리는 재료를 미리 안내). 마지막 날 정산창에는 다음 날이 없으므로 아무것도 안 뜬다.
    public void Refresh()
    {
        if (contentParent == null || itemPrefab == null || GameManager.instance == null) return;

        for (int i = contentParent.childCount - 1; i >= 0; i--)
            Destroy(contentParent.GetChild(i).gameObject);

        var nextDay = DayManager.instance?.NextDay;
        if (nextDay == null || nextDay.unlockedIngredients == null) return;

        var icons = GameManager.instance.BuildIngredientIconLookup();

        foreach (var type in nextDay.unlockedIngredients)
        {
            GameObject item = Instantiate(itemPrefab, contentParent);
            item.SetActive(true);

            var icon = item.transform.Find("Icon")?.GetComponent<Image>();
            if (icon != null) icon.sprite = icons.TryGetValue(type, out var sprite) ? sprite : null;

            var label = item.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
            if (label != null) label.text = type.ToKoreanName();
        }
    }
}
