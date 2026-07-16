using System.Collections;
using UnityEngine;

// 클릭했을 때 살짝 눌리듯 작아졌다가 원래 크기로 돌아오는 효과.
// Message Bubble처럼 클릭을 유도/확인시켜주는 UI에 사용한다.
public class PunchScaleEffect : MonoBehaviour
{
    [SerializeField] float punchScale = 0.95f; // 1보다 작으면 눌리는 느낌, 크면 커지는 느낌
    [SerializeField] float duration = 0.16f;

    private Vector3 baseScale;
    private Coroutine punchRoutine;

    void Awake()
    {
        baseScale = transform.localScale;
    }

    public static PunchScaleEffect GetOrAdd(GameObject go)
    {
        return go.GetComponent<PunchScaleEffect>() ?? go.AddComponent<PunchScaleEffect>();
    }

    public void Play()
    {
        if (!isActiveAndEnabled) return;

        if (punchRoutine != null) StopCoroutine(punchRoutine);
        punchRoutine = StartCoroutine(PunchRoutine());
    }

    IEnumerator PunchRoutine()
    {
        Vector3 pressed = baseScale * punchScale;
        float half = duration * 0.5f;

        // 게임오버/옵션창 등으로 Time.timeScale이 0이어도 클릭 피드백은 그대로 재생되도록 unscaled 시간 사용
        float t = 0f;
        while (t < half)
        {
            t += Time.unscaledDeltaTime;
            transform.localScale = Vector3.Lerp(baseScale, pressed, t / half);
            yield return null;
        }

        t = 0f;
        while (t < half)
        {
            t += Time.unscaledDeltaTime;
            transform.localScale = Vector3.Lerp(pressed, baseScale, t / half);
            yield return null;
        }

        transform.localScale = baseScale;
        punchRoutine = null;
    }
}
