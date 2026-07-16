using UnityEngine;
using UnityEngine.SceneManagement;

// 로비(타이틀) 화면. Start Btn으로 본편 씬 이동, Option Btn으로 설정창(BGM/효과음/영상 볼륨)을
// 열고, Exit Btn으로 게임을 종료한다.
public class LobbyManager : MonoBehaviour
{
    [SerializeField] GameObject startButton;
    [SerializeField] GameObject optionButton;
    [SerializeField] GameObject exitButton;
    [SerializeField] string gameSceneName = "Making Drink";

    void Awake()
    {
        AttachClick(startButton, OnClickStart);
        AttachClick(optionButton, OnClickOption);
        AttachClick(exitButton, OnClickExit);
    }

    void OnClickStart()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    void OnClickOption()
    {
        SettingsManager.instance?.OnClickOpenOptions();
    }

    void OnClickExit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void AttachClick(GameObject go, System.Action action)
    {
        if (go == null) return;

        var relay = go.GetComponent<UiClickAction>();
        if (relay == null) relay = go.AddComponent<UiClickAction>();
        relay.onClick = action;
    }
}
