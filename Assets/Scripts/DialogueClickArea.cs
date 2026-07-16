using UnityEngine;
using UnityEngine.EventSystems;

// 손님 대사 패널(Text Panel)에 붙이는 스크립트.
// 대사가 타이핑되는 중에 이 영역을 클릭하면 즉시 전체 텍스트를 보여준다.
//
// [중요] UI Canvas 위의 Image라서 OnMouseDown이 동작하지 않는다.
// 대신 IPointerClickHandler로 UI 클릭 이벤트를 받는다(RecipeBookManager와 동일한 방식).
public class DialogueClickArea : MonoBehaviour, IPointerClickHandler
{
    public void OnPointerClick(PointerEventData eventData)
    {
        DialogueManager.instance?.OnDialogueAreaClicked();
    }
}
