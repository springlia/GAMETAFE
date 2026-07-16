using UnityEngine;
using UnityEngine.EventSystems;

// 비하인드 갤러리 그리드의 썸네일 한 칸에 붙는 스크립트. 클릭하면 상세 보기를 연다.
public class BehindGalleryItem : MonoBehaviour, IPointerClickHandler
{
    private BehindGalleryUI.BehindEntry entry;
    private System.Action<BehindGalleryUI.BehindEntry> onClick;

    public void Setup(BehindGalleryUI.BehindEntry entry, System.Action<BehindGalleryUI.BehindEntry> onClick)
    {
        this.entry = entry;
        this.onClick = onClick;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        onClick?.Invoke(entry);
    }
}
