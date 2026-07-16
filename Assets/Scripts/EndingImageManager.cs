using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 3년차의 특정 특별손님(김챈이2/낭만2/구름서일/봄리아2/아커2/한양갱2/홍차현2)이
// 주문을 완료한 직후, 그 손님 전용 엔딩 이미지를 화면 전체에 잠깐 띄운다.
// 서서히 밝아지며 나타나고, 클릭하면 서서히 사라지며 원래 게임 화면으로 돌아온다.
//
// 이 오브젝트는 UI Canvas 위의 Image라서 OnMouseDown이 동작하지 않는다.
// 대신 IPointerClickHandler로 UI 클릭 이벤트를 받는다(RecipeBookManager와 동일한 방식).
public class EndingImageManager : MonoBehaviour, IPointerClickHandler
{
    public static EndingImageManager instance;

    [Serializable]
    class CustomerEnding
    {
        public CustomerSO customer;
        public Sprite image;
    }

    [SerializeField] CanvasGroup panelGroup;
    [SerializeField] Image endingImage;
    [SerializeField] float fadeDuration = 0.8f;

    [Header("손님별 엔딩 이미지")]
    [SerializeField] List<CustomerEnding> endings = new List<CustomerEnding>();

    private Dictionary<CustomerSO, Sprite> lookup;
    private Coroutine fadeRoutine;
    private Action onDismissed;
    private bool isShowing;

    void Awake()
    {
        instance = this;

        lookup = new Dictionary<CustomerSO, Sprite>();
        foreach (var entry in endings)
        {
            if (entry.customer != null && entry.image != null)
                lookup[entry.customer] = entry.image;
        }

        if (panelGroup != null)
        {
            panelGroup.alpha = 0f;
            panelGroup.gameObject.SetActive(false);
        }
    }

    // customer에 연결된 엔딩 이미지가 있으면 서서히 띄우고 true를 반환한다.
    // 이미지를 클릭해서 닫으면 onDismissedCallback이 호출된다.
    public bool TryShow(CustomerSO customer, Action onDismissedCallback)
    {
        if (customer == null || panelGroup == null || endingImage == null) return false;
        if (!lookup.TryGetValue(customer, out Sprite sprite)) return false;

        onDismissed = onDismissedCallback;
        endingImage.sprite = sprite;

        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        panelGroup.gameObject.SetActive(true);
        isShowing = true;
        fadeRoutine = StartCoroutine(Fade(0f, 1f));

        return true;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!isShowing) return;

        isShowing = false;

        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeOutThenDismiss());
    }

    IEnumerator FadeOutThenDismiss()
    {
        yield return Fade(panelGroup.alpha, 0f);

        panelGroup.gameObject.SetActive(false);

        var callback = onDismissed;
        onDismissed = null;
        callback?.Invoke();
    }

    IEnumerator Fade(float from, float to)
    {
        float t = 0f;
        panelGroup.alpha = from;

        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            panelGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / fadeDuration));
            yield return null;
        }

        panelGroup.alpha = to;
    }
}
