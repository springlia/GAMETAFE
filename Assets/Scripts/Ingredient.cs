using UnityEngine;

public class Ingredient : MonoBehaviour
{
    public IngredientType ingredientType;

    [Tooltip("선택된 재료 슬롯(In1~In4)에 표시할 아이콘. 비워두면 이 오브젝트의 현재 스프라이트를 그대로 사용한다")]
    public Sprite iconSprite;

    private void OnMouseDown()
    {
        if (UiGuard.IsPointerOverUI()) return;

        Sprite selectedSprite = iconSprite != null ? iconSprite : GetComponent<SpriteRenderer>().sprite;
        GameManager.instance.AddIngredient(ingredientType, selectedSprite);

        ClickPopEffect.GetOrAdd(gameObject).Play();
        SfxManager.instance?.PlayIngredientSfx(ingredientType);
    }
}
