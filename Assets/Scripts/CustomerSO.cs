using UnityEngine;

public enum CustomerType
{
    Normal,     // 일반 손님
    Special     // 특별 손님 (고민 대화 + 게이지)
}

// -------------------------------------------------------
// 대화 한 스텝 (기획서의 Q / A1,A2 한 묶음에 해당)
// 예: "Q1: 어.." + 표정 스프라이트 + (선택지가 있다면) A1/A2
// -------------------------------------------------------
[System.Serializable]
public class DialogueStep
{
    [TextArea(2, 5)]
    [Tooltip("손님이 하는 대사 (기획서의 Q줄)")]
    public string customerLine;

    [Tooltip("이 대사에서 보여줄 손님 표정/포즈 스프라이트. 비워두면 기본 customerSprite 유지")]
    public Sprite customerExpression;

    [Header("플레이어 선택지 (선택지가 없으면 비워두고 '다음' 버튼으로 진행)")]
    [Tooltip("기획서의 A1")]
    public string choiceA;
    [Tooltip("기획서의 A2 (없으면 선택지 1개짜리 '다음'으로 취급)")]
    public string choiceB;

    [Header("이 스텝이 마지막(메뉴 주문) 스텝이면 체크")]
    [Tooltip("체크하면 대화 종료 후 바로 커피 제작 공간으로 넘어갈 수 있게 화살표가 나타남")]
    public bool endsWithOrder;
}

[CreateAssetMenu(fileName = "New Customer", menuName = "Cafe/Customer")]
public class CustomerSO : ScriptableObject
{
    public string customerName;
    public Sprite customerSprite; // 기본(중립) 표정 스프라이트

    public CustomerType customerType = CustomerType.Normal;

    public RecipeSO orderDrink;
    public RecipeSO[] possibleDrinks;

    [Range(0, 100)]
    public int satisfaction;

    [Header("일반 손님용 - 단순 주문 대사 (특별 손님은 아래 script 사용)")]
    [TextArea]
    public string[] orderLines;

    [Header("특별 손님용 - 전체 대화 스크립트 (Q1,A1/A2,Q2... 순서대로 등록)")]
    [Tooltip("Normal 타입이거나 비워두면 orderLines를 사용한 단순 주문으로 처리됩니다")]
    public DialogueStep[] script;

    [TextArea]
    public string successLine;

    [TextArea]
    public string failLine;

    [TextArea]
    public string wrongDrinkLine;

    public void PickRandomDrink()
    {
        if (possibleDrinks == null || possibleDrinks.Length == 0)
        {
            orderDrink = null;
            return;
        }

        orderDrink = possibleDrinks[Random.Range(0, possibleDrinks.Length)];
    }

    public string GetRandomOrderLine()
    {
        if (orderLines == null || orderLines.Length == 0)
            return "";

        string line = orderLines[Random.Range(0, orderLines.Length)];

        return line.Replace("{drink}", orderDrink.drinkName);
    }
}