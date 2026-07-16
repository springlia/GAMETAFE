using UnityEngine;

// 냉장고/냉동고 문에 붙이는 스크립트.
// 문 위에 마우스를 올리면 닫힌 문(이 오브젝트의 SpriteRenderer)은 숨기고 열린 문 이미지를 보여주며,
// 문 안쪽 재료들을 담은 컨테이너를 활성화한다. 마우스가 벗어나면 다시 닫힌다.
//
// [중요] 재료 자체의 활성/비활성은 GameManager.RefreshIngredientLocks()가 해금 여부에 따라
// 별도로 관리한다. 이 스크립트는 재료 오브젝트를 직접 켜고 끄지 않고,
// 그 재료들을 담은 부모 컨테이너(contentsContainer)만 켜고 끈다.
// 그래야 "문이 열려있어도 아직 해금 안 된 재료는 안 보임" 이 자연스럽게 유지된다.
//
// OnMouseEnter/Exit(카메라 레이캐스트 기반) 대신 이 콜라이더의 bounds(Awake 시점에 캐시)로
// 매 프레임 검사한다. 문이 열려 안쪽 재료(각자 클릭용 콜라이더를 가짐)가 보이는 순간, 그
// 콜라이더가 문의 콜라이더와 겹쳐 레이캐스트가 엉뚱한 결과를 반환해 깜빡이거나 재료 클릭이
// 씹히는 문제가 있었다. 문이 열려있는 동안은 문 자신의 콜라이더를 꺼서 안쪽 재료 클릭을
// 가로막지 않게 한다.
public class FridgeDoor : MonoBehaviour
{
    [Tooltip("열린 문 이미지. 아직 이미지 파일이 없다면 비워둬도 된다")]
    [SerializeField] SpriteRenderer openDoorRenderer;

    [Tooltip("문 안쪽 재료들을 담은 부모 오브젝트")]
    [SerializeField] GameObject contentsContainer;

    private SpriteRenderer closedDoorRenderer;
    private Collider2D doorCollider;
    private Bounds doorBounds;
    private bool isOpen;

    void Awake()
    {
        closedDoorRenderer = GetComponent<SpriteRenderer>();
        doorCollider = GetComponent<Collider2D>();
        if (doorCollider != null) doorBounds = doorCollider.bounds;

        SetOpen(false);
    }

    void Update()
    {
        if (doorCollider == null || Camera.main == null) return;

        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0;
        bool hoveringNow = doorBounds.Contains(mouseWorldPos);

        if (hoveringNow == isOpen) return;

        SetOpen(hoveringNow);
    }

    void SetOpen(bool open)
    {
        isOpen = open;

        if (closedDoorRenderer != null) closedDoorRenderer.enabled = !open;
        if (openDoorRenderer != null) openDoorRenderer.gameObject.SetActive(open);
        if (contentsContainer != null) contentsContainer.SetActive(open);

        // 열려있는 동안은 문 콜라이더가 안쪽 재료의 클릭을 가로막지 않도록 비활성화
        if (doorCollider != null) doorCollider.enabled = !open;

        if (open) TutorialManager.instance?.OnFridgeDoorOpened();
    }
}
