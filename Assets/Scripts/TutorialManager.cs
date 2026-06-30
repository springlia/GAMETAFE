using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// -------------------------------------------------------
// 튜토리얼 단계 (기획서 흐름 그대로)
// -------------------------------------------------------
public enum TutorialStep
{
    Inactive = -1,          // 튜토리얼 비활성 (이미 클리어한 경우)

    // 홀 파트
    Hall_OpenSign,          // 0: 팻말을 클릭하면 영업 시작
    Hall_CustomerArrived,   // 1: 첫 손님 등장 — 대사 출력, 화살표 표시
    Hall_GoToKitchen,       // 2: 화살표 클릭해서 주방으로 이동

    // 주방 파트 1 — 샷
    Kitchen_Intro,          // 3: "아이스 아메리카노를 주문받았습니다"
    Kitchen_ClickMachine,   // 4: 커피머신 클릭해서 샷 획득
    Kitchen_ShotAdded,      // 5: 샷 획득 확인 → 에스프레소 해금 알림
    Kitchen_DiscardEspresso,// 6: "손님 주문은 아이스 아메리카노, 개수대에 버리세요"

    // 주방 파트 2 — 물
    Kitchen_ClickFridge,    // 7: 냉장고에서 물 추가
    Kitchen_WaterAdded,     // 8: 물 획득 확인

    // 주방 파트 3 — 얼음
    Kitchen_ClickFreezer,   // 9: 냉동고에서 얼음 추가
    Kitchen_IceAdded,       // 10: 얼음 획득 확인

    // 주방 파트 4 — 제조
    Kitchen_Presscraft,     // 11: 제조 버튼 누르세요
    Kitchen_DrinkReady,     // 12: 아이스 아메리카노 완성 → 카운터로 이동

    // 홀 파트 2 — 전달
    Hall_ServeDrink,        // 13: 음료 아이콘 클릭해서 손님에게 전달
    Hall_SatisfactionInfo,  // 14: 만족도 설명
    Hall_End,               // 15: 튜토리얼 종료
}

public class TutorialManager : MonoBehaviour
{
    public static TutorialManager instance;

    // -------------------------------------------------------
    // 인스펙터 연결
    // -------------------------------------------------------
    [Header("튜토리얼 활성 여부")]
    [Tooltip("이미 튜토리얼을 완료했다면 false로 설정하거나, PlayerPrefs로 자동 처리됨")]
    public bool forceSkip = false;

    [Header("튜토리얼 말풍선 UI")]
    [SerializeField] GameObject   tutorialBubble;   // 설명 말풍선 패널
    [SerializeField] Text         bubbleText;        // 말풍선 텍스트
    [SerializeField] Button       bubbleContinueBtn; // "확인 / 다음" 버튼

    [Header("잠금 오버레이 (클릭 차단용 반투명 패널)")]
    [SerializeField] GameObject   lockOverlay;

    [Header("씬 오브젝트 참조")]
    [SerializeField] GameObject   signObject;        // 팻말 (OnClickSign)
    [SerializeField] GameObject   goKitchenArrow;    // 주방 이동 화살표 (GoKitchen)
    [SerializeField] GameObject   goHallArrow;       // 홀 이동 화살표 (GoHall)
    [SerializeField] GameObject   trashObject;       // 개수대 (Trash)
    [SerializeField] GameObject   craftButton;       // 제조 버튼
    [SerializeField] GameObject   drinkIconHall;     // 홀의 음료 아이콘 (Drink)
    [SerializeField] GameObject   recipebookIcon;    // 레시피북 아이콘

    // -------------------------------------------------------
    // 런타임 상태
    // -------------------------------------------------------
    public TutorialStep currentStep { get; private set; } = TutorialStep.Inactive;

    const string KEY_TUTORIAL_DONE = "TutorialDone";

    // -------------------------------------------------------
    // 단계별 말풍선 텍스트
    // -------------------------------------------------------
    static readonly Dictionary<TutorialStep, string> stepTexts = new Dictionary<TutorialStep, string>
    {
        { TutorialStep.Hall_OpenSign,
            "카페..? 내가 카페를 운영하는 건가..?\n팻말을 클릭하면 OPEN 표시가 바깥으로 향하면서 영업이 시작됩니다." },

        { TutorialStep.Hall_CustomerArrived,
            "(헉, 손님이다! 아이스 아메리카노..?)\n주문이 들어왔습니다. 오른쪽 화살표를 클릭하면 주방으로 이동합니다." },

        { TutorialStep.Kitchen_Intro,
            "아이스 아메리카노를 주문 받았습니다.\n주문한 메뉴가 기억나지 않는다면 언제든지 카운터로 돌아가서 확인할 수 있습니다." },

        { TutorialStep.Kitchen_ClickMachine,
            "재료를 찾아 클릭하면 음료를 제조할 수 있습니다.\n먼저 커피 머신을 클릭해서 샷을 얻어주도록 합니다." },

        { TutorialStep.Kitchen_ShotAdded,
            "에스프레소를 해금했습니다!\n해금된 레시피는 우측 상단 레시피북에서 확인할 수 있습니다." },

        { TutorialStep.Kitchen_DiscardEspresso,
            "하지만 손님이 주문한 메뉴는 아이스 아메리카노이니 개수대에 버리고 다시 제작하도록 합니다.\n음료를 개수대에 드래그하면 버릴 수 있습니다." },

        { TutorialStep.Kitchen_ClickFridge,
            "이제 냉장고에서 물을 찾아줍니다." },

        { TutorialStep.Kitchen_ClickFreezer,
            "손님이 주문한 메뉴는 아이스 아메리카노이므로 냉동고에서 얼음을 찾아 추가해주도록 합니다." },

        { TutorialStep.Kitchen_Presscraft,
            "아이스 아메리카노의 재료를 모두 찾았습니다.\n제조 버튼을 눌러 아이스 아메리카노를 제작해주세요." },

        { TutorialStep.Kitchen_DrinkReady,
            "아이스 아메리카노가 준비되었습니다.\n이제 카운터로 돌아가 완성된 음료를 내갑니다." },

        { TutorialStep.Hall_SatisfactionInfo,
            "손님이 음료에 만족하면 만족도 게이지가 상승합니다.\n잘못된 음료를 내면 만족도 게이지가 하락합니다.\n만족도 게이지는 매일 초기화되며, 일정 수치 이하로 내려가면 게임 오버가 되니 주의해 주세요." },
    };

    // -------------------------------------------------------
    // Awake / Start
    // -------------------------------------------------------
    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        if (forceSkip || PlayerPrefs.GetInt(KEY_TUTORIAL_DONE, 0) == 1)
        {
            currentStep = TutorialStep.Inactive;
            HideBubble();
            return;
        }

        StartTutorial();
    }

    // -------------------------------------------------------
    // 외부 진입점 — 각 시스템이 "이 행동이 일어났다"고 알려줌
    // -------------------------------------------------------

    // 팻말 클릭 시 (GameManager 또는 DayManager에서 호출)
    public void OnSignClicked()
    {
        if (currentStep == TutorialStep.Hall_OpenSign)
            AdvanceTo(TutorialStep.Hall_CustomerArrived);
    }

    // 첫 손님 세팅 완료 시 (GameManager.SetCurrentCustomer에서 호출)
    public void OnFirstCustomerSet()
    {
        if (currentStep == TutorialStep.Hall_CustomerArrived)
        {
            ShowBubble(TutorialStep.Hall_CustomerArrived, onConfirm: () =>
            {
                // 화살표 활성화, 다른 클릭 잠금
                SetGoKitchenArrowActive(true);
                HideBubble();
                currentStep = TutorialStep.Hall_GoToKitchen;
            });
        }
    }

    // 주방으로 이동 시 (GameManager.MoveToKitchen에서 호출)
    public void OnMovedToKitchen()
    {
        if (currentStep == TutorialStep.Hall_GoToKitchen)
            AdvanceTo(TutorialStep.Kitchen_Intro);
    }

    // 재료 추가 시 (Ingredient.OnMouseDown → GameManager.AddIngredient 이후 호출)
    public void OnIngredientAdded(IngredientType type, int totalSelected)
    {
        switch (currentStep)
        {
            case TutorialStep.Kitchen_ClickMachine:
                if (type == IngredientType.Shot)
                    AdvanceTo(TutorialStep.Kitchen_ShotAdded);
                break;

            case TutorialStep.Kitchen_ClickFridge:
                if (type == IngredientType.Water)
                    AdvanceTo(TutorialStep.Kitchen_WaterAdded);
                break;

            case TutorialStep.Kitchen_ClickFreezer:
                if (type == IngredientType.Ice)
                    AdvanceTo(TutorialStep.Kitchen_IceAdded);
                break;
        }
    }

    // 제조 버튼 눌렸을 때 (GameManager.CheckRecipe 이후)
    public void OnDrinkCrafted(RecipeSO result)
    {
        if (currentStep == TutorialStep.Kitchen_ShotAdded ||
            currentStep == TutorialStep.Kitchen_DiscardEspresso)
        {
            // 에스프레소가 만들어진 경우 → 버리라는 안내
            if (result != null && result.drinkName.Contains("에스프레소"))
            {
                AdvanceTo(TutorialStep.Kitchen_ShotAdded);
            }
        }

        if (currentStep == TutorialStep.Kitchen_Presscraft)
        {
            // 아이스 아메리카노 완성
            AdvanceTo(TutorialStep.Kitchen_DrinkReady);
        }
    }

    // 음료 버렸을 때 (Trash 클릭 또는 드래그 시)
    public void OnDrinkTrashed()
    {
        if (currentStep == TutorialStep.Kitchen_DiscardEspresso)
        {
            // 버렸으니 물 추가 단계로
            AdvanceTo(TutorialStep.Kitchen_ClickFridge);
        }
    }

    // 홀로 이동했을 때 (GameManager.MoveToHall에서 호출)
    public void OnMovedToHall()
    {
        if (currentStep == TutorialStep.Kitchen_DrinkReady)
        {
            currentStep = TutorialStep.Hall_ServeDrink;
            // 음료 아이콘 하이라이트 — 특별한 UI 처리 없이 Drink 오브젝트가 활성화되어 있으면 됨
            HideBubble();
        }
    }

    // 손님에게 음료 전달 완료 시 (GameManager.CheckCustomerOrder 성공 후 호출)
    public void OnDrinkServed()
    {
        if (currentStep == TutorialStep.Hall_ServeDrink)
            AdvanceTo(TutorialStep.Hall_SatisfactionInfo);
    }

    // -------------------------------------------------------
    // 단계 진행 핵심 로직
    // -------------------------------------------------------
    void StartTutorial()
    {
        currentStep = TutorialStep.Hall_OpenSign;
        ShowBubble(TutorialStep.Hall_OpenSign, onConfirm: () =>
        {
            HideBubble();
            // 팻말 외 클릭 잠금은 하지 않음 — 팻말 OnClickSign이 OnSignClicked를 호출하게 연결
        });
    }

    void AdvanceTo(TutorialStep next)
    {
        currentStep = next;

        switch (next)
        {
            case TutorialStep.Hall_CustomerArrived:
                // OnFirstCustomerSet에서 말풍선 처리
                break;

            case TutorialStep.Kitchen_Intro:
                ShowBubble(next, onConfirm: () =>
                {
                    HideBubble();
                    AdvanceTo(TutorialStep.Kitchen_ClickMachine);
                });
                break;

            case TutorialStep.Kitchen_ClickMachine:
                ShowBubble(next, onConfirm: () => HideBubble());
                // 커피머신 외 클릭은 자연스럽게 막히지 않지만, 재료 추가 시 샷이 아니면 무시
                break;

            case TutorialStep.Kitchen_ShotAdded:
                // 레시피북 아이콘 등장
                if (recipebookIcon != null) recipebookIcon.SetActive(true);
                ShowBubble(next, onConfirm: () =>
                {
                    HideBubble();
                    AdvanceTo(TutorialStep.Kitchen_DiscardEspresso);
                });
                break;

            case TutorialStep.Kitchen_DiscardEspresso:
                ShowBubble(next, onConfirm: () =>
                {
                    HideBubble();
                    // 개수대 하이라이트
                    if (trashObject != null) trashObject.SetActive(true);
                    // 제조 버튼 비활성화
                    SetCraftButtonInteractable(false);
                });
                break;

            case TutorialStep.Kitchen_ClickFridge:
                ShowBubble(next, onConfirm: () => HideBubble());
                SetCraftButtonInteractable(false);
                break;

            case TutorialStep.Kitchen_WaterAdded:
                AdvanceTo(TutorialStep.Kitchen_ClickFreezer);
                break;

            case TutorialStep.Kitchen_ClickFreezer:
                ShowBubble(next, onConfirm: () => HideBubble());
                SetCraftButtonInteractable(false);
                break;

            case TutorialStep.Kitchen_IceAdded:
                AdvanceTo(TutorialStep.Kitchen_Presscraft);
                break;

            case TutorialStep.Kitchen_Presscraft:
                ShowBubble(next, onConfirm: () =>
                {
                    HideBubble();
                    SetCraftButtonInteractable(true);
                });
                break;

            case TutorialStep.Kitchen_DrinkReady:
                ShowBubble(next, onConfirm: () =>
                {
                    HideBubble();
                    // 홀 이동 화살표 활성화
                    SetGoHallArrowActive(true);
                });
                break;

            case TutorialStep.Hall_ServeDrink:
                // OnMovedToHall에서 처리
                break;

            case TutorialStep.Hall_SatisfactionInfo:
                ShowBubble(next, onConfirm: () =>
                {
                    HideBubble();
                    EndTutorial();
                });
                break;
        }
    }

    // -------------------------------------------------------
    // 튜토리얼 종료
    // -------------------------------------------------------
    void EndTutorial()
    {
        currentStep = TutorialStep.Inactive;
        PlayerPrefs.SetInt(KEY_TUTORIAL_DONE, 1);
        PlayerPrefs.Save();
        Debug.Log("[Tutorial] 완료");

        // 잠겨있던 것들 모두 복원
        SetCraftButtonInteractable(true);
        SetGoKitchenArrowActive(true);
        SetGoHallArrowActive(true);
        HideBubble();
    }

    // -------------------------------------------------------
    // UI 헬퍼
    // -------------------------------------------------------
    void ShowBubble(TutorialStep step, System.Action onConfirm = null)
    {
        if (tutorialBubble == null) return;

        tutorialBubble.SetActive(true);

        if (bubbleText != null && stepTexts.TryGetValue(step, out string text))
            bubbleText.text = text;

        if (bubbleContinueBtn != null)
        {
            bubbleContinueBtn.onClick.RemoveAllListeners();
            if (onConfirm != null)
                bubbleContinueBtn.onClick.AddListener(() => onConfirm());
        }
    }

    void HideBubble()
    {
        if (tutorialBubble != null)
            tutorialBubble.SetActive(false);
    }

    void SetCraftButtonInteractable(bool interactable)
    {
        if (craftButton == null) return;
        var btn = craftButton.GetComponent<Button>();
        if (btn != null) btn.interactable = interactable;
    }

    void SetGoKitchenArrowActive(bool active)
    {
        if (goKitchenArrow != null) goKitchenArrow.SetActive(active);
    }

    void SetGoHallArrowActive(bool active)
    {
        if (goHallArrow != null) goHallArrow.SetActive(active);
    }

    // -------------------------------------------------------
    // 외부에서 현재 단계 확인용 (다른 시스템이 행동 허용 여부 체크)
    // -------------------------------------------------------
    public bool IsTutorialActive => currentStep != TutorialStep.Inactive;

    // 특정 재료 추가가 지금 튜토리얼에서 허용되는지
    public bool IsIngredientAllowed(IngredientType type)
    {
        if (!IsTutorialActive) return true;

        switch (currentStep)
        {
            case TutorialStep.Kitchen_ClickMachine:   return type == IngredientType.Shot;
            case TutorialStep.Kitchen_ClickFridge:    return type == IngredientType.Water;
            case TutorialStep.Kitchen_ClickFreezer:   return type == IngredientType.Ice;
            default: return false; // 그 외 단계에선 재료 추가 잠금
        }
    }
}
