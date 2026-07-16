using System.Collections;
using TMPro;
using UnityEngine;

// 비하인드 버튼이 잠긴 상태에서 클릭했을 때 잠깐 떴다가 사라지는 안내 말풍선.
public class BehindLockedTooltip : MonoBehaviour
{
    [SerializeField] CanvasGroup canvasGroup;
    [SerializeField] TextMeshProUGUI text;
    [SerializeField] float showDuration = 2.5f;
    [SerializeField] float fadeDuration = 0.25f;

    private Coroutine routine;

    void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        gameObject.SetActive(false);
    }

    public void Show(string message)
    {
        if (text != null) text.text = message;
        gameObject.SetActive(true);

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(ShowRoutine());
    }

    IEnumerator ShowRoutine()
    {
        yield return Fade(0f, 1f);
        yield return new WaitForSeconds(showDuration);
        yield return Fade(1f, 0f);
        gameObject.SetActive(false);
        routine = null;
    }

    IEnumerator Fade(float from, float to)
    {
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, t / fadeDuration);
            yield return null;
        }
        canvasGroup.alpha = to;
    }
}
