using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

// 날짜별 스토리 막간극(컷씬 대사) 재생기.
// DayManager가 해당 날짜의 스토리 영상이 끝난 뒤 PlayChapter()를 호출한다.
//
// 1~9일차: 서이/바람 이름으로 검은 화면 위에 말풍선 대사만 나온다.
// 11일차(3년차 가을) 영상이 끝나면 곧바로 이어지는 이 챕터가 사실상 "12일차(3년차 겨울)"에
// 해당하는 마지막 스토리다: BGM이 3년차 겨울로 바뀌고 -> 검은 화면 대사(정체가 드러나며
// 서일/구름으로 이름이 바뀜) -> 손님 없이 저녁/밤으로 시간 경과 + 홀 화면 대사 ->
// 구름서일 특별손님 응대 -> '8비트 선글라스' 발견 -> 선택지 -> 선글라스를 누르면 엔딩 영상 후
// Lobby 씬으로 복귀하며 게임이 끝난다.
public class StoryChapterManager : MonoBehaviour
{
    public static StoryChapterManager instance;

    [Header("검은 화면 배경")]
    [SerializeField] GameObject blackout;
    [SerializeField] float blackoutFadeDuration = 0.6f;

    [Header("3년차 가을(11일차) 전용")]
    [SerializeField] CustomerSO gureumSeoilCustomer; // 구름서일 특별손님
    [SerializeField] GameObject sunglasses;          // '8비트 선글라스' 월드 오브젝트
    [SerializeField] Button choiceButton;            // 기존 Choice Panel의 확인 버튼(DialogueManager와 공유)
    [SerializeField] TextMeshProUGUI choiceButtonText;
    [SerializeField] VideoClip endingVideoClip;
    [SerializeField] string lobbySceneName = "Lobby";
    [SerializeField] float sunglassesPulseScale = 1.15f;
    [SerializeField] float sunglassesPulseDuration = 0.6f;
    [SerializeField] float timeSkipPause = 1.5f; // 손님 없이 시간대가 바뀌는 동안 잠깐 멈추는 시간

    struct Line
    {
        public MessageUI.Speaker speaker;
        public string text;
        public Line(MessageUI.Speaker s, string t) { speaker = s; text = t; }
    }

    private Vector3 sunglassesBaseScale;
    private Coroutine pulseRoutine;
    private Image blackoutImage;

    void Awake()
    {
        instance = this;

        if (blackout != null)
        {
            blackoutImage = blackout.GetComponent<Image>();
            if (blackoutImage != null)
            {
                Color c = blackoutImage.color;
                c.a = 0f;
                blackoutImage.color = c;
            }
            blackout.SetActive(false);
        }

        if (sunglasses != null)
        {
            sunglassesBaseScale = sunglasses.transform.localScale;
            sunglasses.SetActive(false);

            var col = sunglasses.GetComponent<Collider2D>();
            if (col != null) col.enabled = false;
        }

        if (choiceButton != null) choiceButton.gameObject.SetActive(false);
    }

    public bool HasChapter(int dayNumber)
    {
        return dayNumber == 3 || dayNumber == 6 || dayNumber == 8 || dayNumber == 9 || dayNumber == 11;
    }

    // dayNumber가 끝난 뒤 재생할 챕터가 있으면 재생한다.
    // 11일차 챕터는 그 자체가 "12일차"에 해당하는 마지막 스토리(3년차 겨울 BGM ->
    // 구름서일 응대 -> 선글라스 -> 엔딩)라서 끝나면 게임이 끝나고, onComplete는 호출하지 않는다.
    public void PlayChapter(int dayNumber, Action onComplete)
    {
        switch (dayNumber)
        {
            case 3: StartCoroutine(PlaySimpleChapter(Chapter3Lines(), onComplete)); break;
            case 6: StartCoroutine(PlaySimpleChapter(Chapter6Lines(), onComplete)); break;
            case 8: StartCoroutine(PlaySimpleChapter(Chapter8Lines(), onComplete)); break;
            case 9: StartCoroutine(PlaySimpleChapter(Chapter9Lines(), onComplete)); break;
            case 11: StartCoroutine(PlayChapter11()); break;
            default: onComplete?.Invoke(); break;
        }
    }

    // ------------------------------------------------------------
    // 간단한 챕터 (검은 화면 + 대사만)
    // ------------------------------------------------------------

    IEnumerator PlaySimpleChapter(List<Line> lines, Action onComplete)
    {
        ShowBlackoutInstant();

        yield return PlayLines(lines);

        yield return HideBlackoutFaded();

        onComplete?.Invoke();
    }

    // 검은 화면으로 들어갈 때는 페이드 없이 즉시 나타난다. 배경음악도 함께 멈춘다.
    void ShowBlackoutInstant()
    {
        if (blackout == null) return;

        if (blackoutImage != null)
        {
            Color c = blackoutImage.color;
            c.a = 1f;
            blackoutImage.color = c;
        }

        blackout.SetActive(true);

        MusicManager.instance?.Pause();
    }

    // 검은 화면에서 카페 화면으로 돌아올 때만 서서히 페이드(1->0). Image가 없으면 즉시 끈다.
    IEnumerator HideBlackoutFaded()
    {
        if (blackout == null) yield break;

        if (blackoutImage == null)
        {
            blackout.SetActive(false);
            yield break;
        }

        float startAlpha = blackoutImage.color.a;
        float t = 0f;

        while (t < blackoutFadeDuration)
        {
            t += Time.deltaTime;
            Color c = blackoutImage.color;
            c.a = Mathf.Lerp(startAlpha, 0f, t / blackoutFadeDuration);
            blackoutImage.color = c;
            yield return null;
        }

        Color final = blackoutImage.color;
        final.a = 0f;
        blackoutImage.color = final;

        blackout.SetActive(false);

        MusicManager.instance?.Resume();
    }

    IEnumerator PlayLines(List<Line> lines)
    {
        foreach (var line in lines)
        {
            bool advanced = false;
            MessageUI.instance?.ShowUntilAdvance(line.speaker, line.text, () => advanced = true);

            if (MessageUI.instance == null) yield break;

            yield return new WaitUntil(() => advanced);
        }
    }

    static List<Line> Chapter3Lines() => new List<Line>
    {
        new Line(MessageUI.Speaker.Baram, "이상한 꿈을 꿨어... 뭐였지?"),
        new Line(MessageUI.Speaker.Seoi, "너도?"),
        new Line(MessageUI.Speaker.Baram, "근데 기억이 안 나."),
        new Line(MessageUI.Speaker.Seoi, "개꿈이었나봐. 장사나 하자."),
    };

    static List<Line> Chapter6Lines() => new List<Line>
    {
        new Line(MessageUI.Speaker.Baram, "... ..."),
        new Line(MessageUI.Speaker.Seoi, "바람아, 왜 그래?"),
        new Line(MessageUI.Speaker.Baram, "...어... 아니야, 아무것도."),
    };

    static List<Line> Chapter8Lines() => new List<Line>
    {
        new Line(MessageUI.Speaker.Seoi, "바람아."),
        new Line(MessageUI.Speaker.Baram, "응?"),
        new Line(MessageUI.Speaker.Seoi, "우리 예전에 다른 친구들이랑 게임한 적 있지 않아?"),
        new Line(MessageUI.Speaker.Baram, "응. 그랬었던 거 같아."),
        new Line(MessageUI.Speaker.Seoi, "누구였는지 기억나?"),
        new Line(MessageUI.Speaker.Baram, "...아니 기억이 안 나."),
        new Line(MessageUI.Speaker.Seoi, "우리 친구 되게 많았던 거 같은데."),
        new Line(MessageUI.Speaker.Baram, "응. 진짜 재밌었는데."),
        new Line(MessageUI.Speaker.Seoi, "그러게. 누구였더라."),
    };

    static List<Line> Chapter9Lines() => new List<Line>
    {
        new Line(MessageUI.Speaker.Seoi, "...람아... 바람아."),
        new Line(MessageUI.Speaker.Seoi, "바람아!"),
        new Line(MessageUI.Speaker.Baram, "...!"),
        new Line(MessageUI.Speaker.Seoi, "너 자면서 울고 있었어."),
        new Line(MessageUI.Speaker.Baram, "그러게. 나 왜 울고 있었지."),
        new Line(MessageUI.Speaker.Seoi, "안 좋은 꿈이라도 꿨어?"),
        new Line(MessageUI.Speaker.Baram, "아니야... 너무 좋은 꿈이었어."),
        new Line(MessageUI.Speaker.Seoi, "... ... ."),
        new Line(MessageUI.Speaker.Baram, "나... 아니 우리... 뭔가 너무 중요한 걸 잊어버린 거 같아."),
        new Line(MessageUI.Speaker.Seoi, "응."),
        new Line(MessageUI.Speaker.Baram, "근데 기억이 안 나. 이렇게 가슴이 아픈데 기억이 안 나."),
        new Line(MessageUI.Speaker.Seoi, "...괜찮아. 괜찮아."),
    };

    // ------------------------------------------------------------
    // 3년차 가을(11일차) - 엔딩으로 이어지는 챕터
    // ------------------------------------------------------------

    IEnumerator PlayChapter11()
    {
        // 이 챕터가 곧 "마지막 날"이므로 여기서부터 BGM을 3년차 겨울로 바꾼다
        MusicManager.instance?.SetLastDayMusic();

        // 1부: 검은 화면 - 정체가 드러남 (서이/바람 -> 서일/구름)
        ShowBlackoutInstant();

        yield return PlayLines(new List<Line>
        {
            new Line(MessageUI.Speaker.Seoi, "... 구름아."),
            new Line(MessageUI.Speaker.Baram, "응 서일아."),
            new Line(MessageUI.Speaker.Seoil, "우리한테 낭만들이 있었어."),
            new Line(MessageUI.Speaker.Gureum, "우리 3주년 방송... 했었어야 했는데."),
            new Line(MessageUI.Speaker.Gureum, "우리 어쩌다 여기 있는 거지."),
            new Line(MessageUI.Speaker.Seoil, "잘 모르겠어."),
            new Line(MessageUI.Speaker.Gureum, "유튜브를 하지 않았으면 카페를 하고 싶다는 생각을 하긴 했지만, 이런 식이 되길 바라진 않았어."),
            new Line(MessageUI.Speaker.Seoil, "우리 정말 정말, 정말 말도 못할만큼 사랑받았는데."),
            new Line(MessageUI.Speaker.Seoil, "사랑해주는 낭만들이 그렇게나 많이 있었는데"),
        });

        yield return HideBlackoutFaded();

        // 2부: 손님 없이 저녁으로 시간 경과 + 홀 화면 대사
        GameManager.instance?.MoveToHall();
        DayManager.instance?.ForceTimeOfDay(TimeOfDay.Evening);
        yield return new WaitForSeconds(timeSkipPause);

        yield return PlayLines(new List<Line>
        {
            new Line(MessageUI.Speaker.Seoil, "구름아."),
            new Line(MessageUI.Speaker.Gureum, "응?"),
            new Line(MessageUI.Speaker.Seoil, "우리 이때쯤 방송 시작했었던 거 기억나?"),
            new Line(MessageUI.Speaker.Gureum, "아... 그러게. 그게 지금쯤이었네."),
        });

        // 3부: 손님 없이 밤으로 시간 경과 + 홀 화면 대사
        DayManager.instance?.ForceTimeOfDay(TimeOfDay.Night);
        yield return new WaitForSeconds(timeSkipPause);

        yield return PlayLines(new List<Line>
        {
            new Line(MessageUI.Speaker.Seoil, "우리 다시 해보자."),
            new Line(MessageUI.Speaker.Gureum, "다시...?"),
            new Line(MessageUI.Speaker.Seoil, "한 번 해봤으니까, 다시 할 수 있어. 카페 정리하고, 우리 다시 시작해보자."),
            new Line(MessageUI.Speaker.Gureum, "그치만 지금 다시 시작해도 그때 그 낭만 분들을 다시 만날 수 있을까?"),
            new Line(MessageUI.Speaker.Seoil, "할 수 있어."),
            new Line(MessageUI.Speaker.Gureum, "그래. 우리...!"),
        });

        // 4부: 구름서일 특별손님 등장 - 이 손님 한 명만 독립적으로 응대(오늘 대기열과 무관)
        bool served = false;
        if (gureumSeoilCustomer != null && GameManager.instance != null)
        {
            GameManager.instance.SetStoryCustomer(gureumSeoilCustomer, () => served = true);
            yield return new WaitUntil(() => served);
        }

        // 손님이 떠나면 '8비트 선글라스'가 배경에 보이기 시작한다(아직 클릭은 안 됨)
        if (sunglasses != null) sunglasses.SetActive(true);

        yield return PlayLines(new List<Line>
        {
            new Line(MessageUI.Speaker.Seoil, "방금 그거... 우리였지?"),
            new Line(MessageUI.Speaker.Gureum, "어... 저 사람들이 우리라면... 우리는 어떻게 되는거야?"),
            new Line(MessageUI.Speaker.Seoil, "잘 모르겠어."),
            new Line(MessageUI.Speaker.Gureum, "어, 근데 저거 뭐야?"),
            new Line(MessageUI.Speaker.Seoil, "8비트 선글라스? 이거 우리 로고에 씌워두는 그거 아니야?"),
            new Line(MessageUI.Speaker.Gureum, "그러게. 이게 왜 여기 있지?"),
        });

        // 5부: 플레이어 선택지 "써볼까?" - 확인하면 선글라스가 클릭 가능해지고 반짝인다
        yield return ShowChoiceAndWait("써볼까?");

        if (sunglasses != null)
        {
            var col = sunglasses.GetComponent<Collider2D>();
            if (col != null) col.enabled = true;
        }

        pulseRoutine = StartCoroutine(PulseSunglasses());
    }

    IEnumerator ShowChoiceAndWait(string text)
    {
        if (choiceButton == null) yield break;

        bool clicked = false;
        if (choiceButtonText != null) choiceButtonText.text = text;

        choiceButton.onClick.RemoveAllListeners();
        choiceButton.onClick.AddListener(() => clicked = true);
        choiceButton.gameObject.SetActive(true);

        yield return new WaitUntil(() => clicked);

        choiceButton.gameObject.SetActive(false);
    }

    IEnumerator PulseSunglasses()
    {
        if (sunglasses == null) yield break;

        while (sunglasses.activeSelf)
        {
            float t = Mathf.PingPong(Time.time / sunglassesPulseDuration, 1f);
            float scale = Mathf.Lerp(1f, sunglassesPulseScale, t);
            sunglasses.transform.localScale = sunglassesBaseScale * scale;
            yield return null;
        }
    }

    // '8비트 선글라스'를 클릭하면 SunglassesClickable.cs가 호출한다 - 엔딩 영상 후 Lobby로 복귀한다
    public void OnSunglassesClicked()
    {
        if (pulseRoutine != null)
        {
            StopCoroutine(pulseRoutine);
            pulseRoutine = null;
        }

        if (sunglasses != null) sunglasses.SetActive(false);

        MessageUI.instance?.Hide();

        PlayEndingAndReturnToLobby();
    }

    // 디버그 커맨드(D+=)로 12일차에 바로 진입해 정상적으로 마감했을 때도 같은 엔딩으로 이어지도록 공용으로 뺀 메서드
    public void PlayEndingAndReturnToLobby()
    {
        // 게임이 실제로 끝나는 지점은 여기 하나뿐이다(11일차 챕터는 DayManager.AdvanceToNextDay의
        // "스케줄 초과" 분기를 거치지 않고 곧장 여기로 이어지므로, 그쪽의 DeleteSave()는 호출되지 않는다).
        // 그래서 진행도(일차/게이지/누적 만족도) 저장을 여기서 확실히 지워야 엔딩을 본 뒤
        // 새로 시작할 때 1일차부터 시작한다.
        SatisfactionManager.DeleteSave();

        if (endingVideoClip != null && StoryVideoManager.instance != null)
        {
            StoryVideoManager.instance.Play(endingVideoClip, LoadLobby);
        }
        else
        {
            LoadLobby();
        }
    }

    void LoadLobby()
    {
        SceneManager.LoadScene(lobbySceneName);
    }
}
