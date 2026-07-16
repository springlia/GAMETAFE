using UnityEngine;

// -------------------------------------------------------
// 팻말(Open Panel) 오브젝트에 붙이는 스크립트.
//
// [필수] 이 스크립트를 붙인 오브젝트에는 Collider2D(BoxCollider2D 등)가
// 반드시 있어야 OnMouseDown이 동작합니다. 재료 오브젝트(오렌지 등)에 붙어있는
// Ingredient.cs와 완전히 같은 방식입니다.
//
// 씬 계층에서 "Open Panel" 오브젝트를 선택 -> Add Component ->
// 1) Box Collider 2D
// 2) Sign Clickable (이 스크립트)
// 순서로 추가해주세요.
// -------------------------------------------------------
public class SignClickable : MonoBehaviour
{
    private void OnMouseDown()
    {
        if (UiGuard.IsPointerOverUI()) return;

        DayManager.instance?.OnClickSign();

        ClickPopEffect.GetOrAdd(gameObject).Play();
        SfxManager.instance?.PlaySignClick();
    }
}
