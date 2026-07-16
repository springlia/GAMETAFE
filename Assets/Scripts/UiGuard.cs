using UnityEngine.EventSystems;

// 월드 오브젝트의 OnMouseDown(Physics2D 기반)은 화면을 덮고 있는 UI(레시피북 등)와
// 무관하게 항상 발동한다 - UI 위를 클릭해도 그 뒤에 있는 월드 오브젝트가 같이 눌리는
// 문제가 있었다(레시피북에서 레시피를 눌렀는데 뒤의 개수대도 같이 눌리는 버그).
// 월드 오브젝트의 OnMouseDown 맨 앞에서 이걸로 막는다.
public static class UiGuard
{
    public static bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
