using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// -------------------------------------------------------
// 손님이 등장했을 때 대화(대사/표정/선택지)를 실제로 진행시키는 매니저.
//
// - 일반 손님: orderLines 중 하나를 그냥 보여주고 "다음" 버튼 한 번으로 종료.
// - 특별 손님: CustomerSO.script (DialogueStep[])를 순서대로 진행.
//   각 스텝마다 표정 스프라이트를 바꾸고, 선택지가 있으면 버튼 2개(A1/A2)를,
//   없으면 "다음" 버튼 1개를 보여줌.
//
// 대화가 끝나면(=주문이 확정되면) GameManager.OnDialogueFinished()를 호출해서
// 그 때부터 인내심 타이머가 돌고, 주방 이동 화살표가 나타나도록 함.
// (기획서: "특별 손님의 경우 대화가 진행되는 중에는 화살표가 나타나지 않음")
// -------------------------------------------------------
public class DialogueManager : MonoBehaviour
{
    public static DialogueManager instance;

    [Header("대화 UI")]
    [SerializeField] GameObject dialoguePanel;      // 대사창 패널 전체
    [SerializeField] TextMeshProUGUI dialogueText;              // 대사 텍스트 (TMP를 쓴다면 TMP_Text로 교체)
    [SerializeField] SpriteRenderer customerPortrait; // 홀의 손님 스프라이트 렌더러

    [Header("선택지 버튼 (특별 손님 A1/A2)")]
    [SerializeField] Button choiceAButton;
    [SerializeField] Button choiceBButton;
    [SerializeField] TextMeshProUGUI choiceAText;
    [SerializeField] TextMeshProUGUI choiceBText;

    [Header("단일 진행 버튼 (일반 대사 / 선택지 없는 스텝)")]
    [SerializeField] Button continueButton;

    [Header("주방 이동 화살표 (대화 중에는 숨김)")]
    [SerializeField] GameObject goKitchenArrow;

    private CustomerSO currentCustomer;
    private int stepIndex;
    private bool usingScript; // true면 CustomerSO.script 사용, false면 orderLines 사용

    void Awake()
    {
        instance = this;
    }

    // GameManager.SetCurrentCustomer에서 호출
    public void StartDialogue(CustomerSO customer)
    {
        currentCustomer = customer;
        stepIndex = 0;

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

        if (dialogueText != null)
            dialogueText.text = step.customerLine;

        if (customerPortrait != null)
            customerPortrait.sprite = step.customerExpression != null
                ? step.customerExpression
                : currentCustomer.customerSprite;

        bool hasChoice = !string.IsNullOrEmpty(step.choiceA);

        SetChoiceUIActive(hasChoice);
        if (continueButton != null) continueButton.gameObject.SetActive(!hasChoice);

        if (hasChoice)
        {
            SetupChoiceButton(choiceAButton, choiceAText, step.choiceA);

            bool hasSecondChoice = !string.IsNullOrEmpty(step.choiceB);
            if (choiceBButton != null) choiceBButton.gameObject.SetActive(hasSecondChoice);
            if (hasSecondChoice)
                SetupChoiceButton(choiceBButton, choiceBText, step.choiceB);
        }
        else if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(Advance);
        }
    }

    private void SetupChoiceButton(Button choiceAButton, TextMeshProUGUI choiceAText, string choiceA)
    {
        throw new NotImplementedException();
    }

    void SetupChoiceButton(Button btn, Text label, string text)
    {
        if (btn == null) return;
        btn.gameObject.SetActive(true);
        if (label != null) label.text = text;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(Advance);
    }

    void SetChoiceUIActive(bool active)
    {
        if (choiceAButton != null) choiceAButton.gameObject.SetActive(active);
        if (choiceBButton != null && !active) choiceBButton.gameObject.SetActive(false);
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
        if (dialogueText != null)
            dialogueText.text = currentCustomer.GetRandomOrderLine();

        if (customerPortrait != null)
            customerPortrait.sprite = currentCustomer.customerSprite;

        SetChoiceUIActive(false);

        if (continueButton != null)
        {
            continueButton.gameObject.SetActive(true);
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(FinishDialogue);
        }
    }

    // ---------------------------------------------------
    // 대화 종료 -> 주문 확정, 인내심 타이머 시작, 주방 이동 화살표 표시
    // ---------------------------------------------------
    void FinishDialogue()
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        SetArrowVisible(true);

        GameManager.instance.OnDialogueFinished();
    }

    void SetArrowVisible(bool visible)
    {
        if (goKitchenArrow != null) goKitchenArrow.SetActive(visible);
    }
}
