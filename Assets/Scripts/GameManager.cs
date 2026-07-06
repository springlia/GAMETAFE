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
    }

    private void Update()
    {
        if (!isCustomerWaiting)
            return;

        currentPatience -= Time.deltaTime;

        customerAffinity = currentPatience / maxPatienceTime;

        customerAffinity = Mathf.Clamp01(customerAffinity);

        patienceSlider.value = customerAffinity;
        // 디버그 확인용
        // Debug.Log(customerAffinity);

        if (customerAffinity <= 0)
        {
            Debug.Log("시간 아웃");

            // Report time-over penalty and end this customer's turn
            if (SatisfactionManager.instance != null)
                SatisfactionManager.instance.ReportTimeOver();

            ResetCustomerPatience();
        }
    }

    public void AddIngredient(IngredientType type, Sprite sprite)
    {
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
            Debug.Log("더 넣으면 코드맛되고말거야");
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

        currentCustomer = customer;
        currentCustomer.PickRandomDrink();

        Debug.Log("현재 손님: " + currentCustomer.customerName);
        Debug.Log("주문 음료: " + currentCustomer.orderDrink.drinkName);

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

    // DialogueManager가 손님과의 대화(주문 확정)를 끝냈을 때 호출합니다.
    // 여기서부터 인내심 타이머가 돌기 시작합니다.
    public void OnDialogueFinished()
    {
        customerAffinity = 1f;
        currentPatience = maxPatienceTime;
        isCustomerWaiting = true;

        // 첫 번째 고객이 나타났음을 알리는 튜토리얼
        if (TutorialManager.instance != null &&
            (TutorialManager.instance.currentStep == TutorialStep.Hall_OpenSign ||
             TutorialManager.instance.currentStep == TutorialStep.Hall_CustomerArrived))
        {
            TutorialManager.instance.OnFirstCustomerSet();
        }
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
        cam.transform.position = kitchenPos;

        //홀 관련 UI 숨김
        hallUIs.SetActive(false);

        //주방 관련 UI 보임
        kitchenUIs.SetActive(true);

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

        TutorialManager.instance?.OnMovedToHall();
    }

    //주문 맞는지 체크
    public bool CheckCustomerOrder()
    {

        if (currentDrink == null)
        {
            Debug.Log("음료 제작 실패");
            return false;
        }

        bool isSpecial = (currentCustomer != null &&
                          currentCustomer.customerType == CustomerType.Special);

        if (currentDrink == currentCustomer.orderDrink)
        {
            // 성공
            Debug.Log(currentCustomer.successLine);

            // 만족도 관리자에게 올바른 음료 보고하기
            if (SatisfactionManager.instance != null)
                SatisfactionManager.instance.ReportCorrectDrink(isSpecial, customerAffinity);

            finishDrink.sprite = null;
            finishDrinkHall.sprite = null;

            currentDrink = null;

            TutorialManager.instance?.OnDrinkServed();

            ResetCustomerPatience();

            return true;
        }
        else
        {
            //틀림
            Debug.Log(currentCustomer.wrongDrinkLine);

            // 만족도 관리자에게 잘못된 음료 신고하기
            if (SatisfactionManager.instance != null)
                SatisfactionManager.instance.ReportWrongDrink();

            ResetCustomerPatience();

            return false;
        }
    }

    void ResetCustomerPatience()
    {
        isCustomerWaiting = false;

        customerAffinity = 1f;
        currentPatience = maxPatienceTime;

        patienceSlider.value = 1f;

        // 이 고객이 서비스를 받았음을 DayManager에 알립니다(성공 여부)
        if (DayManager.instance != null)
            DayManager.instance.OnCustomerServed();
    }
}
