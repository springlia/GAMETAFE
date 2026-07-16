using UnityEngine;

// 로비 화면 전용 숨김 단축키. Shift+R을 누르면 확인 팝업을 띄우고, 예를 누르면
// 저장된 진행 상황(날짜/게이지)을 전부 지운다.
// 빌드에서도 저장 데이터를 초기화할 방법이 필요해서 만든 특수 코드.
public class SaveResetHotkey : MonoBehaviour
{
    [SerializeField] GameObject confirmPanel;
    [SerializeField] GameObject yesButton;
    [SerializeField] GameObject noButton;

    void Awake()
    {
        if (confirmPanel != null) confirmPanel.SetActive(false);

        AttachClick(yesButton, OnClickYes);
        AttachClick(noButton, OnClickNo);
    }

    void Update()
    {
        bool shiftHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        if (shiftHeld && Input.GetKeyDown(KeyCode.R))
        {
            if (confirmPanel != null) confirmPanel.SetActive(true);
        }
    }

    void OnClickYes()
    {
        SatisfactionManager.DeleteSave();
        Debug.Log("[SaveResetHotkey] 저장된 진행 상황을 초기화했습니다.");

        if (confirmPanel != null) confirmPanel.SetActive(false);
    }

    void OnClickNo()
    {
        if (confirmPanel != null) confirmPanel.SetActive(false);
    }

    void AttachClick(GameObject go, System.Action action)
    {
        if (go == null) return;

        var relay = go.GetComponent<UiClickAction>();
        if (relay == null) relay = go.AddComponent<UiClickAction>();
        relay.onClick = action;
    }
}
