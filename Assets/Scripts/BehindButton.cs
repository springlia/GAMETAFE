using UnityEngine;
using UnityEngine.UI;

// 로비의 '비하인드' 버튼.
// 저장된 누적 만족도가 기준치 이상이면 활성 스프라이트로 바뀌고 클릭 시 갤러리가 열리며,
// 기준치 미만이면 비활성 스프라이트로 표시되고 클릭해도 안내 말풍선만 뜬다.
//
// 기준 누적 만족도는 BehindUnlockConfig.Threshold 하나로 관리한다(임시값 1000).
public class BehindButton : MonoBehaviour
{
    [SerializeField] Image buttonImage;
    [SerializeField] Sprite unlockedSprite;   // 비하인드 버튼
    [SerializeField] Sprite lockedSprite;     // 비활성화 비하인드 버튼
    [SerializeField] BehindGalleryUI galleryUI;
    [SerializeField] BehindLockedTooltip lockedTooltip;

    public bool IsUnlocked { get; private set; }

    void Awake()
    {
        RefreshUnlockState();

        var relay = gameObject.GetComponent<UiClickAction>();
        if (relay == null) relay = gameObject.AddComponent<UiClickAction>();
        relay.onClick = OnClick;
    }

    // 저장된 누적 만족도를 다시 읽어서 잠금 상태/스프라이트를 갱신한다.
    // 씬을 새로 불러오지 않아도(예: 디버그 커맨드로 값을 바꾼 직후) 바로 반영하기 위해 공개해둠.
    public void RefreshUnlockState()
    {
        var (_, _, totalSatisfaction) = SatisfactionManager.LoadProgress();
        IsUnlocked = totalSatisfaction >= BehindUnlockConfig.Threshold;

        if (buttonImage != null)
            buttonImage.sprite = IsUnlocked ? unlockedSprite : lockedSprite;
    }

    void OnClick()
    {
        if (IsUnlocked)
        {
            galleryUI?.Open();
        }
        else
        {
            lockedTooltip?.Show($"누적 만족도 {BehindUnlockConfig.Threshold} 이상을 달성하면 볼 수 있습니다.");
        }
    }
}
