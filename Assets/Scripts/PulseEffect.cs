using System.Collections;
using UnityEngine;

// 지정된 오브젝트를 계속 커졌다 작아졌다 반복시키는 효과.
// 튜토리얼 스포트라이트가 "여기를 눌러야 한다"를 직관적으로 보여주기 위해
// 대상 오브젝트에 붙여서 사용한다(TutorialSpotlight.Highlight).
public class PulseEffect : MonoBehaviour
{
    [SerializeField] float pulseScale = 1.12f;
    [SerializeField] float pulseDuration = 0.75f; // 원래 크기<->최대 크기 사이를 오가는 데 걸리는 시간

    private Vector3 baseScale;
    private Coroutine pulseRoutine;

    public static PulseEffect GetOrAdd(GameObject go)
    {
        return go.GetComponent<PulseEffect>() ?? go.AddComponent<PulseEffect>();
    }

    public void StartPulse()
    {
        if (pulseRoutine != null) return;

        baseScale = transform.localScale;
        pulseRoutine = StartCoroutine(PulseRoutine());
    }

    public void StopPulse()
    {
        if (pulseRoutine != null)
        {
            StopCoroutine(pulseRoutine);
            pulseRoutine = null;
        }
        transform.localScale = baseScale;
    }

    IEnumerator PulseRoutine()
    {
        Vector3 big = baseScale * pulseScale;

        while (true)
        {
            yield return ScaleTo(big);
            yield return ScaleTo(baseScale);
        }
    }

    IEnumerator ScaleTo(Vector3 target)
    {
        Vector3 start = transform.localScale;
        float half = pulseDuration * 0.5f;

        // Time.timeScale이 0이어도(옵션창 등) 튜토리얼 연출은 그대로 재생되도록 unscaled 시간 사용
        float t = 0f;
        while (t < half)
        {
            t += Time.unscaledDeltaTime;
            transform.localScale = Vector3.Lerp(start, target, t / half);
            yield return null;
        }
        transform.localScale = target;
    }
}
