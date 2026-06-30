using UnityEngine;

// Trash(개수대) 오브젝트에 붙여서 사용
// 클릭 또는 드래그로 음료를 버릴 때 TutorialManager에 알린다
public class TrashBin : MonoBehaviour
{
    private void OnMouseDown()
    {
        // 기존 GameManager의 버리기 로직 호출
        GameManager.instance.ResetDrink();

        // 튜토리얼 알림
        TutorialManager.instance?.OnDrinkTrashed();

        Debug.Log("[Trash] drink discarded");
    }
}
