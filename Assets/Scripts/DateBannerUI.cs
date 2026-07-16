using System;
using System.Collections;
using TMPro;
using UnityEngine;

// 하루 시작 시(손님이 들어오기 전) 화면 위에서 살짝 내려왔다가 다시 올라가며
// 사라지는 날짜 배너. "날짜" 스프라이트 위에 "2020년(1년차) 여름" 같은 텍스트를 띄운다.
// DayManager.OpenShop()이 첫 손님을 부르기 전에 Show()를 호출하고,
// 배너 연출이 끝나면 콜백으로 손님을 부른다.
public class DateBannerUI : MonoBehaviour
{
    public static DateBannerUI instance;

    [SerializeField] RectTransform bannerRect;
    [SerializeField] TextMeshProUGUI dateText;
    [SerializeField] float hiddenY = 220f;  // 화면 위 숨김 위치
    [SerializeField] float shownY = 3f;     // 살짝 내려온 위치
    [SerializeField] float slideDuration = 0.5f;
    [SerializeField] float holdDuration = 1.5f;

    void Awake()
    {
        instance = this;

        if (bannerRect != null)
        {
            SetY(hiddenY);
            bannerRect.gameObject.SetActive(false);
        }
    }

    public void Show(string label, Action onComplete)
    {
        if (bannerRect == null)
        {
            onComplete?.Invoke();
            return;
        }

        // 코루틴을 시작하려면 이 스크립트가 붙은 오브젝트가 먼저 활성화되어 있어야 한다
        // (StartCoroutine을 부르기 전에 켜야 한다 - 코루틴 안에서 켜면 이미 늦음)
        bannerRect.gameObject.SetActive(true);
        StartCoroutine(PlayBanner(label, onComplete));
    }

    IEnumerator PlayBanner(string label, Action onComplete)
    {
        if (dateText != null) dateText.text = label;

        yield return Slide(hiddenY, shownY);

        yield return new WaitForSeconds(holdDuration);

        yield return Slide(shownY, hiddenY);

        bannerRect.gameObject.SetActive(false);

        onComplete?.Invoke();
    }

    IEnumerator Slide(float from, float to)
    {
        float t = 0f;

        while (t < slideDuration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / slideDuration);
            float eased = 1f - Mathf.Pow(1f - p, 3f); // ease-out
            SetY(Mathf.Lerp(from, to, eased));
            yield return null;
        }

        SetY(to);
    }

    void SetY(float y)
    {
        Vector2 pos = bannerRect.anchoredPosition;
        pos.y = y;
        bannerRect.anchoredPosition = pos;
    }
}
