using UnityEngine;

// '8비트 선글라스' 오브젝트에 붙는 클릭 스크립트.
// 3년차 가을(11일차) 챕터에서 반짝이기(펄스) 시작한 뒤에만 실제로 클릭이 먹힌다 -
// 그 전에는 StoryChapterManager가 이 오브젝트의 콜라이더를 꺼둔다.
public class SunglassesClickable : MonoBehaviour
{
    private void OnMouseDown()
    {
        if (UiGuard.IsPointerOverUI()) return;

        StoryChapterManager.instance?.OnSunglassesClicked();
    }
}
