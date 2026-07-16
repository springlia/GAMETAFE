using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// -------------------------------------------------------
// 1일차 튜토리얼 (기획서 12단계 그대로)
//
// 각 단계는 "무엇을 스포트라이트할지"와 "무엇이 다음 단계로 넘기는지"로 정의된다.
// 다음 단계로의 전환은 대부분 이미 게임 곳곳에 있는 TutorialManager.instance?.OnXxx()
// 훅을 그대로 재사용하고, 없는 지점(주문 확인 버튼 표시, 레시피북 열고닫기, 냉장고 문
// 열림)에만 새 훅을 추가했다.
//
// 안내는 서이/바람 두 캐릭터의 대사로 이루어지며, 시간이 지나면 자동으로 사라지는 게
// 아니라 말풍선을 클릭해야 다음 줄로 넘어간다(MessageUI.ShowUntilAdvance).
//
// 대사를 보여주는 동안에는(PlayLinesRoutine) 화면 전체를 어둡게 덮어(TutorialSpotlight.CoverAll)
// 아무 오브젝트도 클릭할 수 없게 막고, 대사가 전부 끝난 뒤에야 실제로 눌러야 할 대상을
// 밝혀서(Highlight) 그 오브젝트만 클릭 가능하게 한다. 대사를 다 보기도 전에 대상이
// 먼저 밝아져서 실수로 눌려버리는 문제를 막기 위함이다.
// -------------------------------------------------------
public enum TutorialStep
{
    Inactive = -1,

    Day1_OpenSign,          // 1: 팻말을 눌러 오픈
    Day1_WaitOrder,         // (내부) 첫 손님 주문 대사 표시 대기
    Day1_ConfirmOrder,      // 3: 확인 버튼을 눌러 주문 접수
    Day1_GoKitchen,         // 4: 주방으로 이동
    Day1_OpenRecipeBook,    // 5: 레시피북 열기
    Day1_ViewRecipeDetail,  // (추가) 메뉴 이미지를 눌러 레시피 확인
    Day1_CloseRecipeBook,   // 6: 레시피북 닫기
    Day1_ClickShot,         // 7: 샷 획득
    Day1_OpenFridge,        // 8: 냉장고에서 재료 꺼내기 안내
    Day1_TakeIceWater,      // 9: 얼음/물 획득
    Day1_MakeDrink,         // 10: 제작 버튼
    Day1_PostCraft,         // (추가) 제작 완료 후 대사 체인(반응+개수대+만족도) 재생 중
    Day1_GoHall,            // 11: 홀로 이동
    Day1_WaitServe,         // (내부) 서빙 완료 대기
    Day1_Done,              // 12: 완료
}

public class TutorialManager : MonoBehaviour
{
    public static TutorialManager instance;

    [Header("1일차 강제 배정 손님 (무조건 아이스 아메리카노 주문)")]
    public CustomerSO tutorialFirstCustomer;

    [Header("레시피북에서 확인해야 하는 레시피")]
    [SerializeField] RecipeSO iceAmericanoRecipe;

    [Header("스포트라이트 대상 오브젝트")]
    [SerializeField] GameObject signObject;
    [SerializeField] GameObject confirmButtonObject;
    [SerializeField] GameObject goKitchenArrow;
    [SerializeField] GameObject recipeBookButton;
    [SerializeField] GameObject recipeBookContentObject;
    [SerializeField] GameObject shotObject;
    [SerializeField] GameObject fridgeDoorObject;
    [SerializeField] GameObject freezerDoorObject;
    [SerializeField] GameObject iceObject;
    [SerializeField] GameObject waterObject;
    [SerializeField] GameObject makingBtnObject;
    [SerializeField] GameObject trashBinObject;
    [SerializeField] GameObject patienceHeartObject;
    [SerializeField] GameObject goHallArrow;
    [SerializeField] GameObject drinkIconHall;

    public TutorialStep currentStep { get; private set; } = TutorialStep.Inactive;

    private bool iceAdded;
    private bool waterAdded;
    private bool isTrashBinLocked;

    struct TutorialLine
    {
        public MessageUI.Speaker speaker;
        public string text;
        public TutorialLine(MessageUI.Speaker s, string t) { speaker = s; text = t; }
    }

    void Awake()
    {
        instance = this;
    }

    // 여기서 바로 시작하지 않는다 - 1일차에 인트로 영상이 있으면 영상이 화면을 덮고 있는 동안
    // 첫 대사가 떴다가 그냥 지나가버리는 문제가 있었다.
    // 대신 DayManager.Start()가 (인트로 영상이 있다면 영상이 끝난 뒤, 없다면 바로) TryStartTutorial()을
    // 호출해서 시작 타이밍을 맞춘다.

    // DayManager.Start()가 호출한다. 1일차가 아니면(저장된 진행 상황이 이미 1일차를 지났으면) 아무 일도 하지 않는다.
    public void TryStartTutorial()
    {
        var (savedDay, _, _) = SatisfactionManager.LoadProgress();
        bool pastDay1 = savedDay > 0;

        if (pastDay1)
        {
            currentStep = TutorialStep.Inactive;
            return;
        }

        StartTutorial();
    }

    void StartTutorial()
    {
        currentStep = TutorialStep.Day1_OpenSign;
        iceAdded = false;
        waterAdded = false;

        PlayLines(new List<TutorialLine>
        {
            new TutorialLine(MessageUI.Speaker.Seoi, "드디어 개업 첫날이네! 장사를 시작해볼까?"),
            new TutorialLine(MessageUI.Speaker.Baram, "팻말을 돌려서 가게를 오픈하자!"),
        }, () => Highlight(signObject));
    }

    // -------------------------------------------------------
    // 외부 진입점 — 각 시스템이 "이 행동이 일어났다"고 알려줌
    // -------------------------------------------------------

    // DayManager.OnClickSign에서 호출
    public void OnSignClicked()
    {
        if (currentStep != TutorialStep.Day1_OpenSign) return;

        currentStep = TutorialStep.Day1_WaitOrder;
        // 대사가 없는 대기 구간이라 화면을 막을 필요는 없다 - 손님 주문 대사가
        // 이어서 뜨는 걸 그대로 볼 수 있어야 한다.
        TutorialSpotlight.instance?.Clear();
    }

    // DialogueManager.ShowSimpleOrder에서 호출 (주문 대사 + 확인 버튼이 뜨는 시점)
    public void OnOrderDialogueShown()
    {
        if (currentStep != TutorialStep.Day1_WaitOrder) return;

        currentStep = TutorialStep.Day1_ConfirmOrder;
        PlayLines(new List<TutorialLine>
        {
            new TutorialLine(MessageUI.Speaker.Baram, "헉! 첫 손님이다!"),
            new TutorialLine(MessageUI.Speaker.Seoi, "아이스 아메리카노? 오케이, 알았어. 확인 버튼을 누르면 되는건가?"),
        }, () => Highlight(confirmButtonObject));
    }

    // GameManager.OnDialogueFinished에서 호출 (확인 버튼 클릭 시)
    public void OnOrderConfirmed()
    {
        if (currentStep != TutorialStep.Day1_ConfirmOrder) return;

        currentStep = TutorialStep.Day1_GoKitchen;
        PlayLines(new List<TutorialLine>
        {
            new TutorialLine(MessageUI.Speaker.Baram, "여기서는 주문만 받을 수 있나봐."),
            new TutorialLine(MessageUI.Speaker.Seoi, "주방에 가면 음료를 만들 수 있을 거야. 주방 이동 버튼으로 가보자."),
        }, () => Highlight(goKitchenArrow));
    }

    // GameManager.MoveToKitchen에서 호출
    public void OnMovedToKitchen()
    {
        if (currentStep != TutorialStep.Day1_GoKitchen) return;

        currentStep = TutorialStep.Day1_OpenRecipeBook;
        PlayLines(new List<TutorialLine>
        {
            new TutorialLine(MessageUI.Speaker.Baram, "서이야, 여기 레시피북이라는 게 있는데?"),
            new TutorialLine(MessageUI.Speaker.Seoi, "레시피북을 클릭하면 레시피를 알 수 있겠지?"),
        }, () => Highlight(recipeBookButton));
    }

    // RecipeBookManager.ToggleRecipeBook에서 호출
    public void OnRecipeBookToggled(bool nowOpen)
    {
        if (currentStep == TutorialStep.Day1_OpenRecipeBook && nowOpen)
        {
            currentStep = TutorialStep.Day1_ViewRecipeDetail;
            PlayLines(new List<TutorialLine>
            {
                new TutorialLine(MessageUI.Speaker.Seoi, "지금은 이정도 밖에 없네."),
                new TutorialLine(MessageUI.Speaker.Baram, "메뉴 이미지를 누르면 레시피를 확인할 수 있을 것 같아."),
            }, () => Highlight(IceAmericanoItemOrFallback()));
        }
        else if (currentStep == TutorialStep.Day1_CloseRecipeBook && !nowOpen)
        {
            currentStep = TutorialStep.Day1_ClickShot;
            PlayLines(new List<TutorialLine>
            {
                new TutorialLine(MessageUI.Speaker.Seoi, "처음에 뭐였지?"),
                new TutorialLine(MessageUI.Speaker.Baram, "샷부터 넣을까? 커피 머신을 클릭하면 샷을 내릴 수 있을 것 같아."),
            }, () => Highlight(shotObject));
        }
    }

    // RecipeBookManager.OnRecipeItemClicked에서 호출 (메뉴 이미지를 눌러 레시피를 확인했을 때)
    public void OnRecipeItemClicked(RecipeSO recipe)
    {
        if (currentStep != TutorialStep.Day1_ViewRecipeDetail) return;

        // 아이스 아메리카노를 직접 확인하기 전에는 진행되지 않는다
        if (iceAmericanoRecipe != null && recipe != iceAmericanoRecipe)
        {
            PlayLines(new List<TutorialLine>
            {
                new TutorialLine(MessageUI.Speaker.Baram, "서이야 뭐해! 우리가 만들어야 할 건 아이스 아메리카노 잖아!"),
                new TutorialLine(MessageUI.Speaker.Seoi, "다른 것도 좀 구경하고 싶었어~"),
            }, () => Highlight(IceAmericanoItemOrFallback())); // 여전히 같은 단계이므로 같은 대상을 다시 밝힌다
            return;
        }

        currentStep = TutorialStep.Day1_CloseRecipeBook;
        PlayLines(new List<TutorialLine>
        {
            new TutorialLine(MessageUI.Speaker.Baram, "좋아, 좋아. 이제 아이스 아메리카노 레시피를 알았어."),
            new TutorialLine(MessageUI.Speaker.Seoi, "레시피북을 다시 클릭해서 주방으로 돌아가자."),
        }, () => Highlight(recipeBookButton));
    }

    // GameManager.AddIngredient에서 호출
    public void OnIngredientAdded(IngredientType type, int totalSelected)
    {
        if (currentStep == TutorialStep.Day1_ClickShot && type == IngredientType.Shot)
        {
            currentStep = TutorialStep.Day1_OpenFridge;
            PlayLines(new List<TutorialLine>
            {
                new TutorialLine(MessageUI.Speaker.Seoi, "샷은 넣었고. 다음은?"),
                new TutorialLine(MessageUI.Speaker.Baram, "물이랑 얼음인데… 아마 냉장고에 있지 않을까?"),
            }, () => Highlight(fridgeDoorObject, freezerDoorObject));
            return;
        }

        if (currentStep == TutorialStep.Day1_OpenFridge || currentStep == TutorialStep.Day1_TakeIceWater)
        {
            if (type == IngredientType.Ice) iceAdded = true;
            if (type == IngredientType.Water) waterAdded = true;

            if (iceAdded && waterAdded)
            {
                currentStep = TutorialStep.Day1_MakeDrink;
                PlayLines(new List<TutorialLine>
                {
                    new TutorialLine(MessageUI.Speaker.Seoi, "좋아, 재료는 다 넣었어."),
                    new TutorialLine(MessageUI.Speaker.Baram, "그럼 이제 제작 버튼을 누르면 음료를 만들 수 있을 거야."),
                }, () => Highlight(makingBtnObject));
            }
            else
            {
                currentStep = TutorialStep.Day1_TakeIceWater;
                HighlightRemainingIceWater();
            }
        }
    }

    // FridgeDoor.SetOpen(true)에서 호출
    public void OnFridgeDoorOpened()
    {
        if (currentStep != TutorialStep.Day1_OpenFridge) return;

        currentStep = TutorialStep.Day1_TakeIceWater;
        HighlightRemainingIceWater();
    }

    void HighlightRemainingIceWater()
    {
        var targets = new List<GameObject>();
        if (!iceAdded) targets.Add(iceObject);
        if (!waterAdded) targets.Add(waterObject);
        Highlight(targets.ToArray());
    }

    // GameManager.CheckRecipe -> TutorialManager.OnDrinkCrafted에서 호출
    public void OnDrinkCrafted(RecipeSO result)
    {
        if (currentStep != TutorialStep.Day1_MakeDrink) return;
        if (result == null) return; // 망친 음료 - 다시 시도하도록 유도

        currentStep = TutorialStep.Day1_PostCraft;
        StartCoroutine(PostCraftSequence());
    }

    // 음료 완성 반응 -> 개수대 안내 -> 만족도(하트) 안내 -> 홀로 가라는 대사까지
    // 순서대로 이어지는 대사 체인. 각 구간의 대사를 전부 클릭해서 봐야 그 다음
    // 대상이 밝아진다.
    IEnumerator PostCraftSequence()
    {
        yield return PlayLinesRoutine(new List<TutorialLine>
        {
            new TutorialLine(MessageUI.Speaker.Baram, "와! 아이스 아메리카노야! 우리가 첫 음료를 만들었어!"),
        });

        yield return PlayLinesRoutine(new List<TutorialLine>
        {
            new TutorialLine(MessageUI.Speaker.Seoi, "근데 음료를 잘못 만들었을 때는 어떻게 해? 먹어?"),
            new TutorialLine(MessageUI.Speaker.Baram, "뭘 먹어! 옆에 개수대에 버리면 될 거야."),
        });
        // 지금 만든 음료(정답)를 실수로 버리지 못하도록, 보여주기만 하고 클릭은 막는다.
        isTrashBinLocked = true;
        Highlight(trashBinObject);
        yield return new WaitForSeconds(1.5f);
        isTrashBinLocked = false;

        yield return PlayLinesRoutine(new List<TutorialLine>
        {
            new TutorialLine(MessageUI.Speaker.Seoi, "근데 바람아. 저 위에 점점 떨어지는 하트는 뭐야?"),
            new TutorialLine(MessageUI.Speaker.Baram, "몰라! 만족도 같은 거 아닐까? 어어? 점점 떨어지는데? 너무 늦게 만들면 떨어지는 건가봐"),
        });
        Highlight(patienceHeartObject);
        yield return new WaitForSeconds(1.5f);

        currentStep = TutorialStep.Day1_GoHall;
        yield return PlayLinesRoutine(new List<TutorialLine>
        {
            new TutorialLine(MessageUI.Speaker.Baram, "손님이 기다릴테니 만족도가 더 떨어지기 전에 홀로 돌아가서 음료를 서빙하자."),
        });
        Highlight(goHallArrow);
    }

    // GameManager.MoveToHall에서 호출
    public void OnMovedToHall()
    {
        if (currentStep != TutorialStep.Day1_GoHall) return;

        currentStep = TutorialStep.Day1_WaitServe;
        Highlight(drinkIconHall);
    }

    // GameManager.CheckCustomerOrder(성공)에서 호출 - 손님의 감사 대사가 뜨기 직전 시점.
    // 여기서 스포트라이트를 꺼야 한다. 안 그러면 Drink(1)만 밝은 상태가 계속 유지되면서
    // 감사 대사의 확인 버튼(ConfirmButton)이 어두운 영역에 가려 클릭이 막혀 진행이 멈춘다.
    public void OnDrinkServed()
    {
        if (currentStep != TutorialStep.Day1_WaitServe) return;

        TutorialSpotlight.instance?.Clear();
    }

    public void OnDrinkTrashed()
    {
    }

    // DayManager.OnCustomerServed에서 호출 (성공 대사까지 플레이어가 다 확인한 뒤).
    // 마무리 대사(클릭으로 넘기는 4줄)가 전부 끝나야 onDialogueDone이 호출된다 -
    // DayManager는 이 콜백을 받은 뒤에야 다음 손님을 부른다.
    public void OnFirstCustomerFullyServed(System.Action onDialogueDone)
    {
        if (currentStep != TutorialStep.Day1_WaitServe)
        {
            onDialogueDone?.Invoke();
            return;
        }

        StartCoroutine(EndTutorialSequence(onDialogueDone));
    }

    IEnumerator EndTutorialSequence(System.Action onComplete)
    {
        yield return PlayLinesRoutine(new List<TutorialLine>
        {
            new TutorialLine(MessageUI.Speaker.Seoi, "감사합니다! 또 오세요!"),
            new TutorialLine(MessageUI.Speaker.Baram, "만족도도 다시 올랐어!"),
            new TutorialLine(MessageUI.Speaker.Seoi, "생각보다 별 거 없는데?"),
            new TutorialLine(MessageUI.Speaker.Baram, "좋아, 좋아. 이대로 계속 가보자!"),
        });

        TutorialSpotlight.instance?.Clear();
        currentStep = TutorialStep.Inactive;
        Debug.Log("[Tutorial] 1일차 튜토리얼 완료");

        onComplete?.Invoke();
    }

    void Highlight(params GameObject[] targets)
    {
        var transforms = new List<Transform>();
        foreach (var go in targets)
        {
            if (go != null) transforms.Add(go.transform);
        }
        TutorialSpotlight.instance?.Highlight(transforms.ToArray());
    }

    // 레시피북에 지금 표시된 '아이스 아메리카노' 아이콘을 정확히 찾아 밝힌다.
    // (예전엔 레시피북 전체 콘텐츠 영역을 밝혀서 알파벳 순으로 먼저 나오는 '아메리카노'를
    //  밝히는 것처럼 보이는 문제가 있었다) 못 찾으면 콘텐츠 영역 전체로 대체한다.
    GameObject IceAmericanoItemOrFallback()
    {
        var item = RecipeBookManager.instance?.GetItemTransform(iceAmericanoRecipe);
        return item != null ? item.gameObject : recipeBookContentObject;
    }

    // 말풍선 대사를 한 줄씩 순서대로 보여준다. 각 줄은 플레이어가 말풍선을 클릭해야 다음으로 넘어간다.
    // 대사가 나오는 동안에는 화면 전체를 어둡게 덮어(CoverAll) 아무 오브젝트도 클릭할 수 없다 -
    // 대사가 다 끝난 뒤 호출자가 onComplete에서 실제 대상을 Highlight()해야 그 대상만 클릭 가능해진다.
    void PlayLines(List<TutorialLine> lines, System.Action onComplete = null)
    {
        StartCoroutine(PlayLinesRoutine(lines, onComplete));
    }

    IEnumerator PlayLinesRoutine(List<TutorialLine> lines, System.Action onComplete = null)
    {
        TutorialSpotlight.instance?.CoverAll();

        foreach (var line in lines)
        {
            bool advanced = false;
            MessageUI.instance?.ShowUntilAdvance(line.speaker, line.text, () => advanced = true);

            if (MessageUI.instance == null) break;

            yield return new WaitUntil(() => advanced);
        }

        onComplete?.Invoke();
    }

    // -------------------------------------------------------
    // 외부에서 현재 단계 확인용 (다른 시스템이 행동 허용 여부 체크)
    // -------------------------------------------------------
    public bool IsTutorialActive => currentStep != TutorialStep.Inactive;

    // 개수대를 안내로 보여주는 동안(방금 만든 정답 음료를 실수로 버리지 못하도록) 클릭을 막는다
    public bool IsTrashBinLocked => isTrashBinLocked;

    // 특정 재료 추가가 지금 튜토리얼에서 허용되는지
    public bool IsIngredientAllowed(IngredientType type)
    {
        if (!IsTutorialActive) return true;

        switch (currentStep)
        {
            case TutorialStep.Day1_ClickShot:
                return type == IngredientType.Shot;

            case TutorialStep.Day1_OpenFridge:
            case TutorialStep.Day1_TakeIceWater:
                return type == IngredientType.Ice || type == IngredientType.Water;

            default:
                return true; // 그 외 단계에선 제한하지 않음 (안전한 기본값)
        }
    }
}
