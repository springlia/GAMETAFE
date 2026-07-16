using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// -------------------------------------------------------
// 손님이 등장했을 때 대화(대사/표정/선택지)를 실제로 진행시키는 매니저.
//
// - 일반 손님: orderLines 중 하나를 그냥 보여주고 "다음" 버튼 한 번으로 종료.
// - 특별 손님: CustomerSO.script (DialogueStep[])를 순서대로 진행.
//   각 스텝마다 표정 스프라이트를 바꾸고, 선택지가 있으면 선택지 버튼 1개를,
//   없으면 "다음" 버튼 1개를 보여줌.
//
// 대화가 끝나면(=주문이 확정되면) GameManager.OnDialogueFinished()를 호출해서
// 그 때부터 인내심 타이머가 돌고, 주방 이동 화살표가 나타나도록 함.
// (기획서: "특별 손님의 경우 대화가 진행되는 중에는 화살표가 나타나지 않음")
//
// [대사 진행 방식] 손님 대사가 타이핑되는 동안에는 선택지/확인 버튼을 숨기고,
// 타이핑이 끝나야 버튼이 나타난다. 대사 패널(DialogueClickArea)을 클릭하면
// 타이핑 중이던 대사를 즉시 전체 텍스트로 보여준다(그 클릭으로 버튼이 눌리지는 않음).
// -------------------------------------------------------
public class DialogueManager : MonoBehaviour
{
    public static DialogueManager instance;

    [Header("대화 UI")]
    [SerializeField] GameObject dialoguePanel;      // 대사창 패널 전체
    [SerializeField] TextMeshProUGUI dialogueText;              // 대사 텍스트 (TMP를 쓴다면 TMP_Text로 교체)
    [SerializeField] SpriteRenderer customerPortrait; // 홀의 손님 스프라이트 렌더러

    [Header("선택지 버튼 (특별 손님 - 선택지는 하나만 사용)")]
    [SerializeField] Button choiceAButton;
    [SerializeField] TextMeshProUGUI choiceAText;

    [Header("단일 진행 버튼 (일반 대사 / 선택지 없는 스텝)")]
    [SerializeField] Button continueButton;

    [Header("주방 이동 화살표 (대화 중에는 숨김)")]
    [SerializeField] GameObject goKitchenArrow;

    [Header("타이핑 효과")]
    [SerializeField] float typewriterSpeed = 0.03f; // 글자 한 개당 걸리는 시간(초)

    private CustomerSO currentCustomer;
    private int stepIndex;
    private bool usingScript; // true면 CustomerSO.script 사용, false면 orderLines 사용

    // 홀 <-> 주방 이동 시 주문 대사를 다시 보여주기 위한 상태 (issue #5)
    private bool hasPendingOrder;
    private string lastOrderText;
    private Sprite lastOrderSprite;

    // 타이핑 효과 진행 상태
    private Coroutine typewriterRoutine;
    private string pendingFullText;
    private bool isTyping;
    private System.Action pendingOnComplete; // 타이핑이 끝나면(또는 스킵되면) 실행 - 보통 버튼을 보여주는 동작

    void Awake()
    {
        instance = this;

        // 시작하자마자 대사/선택지 UI가 화면에 떠있지 않도록 명시적으로 숨김
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (choiceAButton != null) choiceAButton.gameObject.SetActive(false);
        if (continueButton != null) continueButton.gameObject.SetActive(false);
        if (customerPortrait != null) customerPortrait.sprite = null;
    }

    // GameManager.SetCurrentCustomer에서 호출
    public void StartDialogue(CustomerSO customer)
    {
        currentCustomer = customer;
        stepIndex = 0;
        hasPendingOrder = false;

        SetArrowVisible(false);

        if (dialoguePanel != null) dialoguePanel.SetActive(true);

        if (customer.customerType == CustomerType.Special &&
            customer.script != null && customer.script.Length > 0)
        {
            usingScript = true;
            ShowStep(0);
        }
        else
        {
            usingScript = false;
            ShowSimpleOrder();
        }
    }

    // ---------------------------------------------------
    // 특별 손님 - 스크립트 진행
    // ---------------------------------------------------
    void ShowStep(int idx)
    {
        stepIndex = idx;
        DialogueStep step = currentCustomer.script[idx];

        // 대사가 다 나오기 전까지는 선택지/다음 버튼을 숨긴다
        SetChoiceUIActive(false);
        if (continueButton != null) continueButton.gameObject.SetActive(false);

        ShowExpression(step.customerExpression);

        bool hasChoice = !string.IsNullOrEmpty(step.choiceA);

        if (hasChoice)
        {
            if (choiceAText != null) choiceAText.text = step.choiceA;
            AddAdvanceListener(choiceAButton, Advance);
        }
        else
        {
            AddAdvanceListener(continueButton, Advance);
        }

        // 타이핑이 끝나면 그제서야 선택지/다음 버튼이 나타난다
        PlayTypewriter(step.customerLine, () =>
        {
            if (hasChoice)
            {
                if (choiceAButton != null) choiceAButton.gameObject.SetActive(true);
            }
            else if (continueButton != null)
            {
                continueButton.gameObject.SetActive(true);
            }
        });
    }

    void SetChoiceUIActive(bool active)
    {
        if (choiceAButton != null) choiceAButton.gameObject.SetActive(active);
    }

    // 선택지를 누르든, 다음 버튼을 누르든 여기로 모임
    void Advance()
    {
        DialogueStep step = currentCustomer.script[stepIndex];

        if (step.endsWithOrder)
        {
            FinishDialogue();
            return;
        }

        int next = stepIndex + 1;
        if (next >= currentCustomer.script.Length)
        {
            FinishDialogue();
        }
        else
        {
            ShowStep(next);
        }
    }

    // ---------------------------------------------------
    // 일반 손님 - 단순 주문 한 줄
    // ---------------------------------------------------
    void ShowSimpleOrder()
    {
        var (text, expression) = currentCustomer.PickRandomDialogueLine();

        SetChoiceUIActive(false);
        if (continueButton != null) continueButton.gameObject.SetActive(false);

        ShowExpression(expression);

        AddAdvanceListener(continueButton, FinishDialogue);

        // 타이핑이 끝나면 그제서야 확인 버튼이 나타난다
        PlayTypewriter(text, () =>
        {
            if (continueButton != null) continueButton.gameObject.SetActive(true);

            // 주문 대사 + 확인 버튼이 뜨는 시점을 튜토리얼에 알림
            TutorialManager.instance?.OnOrderDialogueShown();
        });
    }

    // ---------------------------------------------------
    // 대화 종료 -> 주문 확정, 인내심 타이머 시작, 주방 이동 화살표 표시
    // 패널 자체는 끄지 않고 주문 대사를 남겨둔다 (issue #5: 주방 다녀와도 주문 확인 가능하도록)
    // ---------------------------------------------------
    void FinishDialogue()
    {
        SetChoiceUIActive(false);
        if (continueButton != null) continueButton.gameObject.SetActive(false);

        // 홀 <-> 주방을 오갈 때 다시 보여줄 수 있도록 마지막 대사/표정 저장
        lastOrderText = dialogueText != null ? dialogueText.text : "";
        lastOrderSprite = customerPortrait != null ? customerPortrait.sprite : null;
        hasPendingOrder = true;

        SetArrowVisible(true);

        GameManager.instance.OnDialogueFinished();
    }

    // GameManager.MoveToKitchen에서 호출 - 주방 화면에서는 홀의 대사창을 숨김
    public void OnEnterKitchen()
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
    }

    // GameManager.MoveToHall에서 호출 - 아직 서빙 안 한 주문이 있으면 대사를 다시 보여줌
    public void OnEnterHall()
    {
        if (!hasPendingOrder || dialoguePanel == null) return;

        dialoguePanel.SetActive(true);
        StopTypewriter();
        if (dialogueText != null) dialogueText.text = lastOrderText;
        if (customerPortrait != null) customerPortrait.sprite = lastOrderSprite;
        SetChoiceUIActive(false);
        if (continueButton != null) continueButton.gameObject.SetActive(false);

        // 음료를 완성하지 못하고 돌아와도 다시 주방으로 갈 수 있도록 화살표를 강제로 복구 (issue #4)
        SetArrowVisible(true);
    }

    // 손님 응대(서빙)가 끝났을 때 GameManager가 호출 - 남아있던 주문 대사를 정리
    public void ClearPendingOrder()
    {
        hasPendingOrder = false;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (customerPortrait != null) customerPortrait.sprite = null;
    }

    // 음료를 전달한 결과(성공/실패) 대사를 화면에 보여주고,
    // 플레이어가 확인 버튼을 눌러야 손님이 퇴장하고 다음 손님으로 넘어가도록 함 (issue #2)
    public void ShowResultLine(string text, Sprite expression, System.Action onContinue)
    {
        hasPendingOrder = false; // 이 주문은 이미 끝났으니 더 이상 "미완료 주문"으로 취급하지 않음
        SetArrowVisible(false);

        if (string.IsNullOrEmpty(text))
        {
            onContinue?.Invoke();
            return;
        }

        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        ShowExpression(expression);
        SetChoiceUIActive(false);
        if (continueButton != null) continueButton.gameObject.SetActive(false);

        if (continueButton != null)
        {
            AddAdvanceListener(continueButton, () =>
            {
                continueButton.gameObject.SetActive(false);
                if (dialoguePanel != null) dialoguePanel.SetActive(false);
                if (customerPortrait != null) customerPortrait.sprite = null; // 손님 퇴장
                onContinue?.Invoke();
            });

            // 타이핑이 끝나면 그제서야 확인 버튼이 나타난다
            PlayTypewriter(text, () => continueButton.gameObject.SetActive(true));
        }
        else
        {
            // 확인 버튼이 없다면 어쩔 수 없이 바로 다음으로 진행
            PlayTypewriter(text);
            onContinue?.Invoke();
        }
    }

    // 망친 음료(레시피 불일치)를 서빙했을 때 - 손님은 퇴장하지 않고 다시 만들어달라고 요구 (issue #4)
    // 확인을 누르면 원래 주문 대사로 돌아가서 계속 대기 상태를 유지한다.
    public void ShowRetryLine(string text, Sprite expression)
    {
        if (string.IsNullOrEmpty(text))
            text = "이건 제가 주문한 게 아닌 것 같아요.. 다시 만들어 주시겠어요?";

        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        ShowExpression(expression);
        SetChoiceUIActive(false);
        SetArrowVisible(false);

        if (continueButton != null)
        {
            continueButton.gameObject.SetActive(false);

            AddAdvanceListener(continueButton, () =>
            {
                continueButton.gameObject.SetActive(false);

                // 손님은 여전히 대기 중 - 원래 주문 대사로 되돌리고 다시 주방으로 갈 수 있게 함
                StopTypewriter();
                if (dialogueText != null) dialogueText.text = lastOrderText;
                if (customerPortrait != null) customerPortrait.sprite = lastOrderSprite;
                SetArrowVisible(true);
            });

            // 타이핑이 끝나면 그제서야 확인 버튼이 나타난다
            PlayTypewriter(text, () => continueButton.gameObject.SetActive(true));
        }
    }

    void SetArrowVisible(bool visible)
    {
        if (goKitchenArrow != null) goKitchenArrow.SetActive(visible);
    }

    // 손님 표정을 바꾸고, 통통 튀는 효과를 재생한다. expression이 비어있으면 기본 customerSprite를 쓴다.
    void ShowExpression(Sprite expression)
    {
        if (customerPortrait == null || currentCustomer == null) return;

        customerPortrait.sprite = expression != null ? expression : currentCustomer.customerSprite;
        HopEffect.GetOrAdd(customerPortrait.gameObject).Play();
    }

    // ---------------------------------------------------
    // 타이핑 효과 - 대사를 한 글자씩 출력한다.
    // 손님 대사 패널(DialogueClickArea)을 클릭하면 즉시 전체 텍스트로 완성된다.
    // 타이핑이 끝나면(자연 완료든 클릭 스킵이든) onComplete가 실행된다 - 보통 버튼을 보여주는 동작.
    // ---------------------------------------------------
    void PlayTypewriter(string fullText, System.Action onComplete = null)
    {
        if (dialogueText == null)
        {
            onComplete?.Invoke();
            return;
        }

        if (typewriterRoutine != null) StopCoroutine(typewriterRoutine);
        pendingFullText = fullText ?? "";
        pendingOnComplete = onComplete;
        typewriterRoutine = StartCoroutine(TypewriterRoutine(pendingFullText));
    }

    IEnumerator TypewriterRoutine(string fullText)
    {
        isTyping = true;
        dialogueText.text = "";

        for (int i = 0; i < fullText.Length; i++)
        {
            dialogueText.text += fullText[i];
            yield return new WaitForSecondsRealtime(typewriterSpeed);
        }

        CompleteTypewriter();
    }

    // 타이핑을 즉시 끝내고(자연 완료든 스킵이든) 완료 콜백을 실행한다
    void CompleteTypewriter()
    {
        isTyping = false;
        typewriterRoutine = null;

        if (dialogueText != null) dialogueText.text = pendingFullText;

        var callback = pendingOnComplete;
        pendingOnComplete = null;
        callback?.Invoke();
    }

    // 손님 대사 패널(DialogueClickArea)을 클릭했을 때 호출됨 - 타이핑 중이면 즉시 스킵
    public void OnDialogueAreaClicked()
    {
        if (!isTyping) return;

        if (typewriterRoutine != null) StopCoroutine(typewriterRoutine);
        CompleteTypewriter();
    }

    // 즉시 텍스트를 표시해야 하는 경우(이미 봤던 대사 복원 등) 진행 중이던 타이핑을 정리한다
    void StopTypewriter()
    {
        if (typewriterRoutine != null) StopCoroutine(typewriterRoutine);
        typewriterRoutine = null;
        isTyping = false;
        pendingOnComplete = null;
    }

    // 버튼 클릭 리스너를 등록한다. 버튼은 타이핑이 끝나야만 보이므로 별도의 스킵 처리는 필요 없다.
    void AddAdvanceListener(Button button, System.Action onClick)
    {
        if (button == null) return;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onClick?.Invoke());
    }
}
