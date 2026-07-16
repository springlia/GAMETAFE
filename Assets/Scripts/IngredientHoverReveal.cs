using System.Collections.Generic;
using UnityEngine;

// 재료 용기(과일바구니, 시럽병 등)에 마우스를 올리면 연결된 재료 오브젝트들을 보여주고,
// 마우스가 벗어나면 다시 숨긴다. 대상 오브젝트들은 평소에는 꺼져있다.
//
// OnMouseEnter/Exit(카메라 레이캐스트 기반) 대신 트랜스폼 기준 world AABB를 매 프레임
// 새로 계산해서 검사한다. 레이캐스트 방식은 재료가 나타나는 순간 그 재료의 클릭용
// 콜라이더가 마우스 위치를 가로막아 "마우스가 벗어남"으로 잘못 판정되어 깜빡이는 문제가 있었다.
//
// 또한 재료가 보이는 동안에는 이 용기 자신의 콜라이더를 꺼서, 겹친 상태에서 재료를 클릭했을 때
// 용기 콜라이더가 클릭을 가로채 재료 쪽 OnMouseDown이 씹히는 문제도 함께 막는다.
public class IngredientHoverReveal : MonoBehaviour
{
    [Tooltip("마우스를 올렸을 때 보여줄 재료 오브젝트들")]
    [SerializeField] GameObject[] targets;

    private Collider2D hoverCollider;
    private BoxCollider2D hoverBox;
    private bool isHovering;

    void Awake()
    {
        hoverCollider = GetComponent<Collider2D>();
        hoverBox = hoverCollider as BoxCollider2D;

        // 콜라이더 크기를 스프라이트의 실제 크기에 맞춰 다시 계산한다.
        // Simple 모드 SpriteRenderer는 m_Size가 렌더링에 쓰이지 않아, 콜라이더를 그 값
        // 그대로 만들면(과거에 그렇게 만들었음) 실제 그림 크기와 어긋날 수 있었다.
        var sr = GetComponent<SpriteRenderer>();
        if (hoverBox != null && sr != null && sr.sprite != null)
        {
            hoverBox.size = sr.sprite.bounds.size;
            hoverBox.offset = sr.sprite.bounds.center;
        }

        SetVisible(false);
    }

    void Update()
    {
        if (hoverBox == null || Camera.main == null) return;

        // 호버 중에는 이 콜라이더를 비활성화하므로(아래) Collider2D.bounds에 의존하면
        // 비활성 상태에서 값이 어긋날 수 있다. 대신 트랜스폼 기준으로 매 프레임 직접
        // world AABB를 계산해 콜라이더의 enabled 상태와 무관하게 항상 정확히 판정한다.
        // Z축은 비교하지 않는다 — 2D 오브젝트는 콜라이더의 z위치가 카메라가 보는
        // 평면과 다를 수 있어 Z까지 비교하면 항상 실패할 수 있다.
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector3 worldCenter = transform.TransformPoint(hoverBox.offset);
        Vector3 lossyScale = transform.lossyScale;
        float halfX = hoverBox.size.x * Mathf.Abs(lossyScale.x) * 0.5f;
        float halfY = hoverBox.size.y * Mathf.Abs(lossyScale.y) * 0.5f;

        bool hoveringNow = mouseWorldPos.x >= worldCenter.x - halfX && mouseWorldPos.x <= worldCenter.x + halfX
                         && mouseWorldPos.y >= worldCenter.y - halfY && mouseWorldPos.y <= worldCenter.y + halfY;

        if (hoveringNow == isHovering) return;

        isHovering = hoveringNow;
        SetVisible(isHovering);

        // 재료가 보이는 동안은 용기 콜라이더가 재료 클릭을 가로막지 않도록 비활성화
        hoverCollider.enabled = !isHovering;
    }

    void SetVisible(bool visible)
    {
        if (targets == null) return;

        foreach (var target in targets)
        {
            if (target != null)
            {
                target.SetActive(visible);
            }
        }
    }

    // 이 용기가 보여주는 재료가 하나라도 잠겨 있으면 용기 자체도 화면에서 숨긴다.
    // GameManager.RefreshIngredientLocks()에서 해금 상태가 바뀔 때마다 호출된다.
    public void RefreshLockState()
    {
        bool allUnlocked = true;

        if (targets != null && GameManager.instance != null)
        {
            foreach (var target in targets)
            {
                if (target == null) continue;

                var ingredient = target.GetComponent<Ingredient>();
                if (ingredient != null && !GameManager.instance.IsIngredientUnlocked(ingredient.ingredientType))
                {
                    allUnlocked = false;
                    break;
                }
            }
        }

        gameObject.SetActive(allUnlocked);
    }

    // 이 용기에 묶인 재료들을 집합에 추가한다.
    // GameManager.RefreshIngredientLocks()가 "용기에 묶인 재료는 해금되어도 항상 보이면 안 되고
    // 호버할 때만 보여야 한다"는 것을 판단하기 위해 사용한다.
    public void CollectTargets(HashSet<GameObject> set)
    {
        if (targets == null) return;

        foreach (var target in targets)
        {
            if (target != null) set.Add(target);
        }
    }
}
