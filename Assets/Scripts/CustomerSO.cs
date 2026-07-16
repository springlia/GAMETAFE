using UnityEngine;

public enum CustomerType
{
    Normal,     // 일반 손님
    Special,    // 특별 손님 (고민 대화 + 게이지)
    Preference  // 특수 손님 (특정 메뉴를 콕 집어 주문하지 않고, possibleDrinks 중 아무거나 내면 정답으로 인정)
}

// -------------------------------------------------------
// 대사 한 줄 + 그 대사에서 보여줄 표정.
// 주문 대사, 성공/실패/오답 대사 등 대사가 필요한 모든 곳에서 공용으로 사용한다.
// -------------------------------------------------------
[System.Serializable]
public class DialogueLine
{
    [TextArea(2, 4)]
    [Tooltip("대사. {drink} 자리에 주문 음료 이름이 들어갑니다")]
    public string text;

    [Tooltip("이 대사에서 보여줄 손님 표정 스프라이트. 비워두면 기본 customerSprite 유지")]
    public Sprite expression;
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
    [Tooltip("기획서의 A (선택지는 하나만 사용)")]
    public string choiceA;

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
    public DialogueLine[] orderLines;

    [Header("특별 손님용 - 전체 대화 스크립트 (Q1,A1/A2,Q2... 순서대로 등록)")]
    [Tooltip("Normal 타입이거나 비워두면 orderLines를 사용한 단순 주문으로 처리됩니다")]
    public DialogueStep[] script;

    public DialogueLine successLine;

    [Header("재도전 기회를 줄 때(첫 실수, 손님은 계속 대기) 대사 - 비워두면 기본 대사 사용")]
    public DialogueLine failLine;

    [Header("잘못되었거나 망친 음료로 손님이 정말 퇴장할 때 대사")]
    public DialogueLine wrongDrinkLine;

    [Header("호감도가 0이 되어(시간 초과) 손님이 퇴장할 때 대사")]
    public DialogueLine timeoutLine;

    // excludeDrink: 직전 손님이 시킨 메뉴(연속으로 같은 메뉴가 나오지 않도록 함). 후보가
    // 이거 하나뿐이면 어쩔 수 없이 그대로 둔다(주문 자체를 못 만들게 할 수는 없으므로).
    public void PickRandomDrink(RecipeSO excludeDrink = null)
    {
        if (possibleDrinks == null || possibleDrinks.Length == 0)
        {
            orderDrink = null;
            return;
        }

        // "해금된 레시피 목록(recipes)"은 처음부터 전체 레시피가 등록되어 있어 기준이 될 수 없다.
        // 대신 그 레시피에 필요한 재료가 전부 지금 해금(=제작 가능)되어 있는지로 판단한다. (issue #1)
        var makeableCandidates = new System.Collections.Generic.List<RecipeSO>();

        if (GameManager.instance != null)
        {
            foreach (var drink in possibleDrinks)
            {
                if (drink != null && GameManager.instance.IsRecipeMakeable(drink))
                    makeableCandidates.Add(drink);
            }
        }

        if (excludeDrink != null && makeableCandidates.Count > 1)
            makeableCandidates.RemoveAll(d => d == excludeDrink);

        if (makeableCandidates.Count > 0)
        {
            orderDrink = makeableCandidates[Random.Range(0, makeableCandidates.Count)];
        }
        else
        {
            // 안전장치: 제작 가능한 후보가 하나도 없다면(설계상 있으면 안 되지만) 기존처럼 전체에서 뽑되 경고를 남긴다.
            Debug.LogWarning($"[{customerName}] possibleDrinks 중 지금 제작 가능한 레시피가 없습니다. " +
                              "DayDataSO의 unlockedIngredients 구성을 확인해주세요.");
            orderDrink = possibleDrinks[Random.Range(0, possibleDrinks.Length)];
        }
    }

    // 주문 대사를 무작위로 하나 골라 대사 텍스트와 그 대사의 표정 스프라이트를 함께 반환한다.
    public (string text, Sprite expression) PickRandomDialogueLine()
    {
        if (orderLines == null || orderLines.Length == 0)
            return ("", null);

        DialogueLine line = orderLines[Random.Range(0, orderLines.Length)];
        string text = line.text ?? "";

        // 특수 손님은 콕 집은 음료가 없어 orderDrink가 비어있을 수 있으므로,
        // {drink} 치환은 orderDrink가 있을 때만 시도한다
        if (orderDrink != null)
            text = text.Replace("{drink}", orderDrink.drinkName);

        return (text, line.expression);
    }

    // 특수 손님(Preference) 전용 - 낸 음료가 정답 목록(possibleDrinks) 중 하나인지 확인
    public bool IsAcceptedDrink(RecipeSO drink)
    {
        if (drink == null || possibleDrinks == null) return false;

        foreach (var candidate in possibleDrinks)
        {
            if (candidate == drink) return true;
        }
        return false;
    }
}