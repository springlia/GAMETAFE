using UnityEngine;
using UnityEngine.UI;

// Esc로 여닫는 설정창(Option 패널).
// 배경음악/효과음 볼륨 조절, 게임 종료, 설정 저장(+게임 일시정지)을 담당한다.
public class SettingsManager : MonoBehaviour
{
    public static SettingsManager instance;

    [SerializeField] GameObject optionPanel;
    [SerializeField] Slider bgmVolumeSlider;
    [SerializeField] Slider sfxVolumeSlider;
    [SerializeField] Slider videoVolumeSlider;
    [SerializeField] GameObject doneButton;
    [SerializeField] GameObject quitButton;

    [Header("종료 확인 팝업")]
    [SerializeField] GameObject quitPanel;
    [SerializeField] GameObject quitYesButton;
    [SerializeField] GameObject quitNoButton;

    [Header("효과음 볼륨 미리듣기 (실제 효과음이 없는 화면에서 슬라이더를 움직일 때 재생)")]
    [SerializeField] AudioClip previewSfxClip;

    [Header("영상 소리 테스트 (체크하면 BGM이 꺼지고 영상에서 딴 소리가 대신 재생됨)")]
    [SerializeField] Toggle videoTestToggle;
    [SerializeField] AudioClip previewVideoClip; // 영상에서 딴 소리(낭만에 대하여)

    private AudioSource previewSource;
    private AudioSource videoTestSource;

    const string KEY_BGM_VOLUME = "BgmVolume";
    const string KEY_SFX_VOLUME = "SfxVolume";
    const string KEY_VIDEO_VOLUME = "VideoVolume";
    const float DEFAULT_BGM_VOLUME = 0.6f;
    const float DEFAULT_SFX_VOLUME = 1f;
    const float DEFAULT_VIDEO_VOLUME = 0.6f;

    // MusicManager/SfxManager/StoryVideoManager처럼 SettingsManager보다 먼저 Awake()가
    // 실행될 수도 있는 매니저가(Unity는 서로 다른 스크립트의 Awake() 순서를 보장하지 않음)
    // SetMasterVolume 호출을 기다리지 않고 스스로 저장된 값을 읽어올 수 있도록 공개해둔다.
    public static float LoadBgmVolume() => PlayerPrefs.GetFloat(KEY_BGM_VOLUME, DEFAULT_BGM_VOLUME);
    public static float LoadSfxVolume() => PlayerPrefs.GetFloat(KEY_SFX_VOLUME, DEFAULT_SFX_VOLUME);
    public static float LoadVideoVolume() => PlayerPrefs.GetFloat(KEY_VIDEO_VOLUME, DEFAULT_VIDEO_VOLUME);

    private bool isOpen = false;
    private float previousTimeScale = 1f;

    void Awake()
    {
        instance = this;

        previewSource = gameObject.AddComponent<AudioSource>();
        previewSource.playOnAwake = false;

        videoTestSource = gameObject.AddComponent<AudioSource>();
        videoTestSource.playOnAwake = false;
        videoTestSource.loop = true;

        if (optionPanel != null) optionPanel.SetActive(false);
        if (quitPanel != null) quitPanel.SetActive(false);

        float bgmVolume = PlayerPrefs.GetFloat(KEY_BGM_VOLUME, DEFAULT_BGM_VOLUME);
        float sfxVolume = PlayerPrefs.GetFloat(KEY_SFX_VOLUME, DEFAULT_SFX_VOLUME);
        float videoVolume = PlayerPrefs.GetFloat(KEY_VIDEO_VOLUME, DEFAULT_VIDEO_VOLUME);

        if (bgmVolumeSlider != null)
        {
            bgmVolumeSlider.value = bgmVolume;
            bgmVolumeSlider.onValueChanged.AddListener(OnBgmVolumeChanged);
        }

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.value = sfxVolume;
            sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeChanged);
        }

        if (videoVolumeSlider != null)
        {
            videoVolumeSlider.value = videoVolume;
            videoVolumeSlider.onValueChanged.AddListener(OnVideoVolumeChanged);
        }

        if (videoTestToggle != null)
        {
            videoTestToggle.isOn = false;
            videoTestToggle.onValueChanged.AddListener(OnVideoTestToggled);
        }

        MusicManager.instance?.SetMasterVolume(bgmVolume);
        SfxManager.instance?.SetMasterVolume(sfxVolume);
        StoryVideoManager.instance?.SetMasterVolume(videoVolume);

        AttachClick(doneButton, OnClickDone);
        AttachClick(quitButton, OnClickOpenQuitPanel);
        AttachClick(quitYesButton, OnClickQuit);
        AttachClick(quitNoButton, OnClickCloseQuitPanel);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isOpen) Close(save: true);
            else Open();
        }
    }

    // Option Btn 클릭 시 호출 (로비 화면 등, Esc 키 대신 버튼으로 여는 경우)
    public void OnClickOpenOptions()
    {
        Open();
    }

    void Open()
    {
        // 게임오버 화면이 떠 있을 때는(이미 Time.timeScale=0) 설정창을 열지 않는다
        if (SatisfactionManager.instance != null && SatisfactionManager.instance.IsGameOver)
            return;

        isOpen = true;
        if (optionPanel != null) optionPanel.SetActive(true);

        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
    }

    // Done 버튼 클릭 시 호출 - 설정을 저장하고 게임으로 돌아간다
    public void OnClickDone()
    {
        Close(save: true);
    }

    void Close(bool save)
    {
        isOpen = false;
        if (optionPanel != null) optionPanel.SetActive(false);
        if (quitPanel != null) quitPanel.SetActive(false);

        // 소리 테스트를 켜둔 채로 닫으면 BGM이 안 돌아오므로 강제로 꺼준다
        // (Toggle.isOn을 바꾸면 OnVideoTestToggled(false)가 자동으로 호출된다)
        if (videoTestToggle != null && videoTestToggle.isOn) videoTestToggle.isOn = false;

        // 볼륨은 슬라이더가 바뀌는 순간마다 이미 PlayerPrefs에 기록해두므로(아래
        // OnXxxVolumeChanged 참고), 여기서는 디스크에 확실히 플러시만 해준다.
        if (save)
        {
            PlayerPrefs.Save();
        }

        Time.timeScale = previousTimeScale;
    }

    void OnBgmVolumeChanged(float value)
    {
        MusicManager.instance?.SetMasterVolume(value);
        PlayerPrefs.SetFloat(KEY_BGM_VOLUME, value);
    }

    void OnSfxVolumeChanged(float value)
    {
        SfxManager.instance?.SetMasterVolume(value);
        PlayPreview(previewSfxClip, value);
        PlayerPrefs.SetFloat(KEY_SFX_VOLUME, value);
    }

    void OnVideoVolumeChanged(float value)
    {
        StoryVideoManager.instance?.SetMasterVolume(value);

        // 소리 테스트 중이면 재생 중인 테스트 음악 볼륨도 실시간으로 같이 움직인다
        if (videoTestToggle != null && videoTestToggle.isOn && videoTestSource != null)
            videoTestSource.volume = value;

        PlayerPrefs.SetFloat(KEY_VIDEO_VOLUME, value);
    }

    // 옵션창을 닫지 않고(완료 버튼도, Esc도 안 누르고) 곧바로 게임을 종료하는 경우에도
    // 방금 조절한 볼륨이 디스크에 남도록 하는 안전장치
    void OnApplicationQuit()
    {
        PlayerPrefs.Save();
    }

    // "소리 테스트" 체크박스 - 켜면 BGM을 끄고 영상에서 딴 소리(낭만에 대하여)를 대신
    // 틀어서 영상 소리 슬라이더 값이 실제로 얼마나 크게 들리는지 확인할 수 있게 한다.
    // 끄면 다시 BGM으로 돌아온다.
    void OnVideoTestToggled(bool isOn)
    {
        if (isOn)
        {
            MusicManager.instance?.Pause();

            if (previewVideoClip != null && videoTestSource != null)
            {
                videoTestSource.clip = previewVideoClip;
                videoTestSource.volume = videoVolumeSlider != null ? videoVolumeSlider.value : DEFAULT_VIDEO_VOLUME;
                videoTestSource.Play();
            }
        }
        else
        {
            if (videoTestSource != null) videoTestSource.Stop();
            MusicManager.instance?.Resume();
        }
    }

    // 실제 효과음이 재생되고 있지 않은 화면(로비 등)에서도 슬라이더를 움직인 만큼
    // 소리 크기를 바로 확인할 수 있도록 샘플 효과음을 들려준다.
    void PlayPreview(AudioClip clip, float volume)
    {
        if (clip == null || previewSource == null) return;
        if (previewSource.isPlaying) return; // 드래그 중 겹쳐 재생되지 않도록 제한

        previewSource.PlayOneShot(clip, volume);
    }

    // Quit 버튼 클릭 시 호출 - 바로 끄지 않고 확인 팝업을 띄운다
    public void OnClickOpenQuitPanel()
    {
        if (quitPanel != null) quitPanel.SetActive(true);
    }

    // Quit Panel의 No 버튼 - 팝업을 닫고 옵션 화면으로 돌아간다
    public void OnClickCloseQuitPanel()
    {
        if (quitPanel != null) quitPanel.SetActive(false);
    }

    // Quit Panel의 Yes 버튼 - 실제로 게임을 종료한다
    public void OnClickQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // OnMouseDown이 안 되는 UI 오브젝트에 런타임으로 클릭 리스너를 붙인다
    void AttachClick(GameObject go, System.Action action)
    {
        if (go == null) return;

        var relay = go.GetComponent<UiClickAction>();
        if (relay == null) relay = go.AddComponent<UiClickAction>();
        relay.onClick = action;
    }
}
