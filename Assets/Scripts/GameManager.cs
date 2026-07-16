using JetBrains.Annotations;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

public enum IngredientType
{
    Shot = 1,
    Water = 2,
    Ice = 3,
    Milk = 4,
    Sparkling = 5,
    Strawberry = 6,
    Orange = 7,
    IceTeaPeach = 8,
    IceTeaLemon = 9,
    SugarSyrup = 10,
    HazelnutSyrup = 11,
    CaramelSyrup = 12,
    VanillaSyrup = 13,
    MatchaPowder = 14,
    Icecream = 15,
    Bread = 16
}

// 재료 이름을 UI에 한글로 표시하기 위한 매핑 (issue: 레시피북에 영문 enum 이름이 그대로 노출됨)
public static class IngredientTypeExtensions
{
    private static readonly Dictionary<IngredientType, string> koreanNames = new Dictionary<IngredientType, string>
    {
        { IngredientType.Shot, "샷" },
        { IngredientType.Water, "물" },
        { IngredientType.Ice, "얼음" },
        { IngredientType.Milk, "우유" },
        { IngredientType.Sparkling, "탄산수" },
        { IngredientType.Strawberry, "딸기" },
        { IngredientType.Orange, "오렌지" },
        { IngredientType.IceTeaPeach, "복숭아 아이스티" },
        { IngredientType.IceTeaLemon, "레몬 아이스티" },
        { IngredientType.SugarSyrup, "설탕 시럽" },
        { IngredientType.HazelnutSyrup, "헤이즐넛 시럽" },
        { IngredientType.CaramelSyrup, "카라멜 시럽" },
        { IngredientType.VanillaSyrup, "바닐라 시럽" },
        { IngredientType.MatchaPowder, "말차 가루" },
        { IngredientType.Icecream, "아이스크림" },
        { IngredientType.Bread, "빵" },
    };

    public static string ToKoreanName(this IngredientType type)
    {
        return koreanNames.TryGetValue(type, out var name) ? name : type.ToString();
    }
}

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    public List<IngredientType> selectedIngredients = new List<IngredientType>();
    public List<RecipeSO> recipes = new List<RecipeSO>();
    public SpriteRenderer finishDrink;
    public SpriteRenderer finishDrinkHall;
    [SerializeField] Sprite trashDrink;
    [SerializeField] SpriteRenderer[] ingredientses;

    public List<CustomerSO> customers = new List<CustomerSO>();

    private CustomerSO currentCustomer;
    private RecipeSO currentDrink;

    // 스토리 연출(StoryChapterManager)에서 오늘 손님 대기열과 무관하게 손님 한 명만
    // 독립적으로 응대시킬 때 쓰는 콜백. 지정돼 있으면 서빙 완료 시 DayManager.OnCustomerServed()
    // 대신 이 콜백만 호출한다.
    private System.Action pendingStoryCustomerCallback;

    // 이 날까지 해금된 재료 종류 (issue #4: 잠긴 재료는 숨겨져야 함)
    private readonly HashSet<IngredientType> unlockedIngredientTypes = new HashSet<IngredientType>();

    //날짜
    public int nowYear = 2020;
    public string nowSeason = "봄";


    //카메라 위치
    [SerializeField] Camera cam;
    public Vector3 kitchenPos;
    public Vector3 hallPos;

    //UI 그룹
    [SerializeField] GameObject kitchenUIs;
    [SerializeField] GameObject hallUIs;

    //호감도
    [SerializeField] float maxPatienceTime = 60f;

    private float currentPatience;
    private bool isCustomerWaiting = false;

    // 오답(유효하지만 주문과 다른 레시피)을 이미 한 번 봐줬는지 여부 (issue #4)
    private bool customerGotSecondChance = false;

    [Header("호감도 경고")]
    [SerializeField] float leavingWarningThreshold = 0.15f; // 이 비율 이하로 남으면 경고 메세지 표시
    [SerializeField] float wrongDrinkPatiencePenaltyMin = 0.1f;
    [SerializeField] float wrongDrinkPatiencePenaltyMax = 0.2f;

    // 지금 대기 중인 손님에 대해 "떠날 것 같다" 경고를 이미 띄웠는지 (한 번만 표시)
    private bool hasShownLeavingWarning = false;

    [UnityEngine.Range(0f, 1f)]
    public float customerAffinity = 1f;

    [SerializeField] Slider patienceSlider;

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        for (int i = 0; i < 4; i++)
        {
            ingredientses[i].sprite = null;
        }
        ResetDrink();

        // 게임은 항상 홀에서 시작 - 주방 전용 UI(제작 버튼 등)는 명시적으로 꺼둔다 (issue #3)
        if (kitchenUIs != null) kitchenUIs.SetActive(false);
        if (hallUIs != null) hallUIs.SetActive(true);

        // '빵'은 특별 재료라 처음부터 아이콘은 보이지만, 실제로는 아직 사용할 수 없다
        UnlockIngredient(IngredientType.Bread);

        // 해금된 재료가 하나도 없는 상태로 시작 - 오늘 영업이 시작되면
        // DayManager.ApplyDayUnlocks가 그날 해금분을 반영하고 다시 갱신함 (issue #4)
        RefreshIngredientLocks();

        // 호감도(인내심) 슬라이더는 상태 표시용이라 유저가 직접 드래그하면 안 됨
        if (patienceSlider != null)
        {
            // 트랜지션을 먼저 꺼야 한다: interactable=false를 먼저 적용하면 그 순간의
            // 트랜지션(ColorTint)이 즉시 DisabledColor(반투명)를 핸들에 입혀버려서,
            // 그 다음에 transition을 None으로 바꿔도 이미 입혀진 반투명이 되돌아오지 않는다.
            patienceSlider.transition = Selectable.Transition.None;
            patienceSlider.interactable = false;

            // 씬에 저장된 슬라이더 기본값이 남아있을 수 있으므로
            // 시작 시 항상 가득 찬 상태(1.0)로 명시적으로 맞춰준다
            patienceSlider.value = 1f;
        }
    }

    private void Update()
    {
        if (!isCustomerWaiting)
            return;

        // 1일차 튜토리얼 진행 중인 첫 손님, 그리고 특별 손님(CustomerType.Special)은
        // 인내심이 실제로 깎이긴 하되 보통 손님보다 50% 느린 속도로 깎이고, 10%에서 멈추고
        // 그 밑으로는 절대 떨어지지 않는다(손님이 떠나지 않음)
        bool tutorialActive = TutorialManager.instance != null && TutorialManager.instance.IsTutorialActive;
        bool isSpecialCustomer = currentCustomer != null && currentCustomer.customerType == CustomerType.Special;
        bool slowedPatience = tutorialActive || isSpecialCustomer;

        float patienceDecayRate = slowedPatience ? 0.5f : 1f;

        currentPatience -= Time.deltaTime * patienceDecayRate;

        if (slowedPatience)
        {
            float minPatience = maxPatienceTime * 0.1f;
            if (currentPatience < minPatience) currentPatience = minPatience;
        }

        customerAffinity = currentPatience / maxPatienceTime;

        customerAffinity = Mathf.Clamp01(customerAffinity);

        patienceSlider.value = customerAffinity;
        // 디버그 확인용
        // Debug.Log(customerAffinity);

        // 손님이 곧 떠날 것 같으면(호감도가 얼마 안 남았으면) 한 번만 경고 메세지를 띄운다.
        // 튜토리얼/특별 손님은 실제로 떠나지 않으므로 이 경고는 띄우지 않는다.
        if (!slowedPatience && !hasShownLeavingWarning && customerAffinity <= leavingWarningThreshold)
        {
            hasShownLeavingWarning = true;
            MessageUI.instance?.Show("손님이 떠날 것 같다... 서두르자.");
            SfxManager.instance?.PlayTimeRunningOut();
        }

        if (customerAffinity <= 0)
        {
            Debug.Log("시간 아웃");

            // 같은 프레임/이후 프레임에 이 분기가 중복 실행되지 않도록 즉시 대기 상태를 해제
            isCustomerWaiting = false;

            // 주방에 있는 동안 호감도가 다 떨어졌다면, 손님의 말풍선을 볼 수 있도록
            // 자동으로 홀로 이동시킨다.
            if (kitchenUIs != null && kitchenUIs.activeSelf)
                MoveToHall();

            // Report time-over penalty and end this customer's turn
            if (SatisfactionManager.instance != null)
                SatisfactionManager.instance.ReportTimeOver();

            SfxManager.instance?.PlayOrderFail();

            DialogueLine timeoutLine = currentCustomer != null ? currentCustomer.timeoutLine : null;
            if (DialogueManager.instance != null)
                DialogueManager.instance.ShowResultLine(timeoutLine?.text, timeoutLine?.expression, ResetCustomerPatience);
            else
                ResetCustomerPatience();
        }
    }

    public void AddIngredient(IngredientType type, Sprite sprite)
    {
        // '빵'은 처음부터 아이콘은 보이지만, 마지막 날이 되기 전까지는 실제로 사용할 수 없는 특별 재료
        if (type == IngredientType.Bread)
        {
            bool isLastDay = DayManager.instance != null && DayManager.instance.IsLastDay;
            if (!isLastDay)
            {
                MessageUI.instance?.Show("지금은 사용할 수 없는 것 같다..");
                return;
            }
        }

        // 잠긴(아직 해금 안 된) 재료는 애초에 오브젝트가 비활성화되어 클릭도 안 되지만,
        // 혹시 모를 경우를 대비해 한 번 더 막아준다.
        if (!IsIngredientUnlocked(type))
        {
            MessageUI.instance?.Show("아직 사용할 수 없는 재료예요.");
            return;
        }

        // 튜토리얼 중 허용되는 유형이 아닌 경우 재료 선택 차단
        if (TutorialManager.instance != null &&
            TutorialManager.instance.IsTutorialActive &&
            !TutorialManager.instance.IsIngredientAllowed(type))
        {
            Debug.Log("[Tutorial] ingredient blocked: " + type);
            return;
        }

        if (selectedIngredients.Count >= 4)
        {
            MessageUI.instance?.Show("재료는 최대 4개까지만 넣을 수 있어요.");
            return;
        }
        ingredientses[selectedIngredients.Count].sprite = sprite;

        selectedIngredients.Add(type);

        // 알림 튜토리얼
        TutorialManager.instance?.OnIngredientAdded(type, selectedIngredients.Count);

        Debug.Log("현재 선택 : " + string.Join(", ", selectedIngredients));
    }
    
    public void OnClickCheckRecipe()
    {
        CheckRecipe();
    }

    public RecipeSO CheckRecipe()
    {
        // 이미 완성된 음료(또는 망친 음료 = currentDrink는 null이지만 컵에 trashDrink 스프라이트가 남아있는 상태)가
        // 있는 채로 제작 버튼을 누르면 그게 덮어써지므로, 먼저 서빙하거나 개수대에 버려서 비운 뒤에만 새로 제작할 수 있도록 막는다.
        bool hasDrinkInCup = currentDrink != null || (finishDrink != null && finishDrink.sprite == trashDrink);
        if (hasDrinkInCup)
        {
            MessageUI.instance?.Show("이미 만든 음료가 있어. 먼저 서빙하거나 개수대에 버리자.");
            return currentDrink;
        }

        SfxManager.instance?.PlayDrinkCraft();

        var sortedSelected = new List<IngredientType>(selectedIngredients);
        sortedSelected.Sort();

        foreach (var recipe in recipes)
        {
            var sortedRecipe = new List<IngredientType>(recipe.ingredients);
            sortedRecipe.Sort();

            if (sortedSelected.Count == sortedRecipe.Count &&
                sortedSelected.SequenceEqual(sortedRecipe))
            {
                finishDrink.sprite = recipe.sprite;
                finishDrinkHall.sprite = recipe.sprite;
                currentDrink = recipe;
                ResetIngredients();

                // Notify tutorial of crafted drink
                TutorialManager.instance?.OnDrinkCrafted(recipe);

                return recipe;
            }
        }

        finishDrink.sprite = trashDrink;
        finishDrinkHall.sprite = trashDrink;
        ResetIngredients();

        TutorialManager.instance?.OnDrinkCrafted(null);

        return null;
    }

    // In1~In4 슬롯을 클릭했을 때 호출 - 그 자리의 재료만 빼고, 뒤에 있던 재료들은
    // 앞으로 당겨서 빈 칸이 생기지 않게 한다.
    public void RemoveIngredientAt(int index)
    {
        if (index < 0 || index >= selectedIngredients.Count) return;

        selectedIngredients.RemoveAt(index);

        for (int i = index; i < selectedIngredients.Count; i++)
        {
            ingredientses[i].sprite = ingredientses[i + 1].sprite;
        }
        ingredientses[selectedIngredients.Count].sprite = null;

        Debug.Log("재료 제거 후 현재 선택 : " + string.Join(", ", selectedIngredients));
    }

    public void ResetIngredients()
    {
        selectedIngredients.Clear();

        for(int i = 0; i<4; i++)
        {
            ingredientses[i].sprite = null;
        }
        
        Debug.Log("지나가던 운우가 남은 재료를 먹어주었다.");
        
    }

    public void ResetDrink()
    {
        finishDrink.sprite = null;
        finishDrinkHall.sprite = null;
        currentDrink = null;
    }

    // DayManager가 오늘 다음 고객을 인계할 때 호출합니다
    // (특별 고객은 정해진 순서대로 나타나고, 일반 고객은 수영장에서 끌어옵니다)
    public void SetCurrentCustomer(CustomerSO customer)
    {
        if (customer == null)
        {
            Debug.Log("손님 데이터 없음");
            return;
        }

        // 일반 손님이 연속으로 나오는 경우, 직전 손님과 같은 메뉴를 시키지 않도록 방어한다
        RecipeSO excludeDrink = null;
        if (currentCustomer != null &&
            currentCustomer.customerType == CustomerType.Normal &&
            customer.customerType == CustomerType.Normal)
        {
            excludeDrink = currentCustomer.orderDrink;
        }

        currentCustomer = customer;
        currentCustomer.PickRandomDrink(excludeDrink);

        Debug.Log("현재 손님: " + currentCustomer.customerName);
        Debug.Log("주문 음료: " + currentCustomer.orderDrink.drinkName);

        // 특별손님이면 테마 노래로, 아니면 그날의 기본 카페 노래로 배경음악 전환
        MusicManager.instance?.OnCustomerChanged(currentCustomer);

        SfxManager.instance?.PlayCustomerEnter();

        // 대화(대사/표정/선택지)는 DialogueManager가 진행합니다.
        // 대화가 끝나면 DialogueManager가 OnDialogueFinished()를 호출해서
        // 그때부터 인내심 타이머가 시작되고 주방 이동 화살표가 나타납니다.
        if (DialogueManager.instance != null)
        {
            DialogueManager.instance.StartDialogue(currentCustomer);
        }
        else
        {
            // DialogueManager가 씬에 없을 경우를 위한 안전장치 (기존 동작 유지)
            Debug.LogWarning("DialogueManager가 없습니다. 대사 없이 바로 주문을 시작합니다.");
            OnDialogueFinished();
        }
    }

    // 정상적인 하루 진행(오늘 손님 대기열)과 무관하게, 스토리 연출용으로 특정 손님 한 명만
    // 독립적으로 응대시킬 때 사용한다(StoryChapterManager). 서빙이 완전히 끝나면
    // DayManager.OnCustomerServed() 대신 onFullyServed가 호출된다.
    public void SetStoryCustomer(CustomerSO customer, System.Action onFullyServed)
    {
        pendingStoryCustomerCallback = onFullyServed;
        SetCurrentCustomer(customer);
    }

    // DialogueManager가 손님과의 대화(주문 확정)를 끝냈을 때 호출합니다.
    // 여기서부터 인내심 타이머가 돌기 시작합니다.
    public void OnDialogueFinished()
    {
        customerAffinity = 1f;
        currentPatience = maxPatienceTime;
        isCustomerWaiting = true;
        customerGotSecondChance = false; // 새 손님이니 재도전 기회 플래그 초기화 (issue #4)
        hasShownLeavingWarning = false; // 새 손님이니 "떠날 것 같다" 경고도 다시 뜰 수 있게 초기화

        // 주문 확인(ConfirmButton) 클릭 완료를 튜토리얼에 알림
        TutorialManager.instance?.OnOrderConfirmed();
    }

    // 레거시 진입 지점: DayManager가 존재하는 경우 오늘 대기열의 다음 고객에게 문의하세요.
    // 그렇지 않으면 전체 고객 풀에서 무작위로 선택하는 것으로 돌아가세요 (빠른 테스트에 유용합니다).
    public void PickRandomCustomer()
    {
        if (DayManager.instance != null)
        {
            DayManager.instance.RequestNextCustomer();
            return;
        }

        if (customers.Count == 0)
        {
            Debug.Log("손님 데이터 없음");
            return;
        }

        SetCurrentCustomer(customers[Random.Range(0, customers.Count)]);
    }

    public void MoveToKitchen() //부엌으로 이동
    {
        // 손님이 입장해 주문이 확정되기 전(대기 상태가 아닐 때)에는 주방으로 이동할 수 없다.
        // (튜토리얼 등에서 화살표가 아직 나타나면 안 되는 시점에 눌리는 버그 방지)
        if (!isCustomerWaiting)
        {
            Debug.Log("[MoveToKitchen] 아직 대기 중인 손님이 없어 주방으로 이동할 수 없습니다.");
            return;
        }

        cam.transform.position = kitchenPos;

        //홀 관련 UI 숨김
        hallUIs.SetActive(false);

        //주방 관련 UI 보임
        kitchenUIs.SetActive(true);

        // 홀의 대사창(주문 대사)은 주방에서는 숨김 (issue #5)
        DialogueManager.instance?.OnEnterKitchen();

        TutorialManager.instance?.OnMovedToKitchen();
    }

    public void MoveToHall() //홀로 이동
    {
        //카메라 위치 변경
        cam.transform.position = hallPos;

        //주방 관련 UI 숨김
        kitchenUIs.SetActive(false);

        //홀 관련 UI 보임
        hallUIs.SetActive(true);

        // 아직 서빙 안 한 주문이 있으면 대사를 다시 보여줌 (issue #5)
        DialogueManager.instance?.OnEnterHall();

        TutorialManager.instance?.OnMovedToHall();
    }

    // -------------------------------------------------------
    // 재료 해금 (issue #4)
    // -------------------------------------------------------
    public bool IsIngredientUnlocked(IngredientType type) => unlockedIngredientTypes.Contains(type);

    public void UnlockIngredient(IngredientType type)
    {
        unlockedIngredientTypes.Add(type);
    }

    // 재료 타입 -> 아이콘 스프라이트 매핑을 만든다. 별도 아이콘 데이터베이스 없이,
    // 씬에 있는 Ingredient 오브젝트의 iconSprite(없으면 SpriteRenderer의 스프라이트)를 그대로 재사용한다.
    public Dictionary<IngredientType, Sprite> BuildIngredientIconLookup()
    {
        var lookup = new Dictionary<IngredientType, Sprite>();

        foreach (var ing in FindObjectsOfType<Ingredient>(true))
        {
            if (lookup.ContainsKey(ing.ingredientType)) continue;

            Sprite sprite = ing.iconSprite != null ? ing.iconSprite : ing.GetComponent<SpriteRenderer>()?.sprite;
            if (sprite != null) lookup[ing.ingredientType] = sprite;
        }

        return lookup;
    }

    // 레시피에 필요한 재료가 모두 지금 해금되어 있는지 (레시피북/손님 주문 선택에서 공용으로 사용)
    public bool IsRecipeMakeable(RecipeSO recipe)
    {
        if (recipe == null || recipe.ingredients == null || recipe.ingredients.Count == 0)
            return false;

        foreach (var ingredientType in recipe.ingredients)
        {
            if (!IsIngredientUnlocked(ingredientType))
                return false;
        }
        return true;
    }

    // 씬에 있는 모든 재료 오브젝트를 해금 상태에 맞춰 보이거나(활성) 숨김(비활성) 처리.
    // DayManager.ApplyDayUnlocks가 그날의 해금 목록을 반영한 뒤 호출한다.
    public void RefreshIngredientLocks()
    {
        // 용기(과일바구니/시럽병 등)에 묶여 호버로만 보여지는 재료들은 해금되어도
        // 항상 화면에 뜨면 안 되므로, 아래 일괄 처리 대상에서 제외한다 (issue #6)
        var hoverContainers = FindObjectsOfType<IngredientHoverReveal>(true);
        var groupedTargets = new HashSet<GameObject>();
        foreach (var container in hoverContainers)
        {
            container.CollectTargets(groupedTargets);
        }

        var allIngredients = FindObjectsOfType<Ingredient>(true);
        foreach (var ing in allIngredients)
        {
            // ingredientType이 설정 안 된 채(기본값 0 등) 잘못 붙어있는 컴포넌트는 건드리지 않는다.
            // (예: 컨테이너 오브젝트에 실수로 Ingredient가 붙어서 그 안의 진짜 재료까지
            //  같이 숨겨지는 사고 방지 - issue #5)
            if (!System.Enum.IsDefined(typeof(IngredientType), ing.ingredientType))
            {
                Debug.LogWarning($"[Ingredient] '{ing.gameObject.name}'의 ingredientType이 설정되지 않았습니다. " +
                                  "해금 처리에서 제외합니다.", ing.gameObject);
                continue;
            }

            bool isGrouped = groupedTargets.Contains(ing.gameObject);

            if (isGrouped)
                continue;

            ing.gameObject.SetActive(IsIngredientUnlocked(ing.ingredientType));
        }

        // 용기 자체는 담긴 재료가 전부 해금되어야만 화면에 나타난다
        foreach (var container in hoverContainers)
        {
            container.RefreshLockState();
        }
    }

    //주문 맞는지 체크
    public bool CheckCustomerOrder()
    {
        bool isSpecial = (currentCustomer != null &&
                          currentCustomer.customerType == CustomerType.Special);

        // 특별 손님도 특수 손님처럼 possibleDrinks 중 아무거나 내면 정답으로 인정한다.
        // 다만 특별 손님은 잘못되었거나 망친 음료를 아예 서빙할 수 없다 (기획 변경) -
        // 콘솔이 아닌 화면 메세지로 안내하고, 손님은 계속 대기 상태를 유지한다.
        bool isWrongForSpecial = isSpecial &&
            (currentDrink == null || !currentCustomer.IsAcceptedDrink(currentDrink));

        if (isWrongForSpecial)
        {
            MessageUI.instance?.Show("이 음료는 지금 손님께 드릴 수 없을 것 같아요.");

            finishDrink.sprite = null;
            finishDrinkHall.sprite = null;
            currentDrink = null;

            return false;
        }

        // 망친 음료(어떤 레시피와도 일치하지 않음) - 손님이 바로 퇴장 (issue #4)
        if (currentDrink == null)
        {
            Debug.Log("[망친 음료] 손님 바로 퇴장");

            // 실패하는 순간 호감도 게이지가 눈에 보이게 바로 0이 된다
            ForcePatienceZero();

            if (SatisfactionManager.instance != null)
                SatisfactionManager.instance.ReportBrokenDrink();

            SfxManager.instance?.PlayOrderFail();

            finishDrink.sprite = null;
            finishDrinkHall.sprite = null;

            isCustomerWaiting = false;

            DialogueLine leaveLine = currentCustomer != null ? currentCustomer.wrongDrinkLine : null;
            if (DialogueManager.instance != null)
                DialogueManager.instance.ShowResultLine(leaveLine?.text, leaveLine?.expression, ResetCustomerPatience);
            else
                ResetCustomerPatience();

            return false;
        }

        // 특별 손님/특수 손님은 콕 집은 메뉴가 없고 possibleDrinks 중 아무거나 내면 정답으로 인정한다
        bool isCorrect = (currentCustomer.customerType == CustomerType.Preference ||
                           currentCustomer.customerType == CustomerType.Special)
            ? currentCustomer.IsAcceptedDrink(currentDrink)
            : (currentDrink == currentCustomer.orderDrink);

        // 성공/실패와 상관없이 손님은 어쨌든 음료를 받아가므로 컵은 항상 비운다
        finishDrink.sprite = null;
        finishDrinkHall.sprite = null;
        currentDrink = null;

        if (isCorrect)
        {
            // 성공 - 퇴장
            isCustomerWaiting = false;

            DialogueLine resultLine = currentCustomer.successLine;

            if (SatisfactionManager.instance != null)
                SatisfactionManager.instance.ReportCorrectDrink(isSpecial, customerAffinity);

            SfxManager.instance?.PlayOrderSuccess();

            TutorialManager.instance?.OnDrinkServed();

            if (DialogueManager.instance != null)
                DialogueManager.instance.ShowResultLine(resultLine?.text, resultLine?.expression, OnSuccessDialogueDismissed);
            else
                OnSuccessDialogueDismissed();

            return true;
        }
        else
        {
            // 잘못된 메뉴를 주면 호감도(인내심)도 추가로 깎인다
            currentPatience -= Random.Range(wrongDrinkPatiencePenaltyMin, wrongDrinkPatiencePenaltyMax) * maxPatienceTime;
            currentPatience = Mathf.Max(currentPatience, 0f);

            // 오답(다른 유효한 레시피) - 처음 틀렸을 때는 한 번 더 기회를 준다 (issue #4)
            if (!customerGotSecondChance)
            {
                customerGotSecondChance = true;

                Debug.Log("[오답] 첫 실수 - 재도전 기회 부여");

                if (DialogueManager.instance != null)
                    DialogueManager.instance.ShowRetryLine(currentCustomer.failLine?.text, currentCustomer.failLine?.expression);

                // 아직 손님이 대기 중이므로 인내심 타이머는 계속 진행되고,
                // 점수도 이 시점에는 반영하지 않는다(최종 결과에서만 반영).
                return false;
            }
            else
            {
                // 두 번째도 틀림 - 이제 정말 퇴장
                Debug.Log("[오답] 두 번째도 실패 - 손님 퇴장");

                isCustomerWaiting = false;

                // 실패하는 순간 호감도 게이지가 눈에 보이게 바로 0이 된다
                ForcePatienceZero();

                if (SatisfactionManager.instance != null)
                    SatisfactionManager.instance.ReportWrongDrink();

                SfxManager.instance?.PlayOrderFail();

                if (DialogueManager.instance != null)
                    DialogueManager.instance.ShowResultLine(currentCustomer.wrongDrinkLine?.text, currentCustomer.wrongDrinkLine?.expression, ResetCustomerPatience);
                else
                    ResetCustomerPatience();

                return false;
            }
        }
    }

    // 성공 대사("감사합니다" 등)를 플레이어가 확인 버튼으로 닫은 직후 호출됩니다.
    // 3년차 특정 특별손님이면 여기서 엔딩 이미지를 보여주고, 이미지를 닫은 뒤에야
    // 다음 손님으로 진행합니다(주문 -> 성공 -> 감사인사 -> 엔딩 이미지 순서).
    void OnSuccessDialogueDismissed()
    {
        if (EndingImageManager.instance != null &&
            EndingImageManager.instance.TryShow(currentCustomer, ResetCustomerPatience))
        {
            return;
        }

        ResetCustomerPatience();
    }

    // 주문 실패로 손님이 퇴장할 때 호감도 게이지를 눈에 보이게 즉시 0으로 만든다.
    // (타임아웃 실패는 Update()에서 시간이 다 되면서 자연스럽게 0에 도달하므로 따로 호출할 필요 없음)
    void ForcePatienceZero()
    {
        customerAffinity = 0f;
        currentPatience = 0f;
        if (patienceSlider != null) patienceSlider.value = 0f;
    }

    void ResetCustomerPatience()
    {
        isCustomerWaiting = false;

        customerAffinity = 1f;
        currentPatience = maxPatienceTime;

        patienceSlider.value = 1f;

        // 응대가 끝났으니 홀에 남아있던 주문 대사창도 정리
        DialogueManager.instance?.ClearPendingOrder();

        // 스토리 연출용으로 등록된 손님이었다면 일반 하루 진행 로직 대신 그 콜백만 호출한다
        if (pendingStoryCustomerCallback != null)
        {
            var callback = pendingStoryCustomerCallback;
            pendingStoryCustomerCallback = null;
            callback.Invoke();
            return;
        }

        // 이 고객이 서비스를 받았음을 DayManager에 알립니다(성공 여부)
        if (DayManager.instance != null)
            DayManager.instance.OnCustomerServed();
    }
}
