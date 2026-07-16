using UnityEngine;
using UnityEngine.EventSystems;

// Trash(개수대) 오브젝트에 붙여서 사용
// 클릭 시 GameManager.ResetDrink()로 제작 중이던 음료를 버리고 TutorialManager에 알린다
//
// 씬의 "Trash" 오브젝트는 UI Button(Canvas 위)이라서 OnMouseDown이 동작하지 않습니다.
// IPointerClickHandler로 UI 클릭 이벤트를 직접 받습니다.
// (혹시 나중에 월드 스프라이트로 바뀌어 Collider2D를 쓰게 되더라도 OnMouseDown은 그대로 남겨둠)
public class TrashBin : MonoBehaviour, IPointerClickHandler
{
    public void OnPointerClick(PointerEventData eventData)
    {
        if (TutorialManager.instance != null && TutorialManager.instance.IsTrashBinLocked) return;

        Discard();
    }

    private void OnMouseDown()
    {
        if (UiGuard.IsPointerOverUI()) return;
        if (TutorialManager.instance != null && TutorialManager.instance.IsTrashBinLocked) return;

        Discard();
    }

    void Discard()
    {
        // 기존 GameManager의 버리기 로직 호출
        GameManager.instance.ResetDrink();

        SfxManager.instance?.PlaySinkWater();

        // 튜토리얼 알림
        TutorialManager.instance?.OnDrinkTrashed();

        Debug.Log("[Trash] drink discarded");
    }
}

