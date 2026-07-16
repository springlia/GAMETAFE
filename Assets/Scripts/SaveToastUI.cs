using System.Collections;
using TMPro;
using UnityEngine;

// 화면 왼쪽 위에 "저장 완료!" 같은 짧은 안내를 페이드로 나타났다 사라지게 띄우는 토스트.
// DayManager.CloseShop()에서 진행 상황을 저장한 직후 호출한다.
public class SaveToastUI : MonoBehaviour
{
    public static SaveToastUI instance;

    [SerializeField] GameObject panel;
    [SerializeField] TextMeshProUGUI text;
    [SerializeField] float displayDuration = 2f;
    [SerializeField] float fadeDuration = 0.4f;

    private CanvasGroup canvasGroup;
    private Coroutine routine;

    void Awake()
    {
        instance = this;

        if (panel != null)
        {
            canvasGroup = panel.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = panel.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            panel.SetActive(false);
        }
    }

    public void Show(string message)
    {
        if (panel == null || text == null) return;

        text.text = message;

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(FadeInHoldFadeOut());
    }

    IEnumerator FadeInHoldFadeOut()
    {
        panel.SetActive(true);

        yield return Fade(0f, 1f);

        yield return new WaitForSeconds(displayDuration);

        yield return Fade(1f, 0f);

        panel.SetActive(false);
        routine = null;
    }

    IEnumerator Fade(float from, float to)
    {
        float t = 0f;
        canvasGroup.alpha = from;

        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / fadeDuration));
            yield return null;
        }

        canvasGroup.alpha = to;
    }
}
