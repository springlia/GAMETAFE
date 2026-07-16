using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 튜토리얼 스포트라이트 연출.
// 지정된 대상(들) 주변만 밝게 남기고 나머지 화면을 어둡게 덮는다.
// 밝은 구멍 안의 대상은 PulseEffect로 커졌다 작아졌다를 반복해서 "여기를 눌러야 한다"를
// 직관적으로 보여준다.
// 이미지 에셋/셰이더 없이, 대상이 바뀔 때(매 프레임이 아님)만 방사형 그라데이션
// 텍스처를 코드로 생성해서 화면 전체를 덮는 UI Image에 씌운다.
//
// UI Image를 쓰는 이유: alphaHitTestMinimumThreshold를 설정하면 알파가 낮은
// 영역(대상 주변의 "구멍")의 클릭은 아래 오브젝트로 그대로 통과되고, 어두운
// 영역의 클릭만 막힌다. RawImage에는 이 기능이 없다.
//
// 월드 스프라이트(재료, 냉장고 문 등)의 OnMouseDown 클릭은 UI 레이캐스트와
// 별개 시스템이라 이 오버레이가 자동으로 막아주지 못한다. 그 쪽 제한은
// TutorialManager.IsIngredientAllowed()가 담당한다.
public class TutorialSpotlight : MonoBehaviour
{
    public static TutorialSpotlight instance;

    [SerializeField] Image overlayImage;

    [Header("연출 설정")]
    [SerializeField] int textureWidth = 480;
    [SerializeField] int textureHeight = 270;
    [SerializeField] float maxDarkAlpha = 0.8f;     // 어두운 영역의 최대 알파(클수록 더 어두워짐)
    [SerializeField] float edgePadding = 30f;       // 대상 bounds에 더해줄 여유(px)
    [SerializeField] float fallbackRadius = 90f;    // bounds를 구할 수 없을 때 기본 반지름(px)
    [SerializeField] float softness = 140f;         // 밝은 구멍 -> 완전히 어두운 구간까지의 폭(px)

    // 지금 밝게 뚫려서 커졌다 작아졌다 펄스 중인 대상들 - 다음 Highlight/CoverAll/Clear 때 멈춰줘야 한다
    private readonly List<Transform> pulsingTargets = new List<Transform>();

    void Awake()
    {
        instance = this;
        if (overlayImage != null) overlayImage.gameObject.SetActive(false);
    }

    public void Highlight(params Transform[] targets)
    {
        if (overlayImage == null || targets == null || targets.Length == 0)
        {
            Clear();
            return;
        }

        var holes = new List<(Vector2 center, float radius)>();
        foreach (var t in targets)
        {
            if (t == null) continue;
            holes.Add((ScreenPositionOf(t), ScreenRadiusOf(t) + edgePadding));
        }

        if (holes.Count == 0)
        {
            Clear();
            return;
        }

        overlayImage.sprite = BuildSpotlightSprite(holes);
        overlayImage.color = Color.white;
        overlayImage.raycastTarget = true;
        overlayImage.alphaHitTestMinimumThreshold = 0.1f;
        overlayImage.gameObject.SetActive(true);

        StopPulsing();
        foreach (var t in targets)
        {
            if (t == null) continue;
            PulseEffect.GetOrAdd(t.gameObject).StartPulse();
            pulsingTargets.Add(t);
        }
    }

    // 구멍(밝은 영역) 없이 화면 전체를 어둡게 덮는다 - 대사를 보여주는 동안 아무 오브젝트도
    // 클릭할 수 없게 막을 때 사용한다(TutorialManager.PlayLinesRoutine).
    public void CoverAll()
    {
        if (overlayImage == null) return;

        StopPulsing();

        overlayImage.sprite = BuildSpotlightSprite(new List<(Vector2 center, float radius)>());
        overlayImage.color = Color.white;
        overlayImage.raycastTarget = true;
        overlayImage.alphaHitTestMinimumThreshold = 0.1f;
        overlayImage.gameObject.SetActive(true);
    }

    public void Clear()
    {
        StopPulsing();
        if (overlayImage != null) overlayImage.gameObject.SetActive(false);
    }

    void StopPulsing()
    {
        foreach (var t in pulsingTargets)
        {
            if (t == null) continue;
            PulseEffect.GetOrAdd(t.gameObject).StopPulse();
        }
        pulsingTargets.Clear();
    }

    // -------------------------------------------------------
    // 화면 좌표 / 반지름 계산
    // -------------------------------------------------------
    Vector2 ScreenPositionOf(Transform t)
    {
        var rect = t as RectTransform;
        if (rect != null)
            return RectTransformUtility.WorldToScreenPoint(null, rect.position);

        if (Camera.main != null)
            return Camera.main.WorldToScreenPoint(t.position);

        return Vector2.zero;
    }

    float ScreenRadiusOf(Transform t)
    {
        var rect = t as RectTransform;
        if (rect != null)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);

            Vector2 center = ScreenPositionOf(t);
            float maxDist = fallbackRadius;
            foreach (var c in corners)
            {
                Vector2 sp = RectTransformUtility.WorldToScreenPoint(null, c);
                maxDist = Mathf.Max(maxDist, Vector2.Distance(center, sp));
            }
            return maxDist;
        }

        var sr = t.GetComponent<SpriteRenderer>();
        if (sr != null && sr.sprite != null && Camera.main != null)
        {
            Bounds b = sr.bounds;
            // 비활성 오브젝트는 bounds가 유효하지 않을 수 있으므로 스프라이트 크기로 추정
            if (b.size.sqrMagnitude <= 0.0001f)
            {
                Vector2 s = sr.sprite.bounds.size;
                b = new Bounds(t.position, new Vector3(s.x * t.lossyScale.x, s.y * t.lossyScale.y, 0));
            }

            Vector2 center = ScreenPositionOf(t);
            Vector3[] corners =
            {
                new Vector3(b.min.x, b.min.y, b.center.z),
                new Vector3(b.min.x, b.max.y, b.center.z),
                new Vector3(b.max.x, b.min.y, b.center.z),
                new Vector3(b.max.x, b.max.y, b.center.z),
            };

            float maxDist = fallbackRadius;
            foreach (var c in corners)
            {
                Vector2 sp = Camera.main.WorldToScreenPoint(c);
                maxDist = Mathf.Max(maxDist, Vector2.Distance(center, sp));
            }
            return maxDist;
        }

        return fallbackRadius;
    }

    // -------------------------------------------------------
    // 방사형 그라데이션 텍스처 생성
    // -------------------------------------------------------
    Sprite BuildSpotlightSprite(List<(Vector2 center, float radius)> holes)
    {
        var tex = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float scaleX = (float)Screen.width / textureWidth;
        float scaleY = (float)Screen.height / textureHeight;

        var pixels = new Color32[textureWidth * textureHeight];

        for (int y = 0; y < textureHeight; y++)
        {
            for (int x = 0; x < textureWidth; x++)
            {
                Vector2 screenPos = new Vector2(x * scaleX, y * scaleY);

                float nearest = float.MaxValue;
                foreach (var hole in holes)
                {
                    float dist = Vector2.Distance(screenPos, hole.center) - hole.radius;
                    if (dist < nearest) nearest = dist;
                }

                float t = Mathf.Clamp01(nearest / softness);
                float alpha = Mathf.SmoothStep(0f, maxDarkAlpha, t);

                pixels[y * textureWidth + x] = new Color32(0, 0, 0, (byte)(alpha * 255));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false);

        return Sprite.Create(tex, new Rect(0, 0, textureWidth, textureHeight), new Vector2(0.5f, 0.5f));
    }
}
