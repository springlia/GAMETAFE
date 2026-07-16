using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// -------------------------------------------------------
// 레시피북 아이콘(Recipe Book 오브젝트)에 붙이는 스크립트.
// 클릭하면 패널이 열리고, 그 시점까지 해금된 GameManager.recipes를
// 하나씩 항목(prefab)으로 만들어 보여줍니다.
//
// [중요] 이 오브젝트는 UI Canvas 위의 Image이므로 OnMouseDown이 동작하지
// 않습니다. 대신 IPointerClickHandler를 구현해서 UI 클릭 이벤트를 받습니다.
// (씬에 EventSystem 오브젝트가 있어야 동작합니다 - 보통 Canvas 만들 때 자동 생성됨)
//
// 사용법(인스펙터):
// 1) recipeBookPanel  : 열고 닫을 패널 GameObject (기본 비활성)
// 2) contentParent     : 패널 안에서 항목들이 나열될 부모(ScrollView의 Content 등)
// 3) itemPrefab        : 레시피 한 개를 표시할 프리팹
//                        (아이콘용 Image + 이름용 TMP_Text 를 자식으로 가진 간단한 UI)
// 4) closeButton       : 패널 닫기 버튼 (선택)
// -------------------------------------------------------
public class RecipeBookManager : MonoBehaviour, IPointerClickHandler
{
    public static RecipeBookManager instance;

    [Header("패널")]
    [SerializeField] GameObject recipeBookPanel;
    [SerializeField] Transform contentParent;
    [SerializeField] GameObject itemPrefab;
    [SerializeField] Button closeButton;

    [Header("상세 정보 (스크롤뷰에서 음료 아이콘 클릭 시 표시)")]
    [SerializeField] TextMeshProUGUI detailText;
    [SerializeField] string detailPlaceholder = "음료를 선택하세요";

    // 이미 만들어 둔 항목들을 재사용/정리하기 위한 캐시
    private readonly List<GameObject> spawnedItems = new List<GameObject>();

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        if (recipeBookPanel != null)
            recipeBookPanel.SetActive(false);

        if (closeButton != null)
            closeButton.onClick.AddListener(CloseRecipeBook);

        EnsureGridLayout();
    }

    // contentParent에 GridLayoutGroup이 없으면 코드에서 직접 추가해서
    // 인스펙터 설정 여부와 상관없이 항목들이 겹치지 않고 격자로 정렬되도록 보장 (issue #1)
    void EnsureGridLayout()
    {
        if (contentParent == null) return;

        var grid = contentParent.GetComponent<GridLayoutGroup>();
        if (grid == null)
        {
            grid = contentParent.gameObject.AddComponent<GridLayoutGroup>();

            // 아이템 프리팹의 RectTransform 크기를 기준으로 셀 크기를 잡는다 (없으면 기본값)
            Vector2 cellSize = new Vector2(160, 200);
            if (itemPrefab != null)
            {
                var itemRect = itemPrefab.GetComponent<RectTransform>();
                if (itemRect != null && itemRect.rect.width > 0 && itemRect.rect.height > 0)
                    cellSize = new Vector2(itemRect.rect.width, itemRect.rect.height);
            }

            grid.cellSize = cellSize;
            grid.spacing = new Vector2(16, 16);
            grid.padding = new RectOffset(16, 16, 16, 16);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.constraint = GridLayoutGroup.Constraint.Flexible;
        }

        // 항목이 늘어나는 만큼 콘텐츠 영역 세로 크기도 자동으로 늘어나도록
        var fitter = contentParent.GetComponent<ContentSizeFitter>();
        if (fitter == null)
            fitter = contentParent.gameObject.AddComponent<ContentSizeFitter>();

        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    // 레시피북 아이콘(UI Image)을 클릭했을 때 (EventSystem을 통해 호출됨)
    public void OnPointerClick(PointerEventData eventData)
    {
        ToggleRecipeBook();

        ClickPopEffect.GetOrAdd(gameObject).Play();
    }

    public void ToggleRecipeBook()
    {
        if (recipeBookPanel == null) return;

        bool nowOpen = !recipeBookPanel.activeSelf;
        recipeBookPanel.SetActive(nowOpen);

        if (nowOpen)
            RefreshList();

        TutorialManager.instance?.OnRecipeBookToggled(nowOpen);
    }

    public void OpenRecipeBook()
    {
        if (recipeBookPanel == null) return;
        recipeBookPanel.SetActive(true);
        RefreshList();
    }

    // 스크롤뷰의 음료 아이콘(RecipeBookItem)을 클릭했을 때 호출됨 -
    // 오른쪽 상세 텍스트를 클릭한 음료에 필요한 재료로 바꿔준다.
    public void OnRecipeItemClicked(RecipeSO recipe)
    {
        if (detailText == null || recipe == null) return;

        string ingredients = recipe.ingredients != null
            ? string.Join(" + ", recipe.ingredients.Select(i => i.ToKoreanName()))
            : "";

        detailText.text = $"{recipe.drinkName}\n{ingredients}";

        TutorialManager.instance?.OnRecipeItemClicked(recipe);
    }

    // 스크롤뷰에 지금 표시된 항목 중 특정 레시피의 아이콘을 찾는다 (튜토리얼 스포트라이트용)
    public Transform GetItemTransform(RecipeSO recipe)
    {
        if (recipe == null) return null;

        foreach (var go in spawnedItems)
        {
            if (go == null) continue;

            var item = go.GetComponent<RecipeBookItem>();
            if (item != null && item.Recipe == recipe)
                return go.transform;
        }

        return null;
    }

    public void CloseRecipeBook()
    {
        if (recipeBookPanel != null)
            recipeBookPanel.SetActive(false);
    }

    // 현재 해금된 레시피 목록(GameManager.recipes)으로 UI를 다시 그림
    void RefreshList()
    {
        // 기존 항목 제거
        foreach (var go in spawnedItems)
            if (go != null) Destroy(go);
        spawnedItems.Clear();

        // 상세 텍스트는 새로 열 때마다 안내 문구로 초기화 (issue #5)
        if (detailText != null)
            detailText.text = detailPlaceholder;

        if (GameManager.instance == null || contentParent == null || itemPrefab == null)
            return;

        // 중복 없이, 지금 재료가 모두 해금되어 실제로 만들 수 있는 레시피만 이름순으로 표시
        var recipes = GameManager.instance.recipes
            .Where(r => r != null && GameManager.instance.IsRecipeMakeable(r))
            .Distinct()
            .OrderBy(r => r.drinkName)
            .ToList();

        foreach (var recipe in recipes)
        {
            GameObject item = Instantiate(itemPrefab, contentParent);
            spawnedItems.Add(item);

            // 아이콘 (자식 오브젝트 이름을 "Icon"으로 둔다고 가정, 없으면 첫 Image 사용)
            Image icon = item.transform.Find("Icon")?.GetComponent<Image>()
                         ?? item.GetComponentInChildren<Image>();
            if (icon != null)
                icon.sprite = recipe.sprite;

            // 클릭하면 오른쪽 상세 텍스트가 이 레시피의 재료로 바뀌도록 연결 (issue #5)
            RecipeBookItem clickHandler = item.GetComponent<RecipeBookItem>()
                                           ?? item.AddComponent<RecipeBookItem>();
            clickHandler.Setup(recipe);
        }
    }
}
