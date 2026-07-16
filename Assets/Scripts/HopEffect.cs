using System.Collections;
using UnityEngine;

// 오브젝트가 위로 살짝 뛰었다가 원래 위치로 내려오는 "통통 튀는" 효과.
// 손님 표정이 바뀔 때처럼 대사에 맞춰 역동적으로 움직이는 연출에 사용한다.
// GetOrAdd(gameObject)로 가져오면 컴포넌트가 없어도 자동으로 붙여준다.
public class HopEffect : MonoBehaviour
{
    [SerializeField] float hopHeight = 0.15f;
    [SerializeField] float duration = 0.18f;

    private Vector3 basePosition;
    private Coroutine hopRoutine;

    void Awake()
    {
        basePosition = transform.localPosition;
    }

    public static HopEffect GetOrAdd(GameObject go)
    {
        return go.GetComponent<HopEffect>() ?? go.AddComponent<HopEffect>();
    }

    public void Play()
    {
        if (!isActiveAndEnabled) return;

        if (hopRoutine != null) StopCoroutine(hopRoutine);
        hopRoutine = StartCoroutine(HopRoutine());
    }

    IEnumerator HopRoutine()
    {
        Vector3 up = basePosition + Vector3.up * hopHeight;
        float half = duration * 0.5f;

        // 게임오버 등으로 Time.timeScale이 0이어도 피드백은 그대로 재생되도록 unscaled 시간 사용
        float t = 0f;
        while (t < half)
        {
            t += Time.unscaledDeltaTime;
            transform.localPosition = Vector3.Lerp(basePosition, up, t / half);
            yield return null;
        }

        t = 0f;
        while (t < half)
        {
            t += Time.unscaledDeltaTime;
            transform.localPosition = Vector3.Lerp(up, basePosition, t / half);
            yield return null;
        }

        transform.localPosition = basePosition;
        hopRoutine = null;
    }
}
