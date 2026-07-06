using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// -------------------------------------------------------
// 레시피북 아이콘(Recipe Book 오브젝트)에 붙이는 스크립트.
// 클릭하면 패널이 열리고, 그 시점까지 해금된 GameManager.recipes를
// 하나씩 항목(prefab)으로 만들어 보여줍니다.
//
// 사용법(인스펙터):
// 1) recipeBookPanel  : 열고 닫을 패널 GameObject (기본 비활성)
// 2) contentParent     : 패널 안에서 항목들이 나열될 부모(ScrollView의 Content 등)
// 3) itemPrefab        : 레시피 한 개를 표시할 프리팹
//                        (아이콘용 Image + 이름용 Text/TMP_Text 를 자식으로 가진 간단한 UI)
// 4) closeButton       : 패널 닫기 버튼 (선택)
//
// Recipe Book 오브젝트 자체가 SpriteRenderer(월드 오브젝트)라면
// OnMouseDown으로 클릭을 받고, UI 버튼이라면 ToggleRecipeBook()을
// Button.onClick에 연결해서 써도 됩니다.
// -------------------------------------------------------
public class RecipeBookManager : MonoBehaviour
{
    public static RecipeBookManager instance;

    [Header("패널")]
    [SerializeField] GameObject recipeBookPanel;
    [SerializeField] Transform contentParent;
    [SerializeField] GameObject itemPrefab;
    [SerializeField] Button closeButton;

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
    }

    // 레시피북 오브젝트 자체를 클릭했을 때 (SpriteRenderer + Collider가 있는 경우)
    void OnMouseDown()
    {
        ToggleRecipeBook();
    }

    public void ToggleRecipeBook()
    {
        if (recipeBookPanel == null) return;

        bool nowOpen = !recipeBookPanel.activeSelf;
        recipeBookPanel.SetActive(nowOpen);

        if (nowOpen)
            RefreshList();
    }

    public void OpenRecipeBook()
    {
        if (recipeBookPanel == null) return;
        recipeBookPanel.SetActive(true);
        RefreshList();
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

        if (GameManager.instance == null || contentParent == null || itemPrefab == null)
            return;

        // 중복 없이, 이름순으로 정렬해서 표시 (원하는 정렬 기준으로 바꿔도 됨)
        var recipes = GameManager.instance.recipes
            .Where(r => r != null)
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

            // 이름 텍스트 (자식 오브젝트 이름을 "NameText"로 둔다고 가정)
            TextMeshProUGUI nameText = item.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>()
                            ?? item.GetComponentInChildren<TextMeshProUGUI>();
            if (nameText != null)
                nameText.text = recipe.drinkName;

            // 재료 목록 텍스트가 있다면 함께 표시 (자식 오브젝트 이름을 "IngredientsText"로 둔다고 가정)
            TextMeshProUGUI ingredientsText = item.transform.Find("IngredientsText")?.GetComponent<TextMeshProUGUI>();
            if (ingredientsText != null)
                ingredientsText.text = string.Join(" + ", recipe.ingredients);
        }
    }
}
