using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 화면에 잠깐 떴다가 사라지는 안내 메세지(말풍선).
// "재료를 사용할 수 없어요" 같이 콘솔 로그 대신 플레이어에게 직접 보여줘야 하는 메세지에 사용한다.
//
// 말풍선(Message Bubble)의 이미지는 지금 말하는 캐릭터에 따라 다른 스프라이트로 바뀐다.
// 서이/바람은 말풍선_0/1, 서일/구름(3년차 가을 이후 정체가 드러난 뒤의 이름)은 말풍선2_0/1을 쓴다.
// 화자를 지정하지 않고 Show()를 호출하면 마지막으로 지정된 화자의 말풍선을 그대로 사용한다.
//
// ShowUntilAdvance()는 스토리 컷씬 대사용 - 타이머로 자동으로 사라지지 않고,
// 말풍선을 클릭해야 다음으로 넘어간다(StoryChapterManager가 사용).
public class MessageUI : MonoBehaviour
{
    public static MessageUI instance;

    public enum Speaker { Seoi, Baram, Seoil, Gureum }

    [SerializeField] GameObject messagePanel;
    [SerializeField] Image bubbleImage;
    [SerializeField] TextMeshProUGUI messageText;
    [SerializeField] float displayDuration = 2f;
    [SerializeField] GameObject nextArrow; // 말풍선을 클릭해 넘길 수 있음을 알리는 화살표 (ShowUntilAdvance 전용)
    [SerializeField] float clickPunchDuration = 0.16f; // 클릭 시 "뾰잉" 효과 재생 시간 - 다음 줄로 넘어가기 전에 이만큼 보여준다

    [Header("화자별 말풍선 스프라이트")]
    [SerializeField] Sprite seoiBubbleSprite;    // 말풍선_0
    [SerializeField] Sprite baramBubbleSprite;   // 말풍선_1
    [SerializeField] Sprite seoilBubbleSprite;   // 말풍선2_0
    [SerializeField] Sprite gureumBubbleSprite;  // 말풍선2_1

    private Coroutine hideRoutine;
    private Speaker currentSpeaker = Speaker.Seoi;
    private Action onAdvanceClicked; // ShowUntilAdvance 모드에서만 쓰임

    void Awake()
    {
        instance = this;
        if (messagePanel != null) messagePanel.SetActive(false);
        if (nextArrow != null) nextArrow.SetActive(false);

        // 말풍선을 클릭하면 ShowUntilAdvance의 다음 줄로 넘어간다
        if (messagePanel != null)
        {
            var relay = messagePanel.GetComponent<UiClickAction>();
            if (relay == null) relay = messagePanel.AddComponent<UiClickAction>();
            relay.onClick = OnBubbleClicked;
        }
    }

    // 화자 지정 없이 호출 - 마지막으로 지정된 화자의 말풍선을 그대로 사용한다 (일정 시간 뒤 자동으로 사라짐)
    public void Show(string message, float? duration = null)
    {
        onAdvanceClicked = null;
        ShowInternal(message, duration);
    }

    // 화자를 지정해서 보여줄 때 사용 (일정 시간 뒤 자동으로 사라짐)
    public void Show(Speaker speaker, string message, float? duration = null)
    {
        SetSpeaker(speaker);
        Show(message, duration);
    }

    // 스토리 대사용 - 자동으로 사라지지 않고, 말풍선을 클릭해야 onAdvance가 호출되며 사라진다
    public void ShowUntilAdvance(Speaker speaker, string message, Action onAdvance)
    {
        SetSpeaker(speaker);

        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        if (messagePanel == null || messageText == null)
        {
            onAdvance?.Invoke();
            return;
        }

        messageText.text = message;
        messagePanel.SetActive(true);
        onAdvanceClicked = onAdvance;

        // 텍스트가 다 나온 상태이므로(타이핑 효과 없음) 곧바로 "클릭해서 넘기기" 화살표를 깜빡인다
        if (nextArrow != null) BlinkEffect.GetOrAdd(nextArrow).StartBlink();
    }

    // 스토리 대사창을 즉시 숨긴다 (챕터 시작/종료 시 정리용)
    public void Hide()
    {
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }
        onAdvanceClicked = null;
        if (nextArrow != null) BlinkEffect.GetOrAdd(nextArrow).StopBlink();
        if (messagePanel != null) messagePanel.SetActive(false);
    }

    public void SetSpeaker(Speaker speaker)
    {
        currentSpeaker = speaker;

        if (bubbleImage == null) return;

        Sprite sprite = speaker switch
        {
            Speaker.Baram => baramBubbleSprite,
            Speaker.Seoil => seoilBubbleSprite,
            Speaker.Gureum => gureumBubbleSprite,
            _ => seoiBubbleSprite,
        };
        if (sprite != null) bubbleImage.sprite = sprite;
    }

    void OnBubbleClicked()
    {
        if (messagePanel != null) PunchScaleEffect.GetOrAdd(messagePanel).Play();

        if (onAdvanceClicked == null) return;

        var callback = onAdvanceClicked;
        onAdvanceClicked = null;
        if (nextArrow != null) BlinkEffect.GetOrAdd(nextArrow).StopBlink();

        // 말풍선을 곧바로 꺼버리면 방금 재생한 "뾰잉" 효과가 보이기도 전에 사라지므로,
        // 효과가 다 보일 시간만큼 기다렸다가 실제로 넘어간다
        StartCoroutine(AdvanceAfterPunch(callback));
    }

    IEnumerator AdvanceAfterPunch(Action callback)
    {
        yield return new WaitForSecondsRealtime(clickPunchDuration);

        if (messagePanel != null) messagePanel.SetActive(false);
        callback.Invoke();
    }

    void ShowInternal(string message, float? duration)
    {
        if (string.IsNullOrEmpty(message) || messagePanel == null || messageText == null)
            return;

        // 자동으로 사라지는 토스트 메세지는 클릭으로 넘기는 방식이 아니므로 화살표를 띄우지 않는다
        if (nextArrow != null) BlinkEffect.GetOrAdd(nextArrow).StopBlink();

        messageText.text = message;
        messagePanel.SetActive(true);

        if (hideRoutine != null) StopCoroutine(hideRoutine);
        hideRoutine = StartCoroutine(HideAfterDelay(duration ?? displayDuration));
    }

    IEnumerator HideAfterDelay(float duration)
    {
        yield return new WaitForSeconds(duration);
        messagePanel.SetActive(false);
        hideRoutine = null;
    }
}
