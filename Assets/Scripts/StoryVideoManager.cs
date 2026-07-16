using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

// 스토리 컷씬(인트로/막간 영상)을 화면 전체에 재생하는 매니저.
// DayManager가 정해진 시점(1일차 시작 전, 특정 날짜가 끝난 뒤)에 Play()를 호출한다.
// 플레이어는 클릭 등 정상적인 방법으로는 스킵할 수 없고, 관리자용 커맨드(Shift+E,
// DebugCommands.cs)로만 SkipCurrent()를 호출해 스킵할 수 있다.
//
// RawImage/VideoPlayer는 씬에 미리 만들어두지 않고 Awake에서 코드로 붙인다
// (네이티브 컴포넌트를 씬 파일에 직접 손으로 작성하면 필드 형식을 틀리기 쉬워서
// AudioSource를 코드로 붙이던 SfxManager/MusicManager와 같은 방식을 따른다).
public class StoryVideoManager : MonoBehaviour
{
    public static StoryVideoManager instance;

    [SerializeField] float fadeInDuration = 0.6f;

    private RawImage rawImage;
    private VideoPlayer videoPlayer;
    private RenderTexture renderTexture;
    private Action onFinished;
    private bool isPlaying;
    private Coroutine fadeInRoutine;

    // 설정창의 영상 음량 슬라이더(0~1)가 곱해지는 값.
    // SettingsManager.Awake()가 SetMasterVolume()을 호출해서 이 값을 넣어주지만, Unity는
    // 서로 다른 스크립트의 Awake() 실행 순서를 보장하지 않는다 - SettingsManager보다 먼저
    // 이 Awake()가 실행되면(예: 1일차 인트로 영상) 저장된 음량이 반영되기 전에 기본값(1)으로
    // 재생돼버리는 문제가 있었다. 그래서 여기서도 직접 저장된 값을 읽어 초기화해둔다.
    private float masterVolume = 1f;

    void Awake()
    {
        instance = this;

        masterVolume = SettingsManager.LoadVideoVolume();

        // RawImage는 텍스처에 이 색을 곱해서 그린다 - 검정으로 두면 영상 위에 검정이
        // 곱해져 화면이 새까맣게 나온다(실제로 겪은 버그). 흰색(곱해도 원본 그대로)이어야 한다.
        rawImage = gameObject.AddComponent<RawImage>();
        rawImage.color = Color.white;

        videoPlayer = gameObject.AddComponent<VideoPlayer>();
        videoPlayer.playOnAwake = false;
        videoPlayer.source = VideoSource.VideoClip;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
        videoPlayer.loopPointReached += OnVideoFinished;

        gameObject.SetActive(false);
    }

    // SettingsManager의 영상 음량 슬라이더에서 호출
    public void SetMasterVolume(float value)
    {
        masterVolume = Mathf.Clamp01(value);
        if (videoPlayer != null) videoPlayer.SetDirectAudioVolume(0, masterVolume);
    }

    // clip이 없으면 즉시 onComplete를 실행하고 끝낸다(영상이 아직 없는 구간도 안전하게 통과)
    public void Play(VideoClip clip, Action onComplete = null)
    {
        if (clip == null)
        {
            onComplete?.Invoke();
            return;
        }

        onFinished = onComplete;

        // 영상 소리와 배경음악이 겹치지 않도록 재생 중이던 배경음악을 잠깐 멈춘다
        MusicManager.instance?.Pause();

        // 이전 재생 위치가 남아있으면 이어서 재생되는 문제가 있어(예: 인트로가 마지막
        // 몇 초만 나오는 버그), 새 영상을 틀기 전에 반드시 처음(0초)으로 되돌린다.
        videoPlayer.Stop();
        videoPlayer.time = 0;

        EnsureRenderTexture((int)clip.width, (int)clip.height);
        videoPlayer.clip = clip;
        videoPlayer.targetTexture = renderTexture;
        rawImage.texture = renderTexture;
        videoPlayer.SetDirectAudioVolume(0, masterVolume);

        // 화면이 검게(투명) 시작해서 서서히 영상이 드러나도록 페이드인
        Color c = rawImage.color;
        c.a = 0f;
        rawImage.color = c;

        gameObject.SetActive(true);
        isPlaying = true;
        videoPlayer.Play();

        if (fadeInRoutine != null) StopCoroutine(fadeInRoutine);
        fadeInRoutine = StartCoroutine(FadeIn());
    }

    IEnumerator FadeIn()
    {
        float t = 0f;
        while (t < fadeInDuration)
        {
            t += Time.deltaTime;
            Color c = rawImage.color;
            c.a = Mathf.Clamp01(t / fadeInDuration);
            rawImage.color = c;
            yield return null;
        }

        Color final = rawImage.color;
        final.a = 1f;
        rawImage.color = final;
        fadeInRoutine = null;
    }

    void EnsureRenderTexture(int width, int height)
    {
        if (width <= 0) width = 1920;
        if (height <= 0) height = 1080;

        if (renderTexture != null && (renderTexture.width != width || renderTexture.height != height))
        {
            renderTexture.Release();
            renderTexture = null;
        }

        if (renderTexture == null)
            renderTexture = new RenderTexture(width, height, 0);
    }

    void OnVideoFinished(VideoPlayer vp)
    {
        FinishPlayback();
    }

    // 관리자용 커맨드(Shift+E)에서만 호출 - 지금 재생 중인 영상을 강제로 스킵한다
    public void SkipCurrent()
    {
        if (isPlaying) FinishPlayback();
    }

    void FinishPlayback()
    {
        if (!isPlaying) return;
        isPlaying = false;

        if (fadeInRoutine != null)
        {
            StopCoroutine(fadeInRoutine);
            fadeInRoutine = null;
        }

        videoPlayer.Stop();
        gameObject.SetActive(false);

        // 멈춰뒀던 배경음악을 다시 재생한다
        MusicManager.instance?.Resume();

        var callback = onFinished;
        onFinished = null;
        callback?.Invoke();
    }
}
