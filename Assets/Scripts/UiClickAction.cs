using System;
using UnityEngine;
using UnityEngine.EventSystems;

// UI(Canvas) 오브젝트는 OnMouseDown이 동작하지 않으므로, 클릭 시 실행할 동작을
// 코드에서 동적으로 붙일 때 쓰는 범용 릴레이. SettingsManager가 Done/Quit 버튼에
// 런타임으로 추가해서 사용한다.
public class UiClickAction : MonoBehaviour, IPointerClickHandler
{
    public Action onClick;

    public void OnPointerClick(PointerEventData eventData) => onClick?.Invoke();
}
