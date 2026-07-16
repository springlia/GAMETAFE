using UnityEngine;

// In1~In4 슬롯(재료 미리보기 자리)에 붙여서 사용.
// 클릭하면 그 자리에 들어있는 재료가 빠진다(재료가 없는 빈 칸이면 아무 일도 없음).
public class IngredientSlotClickable : MonoBehaviour
{
    [SerializeField] int slotIndex;

    void Awake()
    {
        // 씬에 콜라이더가 없으면(런타임 추가 방식) 스프라이트 크기에 맞춰 하나 붙여준다
        if (GetComponent<Collider2D>() == null)
        {
            var box = gameObject.AddComponent<BoxCollider2D>();
            box.isTrigger = true;

            var sr = GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null) box.size = sr.sprite.bounds.size;
        }
    }

    void OnMouseDown()
    {
        if (UiGuard.IsPointerOverUI()) return;

        GameManager.instance.RemoveIngredientAt(slotIndex);
        SfxManager.instance?.PlayIngredientRemove();
    }
}
