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
        }
    }

    public void AddIngredient(IngredientType type, Sprite sprite)
    {
        
        if (selectedIngredients.Count >= 4)
        {
            Debug.Log("더 넣으면 코드맛되고말거야");
            return;
        }
        ingredientses[selectedIngredients.Count].sprite = sprite;

        selectedIngredients.Add(type);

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

                return recipe;
            }
        }

        finishDrink.sprite = trashDrink;
        finishDrinkHall.sprite = trashDrink;
        ResetIngredients();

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

    public void PickRandomCustomer()
    {
        if (customers.Count == 0)
        {
            Debug.Log("손님 데이터 없음");
            return;
        }

        currentCustomer = customers[Random.Range(0, customers.Count)];
        currentCustomer.PickRandomDrink();

        Debug.Log("현재 손님: " + currentCustomer.customerName);
        Debug.Log("주문 음료: " + currentCustomer.orderDrink.drinkName);
        Debug.Log("주문 대사: " + currentCustomer.GetRandomOrderLine());

        // UI 연결
        // customerImage.sprite = currentCustomer.customerSprite;
        // dialogueText.text = currentCustomer.GetRandomOrderLine();

        customerAffinity = 1f;

        currentPatience = maxPatienceTime;

        isCustomerWaiting = true;
    }

    public void MoveToKitchen() //부엌으로 이동
    {
        cam.transform.position = kitchenPos;

        //홀 관련 UI 숨김
        hallUIs.SetActive(false);

        //주방 관련 UI 보임
        kitchenUIs.SetActive(true);
    }

    public void MoveToHall() //홀로 이동
    {
        //카메라 위치 변경
        cam.transform.position = hallPos;

        //주방 관련 UI 숨김
        kitchenUIs.SetActive(false);

        //홀 관련 UI 보임
        hallUIs.SetActive(true);
    }

    //주문 맞는지 체크
    public bool CheckCustomerOrder()
    {

        if (currentDrink == null)
        {
            Debug.Log("음료 제작 실패");
            return false;
        }

        if (currentDrink == currentCustomer.orderDrink)
        {
            // 성공
            Debug.Log(currentCustomer.successLine);

            finishDrink.sprite = null;
            finishDrinkHall.sprite = null;

            currentDrink = null;

            ResetCustomerPatience();

            return true;
        }
        else
        {
            //틀림
            Debug.Log(currentCustomer.wrongDrinkLine);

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
    }
}
