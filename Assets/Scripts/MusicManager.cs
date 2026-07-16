using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 배경음악 관리자.
// 홀수날에는 '인게임 카페 노래 1', 짝수날에는 '인게임 카페 노래 2'가 기본으로 재생되고,
// 특별손님이 입장하면 그 손님 전용 테마 노래로 바뀐다. 그 손님 응대가 끝나고 다음 손님으로
// 넘어가면(GameManager.SetCurrentCustomer가 다시 호출되므로) 자동으로 그날의 기본 카페
// 노래로 되돌아간다.
public class MusicManager : MonoBehaviour
{
    public static MusicManager instance;

    [Header("기본 카페 노래")]
    [SerializeField] AudioClip oddDaySong;   // 홀수날(1,3,5...)
    [SerializeField] AudioClip evenDaySong;  // 짝수날(2,4,6...)
    [SerializeField] AudioClip lastDaySong;  // 마지막 날(3년차 겨울) 전용

    [Header("타이틀(로비) 화면 노래")]
    [SerializeField] AudioClip titleScreenSong;

    [System.Serializable]
    class CustomerTheme
    {
        public CustomerSO customer;
        public AudioClip theme;
    }

    [Header("특별손님 테마 노래")]
    [SerializeField] List<CustomerTheme> themes = new List<CustomerTheme>();

    [Header("재생 설정")]
    [SerializeField] float crossfadeDuration = 1f;
    [SerializeField, Range(0f, 1f)] float volume = 0.36f;
    [SerializeField] float duckFadeDuration = 0.6f; // 영상/컷씬으로 볼륨을 낮추거나 되돌리는 시간

    private Dictionary<CustomerSO, AudioClip> themeLookup;
    private AudioSource sourceA;
    private AudioSource sourceB;
    private AudioSource activeSource;
    private Coroutine fadeRoutine;
    private Coroutine duckRoutine;
    private AudioClip currentClip;
    private AudioClip dayDefaultClip;

    // 설정창의 배경음악 볼륨 슬라이더(0~1)가 곱해지는 값.
    // SettingsManager.Awake()의 SetMasterVolume() 호출을 기다리지 않고 스스로 저장된 값을
    // 읽어온다 - Unity는 스크립트 간 Awake() 순서를 보장하지 않아서, 이 Awake()가 먼저
    // 실행되면 저장된 음량이 반영되기 전에 기본값(1)으로 재생이 시작될 수 있기 때문이다.
    private float masterVolume = 1f;

    void Awake()
    {
        instance = this;

        masterVolume = SettingsManager.LoadBgmVolume();

        themeLookup = new Dictionary<CustomerSO, AudioClip>();
        foreach (var entry in themes)
        {
            if (entry.customer != null && entry.theme != null)
                themeLookup[entry.customer] = entry.theme;
        }

        sourceA = gameObject.AddComponent<AudioSource>();
        sourceB = gameObject.AddComponent<AudioSource>();
        sourceA.loop = true;
        sourceB.loop = true;
        sourceA.playOnAwake = false;
        sourceB.playOnAwake = false;
        sourceA.volume = 0f;
        sourceB.volume = 0f;
        activeSource = sourceA;

        // 로비 씬처럼 하루 진행(SetDayMusic)이 따로 없는 씬을 위한 고정 배경음악
        if (titleScreenSong != null) Play(titleScreenSong);
    }

    // DayManager.OpenShop()에서 호출 - 그날의 기본 카페 노래를 정해서 재생한다
    public void SetDayMusic(int dayNumber1Based)
    {
        dayDefaultClip = (dayNumber1Based % 2 != 0) ? oddDaySong : evenDaySong;
        Play(dayDefaultClip);
    }

    // DayManager.OpenShop()에서 마지막 날에 호출 - 구름서일이 오기 전까지 나오는 전용 곡
    public void SetLastDayMusic()
    {
        dayDefaultClip = lastDaySong;
        Play(dayDefaultClip);
    }

    // GameManager.SetCurrentCustomer에서 호출 - 특별손님이면 테마 노래로, 아니면 기본 노래로 전환
    public void OnCustomerChanged(CustomerSO customer)
    {
        AudioClip target = null;

        if (customer != null && customer.customerType == CustomerType.Special)
            themeLookup.TryGetValue(customer, out target);

        if (target == null)
            target = dayDefaultClip;

        Play(target);
    }

    // StoryVideoManager/StoryChapterManager가 영상·컷씬을 시작하기 직전에 호출 -
    // 배경음악을 뚝 끊지 않고 서서히 줄이다가 멈춘다
    public void Pause()
    {
        if (activeSource == null) return;

        if (duckRoutine != null) StopCoroutine(duckRoutine);
        duckRoutine = StartCoroutine(FadeOutThenPause());
    }

    // StoryVideoManager/StoryChapterManager가 영상·컷씬이 끝난 뒤 호출 -
    // 멈췄던 배경음악을 이어서 재생하며 서서히 원래 볼륨으로 되돌린다
    public void Resume()
    {
        if (activeSource == null) return;

        if (duckRoutine != null) StopCoroutine(duckRoutine);
        duckRoutine = StartCoroutine(UnpauseThenFadeIn());
    }

    IEnumerator FadeOutThenPause()
    {
        float startVolume = activeSource.volume;
        float t = 0f;

        while (t < duckFadeDuration)
        {
            t += Time.unscaledDeltaTime;
            activeSource.volume = Mathf.Lerp(startVolume, 0f, t / duckFadeDuration);
            yield return null;
        }

        activeSource.volume = 0f;
        activeSource.Pause();
        duckRoutine = null;
    }

    IEnumerator UnpauseThenFadeIn()
    {
        activeSource.UnPause();

        float targetVolume = volume * masterVolume;
        float startVolume = activeSource.volume;
        float t = 0f;

        while (t < duckFadeDuration)
        {
            t += Time.unscaledDeltaTime;
            activeSource.volume = Mathf.Lerp(startVolume, targetVolume, t / duckFadeDuration);
            yield return null;
        }

        activeSource.volume = targetVolume;
        duckRoutine = null;
    }

    // SettingsManager의 배경음악 볼륨 슬라이더에서 호출
    public void SetMasterVolume(float value)
    {
        masterVolume = Mathf.Clamp01(value);

        // 지금 재생 중인 소스에도 즉시 반영(다음 크로스페이드까지 기다리지 않음)
        if (activeSource != null && activeSource.isPlaying)
            activeSource.volume = volume * masterVolume;
    }

    void Play(AudioClip clip)
    {
        if (clip == null || clip == currentClip) return;

        currentClip = clip;

        AudioSource next = (activeSource == sourceA) ? sourceB : sourceA;
        next.clip = clip;
        next.volume = 0f;
        next.Play();

        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(Crossfade(activeSource, next));

        activeSource = next;
    }

    IEnumerator Crossfade(AudioSource from, AudioSource to)
    {
        float t = 0f;
        float fromStartVolume = from.volume;
        bool fromWasPlaying = from.isPlaying;

        while (t < crossfadeDuration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / crossfadeDuration);
            to.volume = Mathf.Lerp(0f, volume * masterVolume, p);
            if (fromWasPlaying) from.volume = Mathf.Lerp(fromStartVolume, 0f, p);
            yield return null;
        }

        to.volume = volume * masterVolume;

        if (fromWasPlaying)
        {
            from.volume = 0f;
            from.Stop();
        }
    }
}
