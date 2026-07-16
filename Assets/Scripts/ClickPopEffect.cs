using System.Collections;
using UnityEngine;

// 클릭했을 때 오브젝트가 살짝 커졌다가 원래 크기로 돌아오는 "팝" 피드백 효과.
// 팻말/레시피북/재료/음료 등 클릭 가능한 오브젝트에서 Play()를 호출해서 사용한다.
// GetOrAdd(gameObject)로 가져오면 컴포넌트가 없어도 자동으로 붙여준다.
public class ClickPopEffect : MonoBehaviour
{
    [SerializeField] float scaleMultiplier = 1.15f;
    [SerializeField] float duration = 0.12f;

    private Vector3 baseScale;
    private Coroutine popRoutine;

    void Awake()
    {
        baseScale = transform.localScale;
    }

    public static ClickPopEffect GetOrAdd(GameObject go)
    {
        return go.GetComponent<ClickPopEffect>() ?? go.AddComponent<ClickPopEffect>();
    }

    public void Play()
    {
        if (!isActiveAndEnabled) return;

        if (popRoutine != null) StopCoroutine(popRoutine);
        popRoutine = StartCoroutine(PopRoutine());
    }

    IEnumerator PopRoutine()
    {
        Vector3 target = baseScale * scaleMultiplier;
        float half = duration * 0.5f;

        // 게임오버 등으로 Time.timeScale이 0이어도 피드백은 그대로 재생되도록 unscaled 시간 사용
        float t = 0f;
        while (t < half)
        {
            t += Time.unscaledDeltaTime;
            transform.localScale = Vector3.Lerp(baseScale, target, t / half);
            yield return null;
        }

        t = 0f;
        while (t < half)
        {
            t += Time.unscaledDeltaTime;
            transform.localScale = Vector3.Lerp(target, baseScale, t / half);
            yield return null;
        }

        transform.localScale = baseScale;
        popRoutine = null;
    }
}
