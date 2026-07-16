using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 오브젝트가 알파값을 오가며 서서히 깜빡이는 효과.
// Next Arrow처럼 "여기를 클릭하세요"를 알리는 아이콘에 사용한다.
public class BlinkEffect : MonoBehaviour
{
    [SerializeField] float minAlpha = 0.25f;
    [SerializeField] float fadeDuration = 0.6f; // 최소<->최대 알파 사이를 오가는 데 걸리는 시간

    private Graphic graphic;
    private Coroutine blinkRoutine;

    void Awake()
    {
        graphic = GetComponent<Graphic>();
    }

    public static BlinkEffect GetOrAdd(GameObject go)
    {
        return go.GetComponent<BlinkEffect>() ?? go.AddComponent<BlinkEffect>();
    }

    public void StartBlink()
    {
        gameObject.SetActive(true);
        if (blinkRoutine != null) return;
        blinkRoutine = StartCoroutine(BlinkRoutine());
    }

    public void StopBlink()
    {
        if (blinkRoutine != null)
        {
            StopCoroutine(blinkRoutine);
            blinkRoutine = null;
        }
        SetAlpha(1f);
        gameObject.SetActive(false);
    }

    IEnumerator BlinkRoutine()
    {
        while (true)
        {
            yield return Fade(1f, minAlpha);
            yield return Fade(minAlpha, 1f);
        }
    }

    IEnumerator Fade(float from, float to)
    {
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(from, to, t / fadeDuration));
            yield return null;
        }
        SetAlpha(to);
    }

    void SetAlpha(float a)
    {
        if (graphic == null) return;
        Color c = graphic.color;
        c.a = a;
        graphic.color = c;
    }
}
