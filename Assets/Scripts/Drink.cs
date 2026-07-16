using UnityEngine;

public class Drink : MonoBehaviour
{
    SpriteRenderer sr;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    private void OnMouseDown()
    {
        if (UiGuard.IsPointerOverUI()) return;

        // 완성된 음료가 없으면(빈 컵/빈 화면) 클릭해도 아무 반응이 없어야 한다 (issue #2)
        if (sr == null || sr.sprite == null)
            return;

        ClickPopEffect.GetOrAdd(gameObject).Play();

        GameManager.instance.CheckCustomerOrder();
    }
}
