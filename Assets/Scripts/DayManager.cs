using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 하루의 진행 단계 (배경 전환용)
public enum TimeOfDay
{
    Closed,   // 영업 전 / 영업 종료 후
    Morning,  // 낮
    Evening,  // 저녁
    Night     // 밤
}

public class DayManager : MonoBehaviour
{
    public static DayManager instance;

    [Header("전체 일정 (기획서의 12일 순서대로 등록)")]
    public List<DayDataSO> schedule = new List<DayDataSO>();

    [Header("일반 손님 랜덤 풀")]
    public List<CustomerSO> normalCustomerPool = new List<CustomerSO>();

    [Tooltip("특수 손님(Preference)이 일반 손님 대비 뽑힐 확률 가중치. 1이면 일반 손님과 동일 확률, " +
             "낮을수록 덜 등장한다 (예: 0.5면 절반만큼만 뽑힘)")]
    [SerializeField, Range(0f, 1f)] float specialCustomerWeight = 0.5f;

    [Header("배경 스프라이트 (CafeMorning 위에 CafeNight를 알파로 겹쳐 자연스럽게 전환)")]
    [SerializeField] SpriteRenderer nightBackgroundRenderer;     // CafeNight - 알파를 올려 밤으로 전환
    [SerializeField] float backgroundFadeDuration = 1.5f;

    private Coroutine backgroundFadeRoutine;

    [Header("팻말 오브젝트 (OPEN/CLOSED 스프라이트 토글)")]
    [SerializeField] SpriteRenderer signRenderer;
    [SerializeField] Sprite signOpenSprite;
    [SerializeField] Sprite signClosedSprite;

    [Header("스토리 영상")]
    [Tooltip("1일차 영업을 시작하기 전에 무조건 재생되는 인트로 영상")]
    [SerializeField] UnityEngine.Video.VideoClip introVideoClip;

    [System.Serializable]
    class DayVideoEntry
    {
        [Tooltip("이 날이 끝난 뒤(다음 날로 넘어갈 때) 영상이 재생된다. 1일차=1")]
        public int dayNumber;
        public UnityEngine.Video.VideoClip clip;
    }

    [Tooltip("특정 날짜가 끝난 뒤 재생할 영상 목록")]
    [SerializeField] List<DayVideoEntry> storyVideos = new List<DayVideoEntry>();

    // 현재 진행 상태
    public int currentDayIndex = 0; // schedule 리스트 인덱스 (0부터 시작, 0 = 1년차 1일)
    public TimeOfDay currentTimeOfDay = TimeOfDay.Closed;
    public bool isShopOpen = false;

    private List<CustomerSO> todayQueue = new List<CustomerSO>();
    private int todayCustomerTotal = 0;
    private int todayCustomerServed = 0;

    // 손님이 응대를 마친 뒤 다음 손님이 등장하기까지의 대기 시간(초)
    const float NEXT_CUSTOMER_DELAY = 1f;

    // 현재 특별 게스트 게이지 총합(PlayerPrefs를 통해 유지됨)
    // 특별한 고객의 이야기가 해결되면 DialogueManager가 증가
    public int gaugeTotal = 0;

    public DayDataSO CurrentDay => (currentDayIndex >= 0 && currentDayIndex < schedule.Count)
        ? schedule[currentDayIndex]
        : null;

    // 정산창에서 "내일 해금되는 재료"를 하루 미리 보여주기 위한 다음 날 데이터 (마지막 날이면 null)
    public DayDataSO NextDay => (currentDayIndex + 1 >= 0 && currentDayIndex + 1 < schedule.Count)
        ? schedule[currentDayIndex + 1]
        : null;

    // 일정의 마지막 날(구름서일만 찾아오는 날) - 팻말 조작 없이 자동으로 열리고 닫힌다
    public bool IsLastDay => currentDayIndex == schedule.Count - 1;

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        // Load saved progress on startup
        var (savedDay, savedGauge, savedTotalSatisfaction) = SatisfactionManager.LoadProgress();
        currentDayIndex = savedDay;
        gaugeTotal      = savedGauge;

        if (SatisfactionManager.instance != null)
            SatisfactionManager.instance.SetTotalSatisfaction(savedTotalSatisfaction);

        // 씬에 저장된 밤 레이어의 알파가 남아있으면 시간이 밤으로 고정된 것처럼 보이므로,
        // 시작 시 바로(페이드 없이) 투명하게 초기화한다
        if (nightBackgroundRenderer != null)
        {
            Color c = nightBackgroundRenderer.color;
            c.a = 0f;
            nightBackgroundRenderer.color = c;
        }

        // 팻말을 누르기 전(영업 시작 전) 배경은 아침으로 시작
        SetTimeOfDay(TimeOfDay.Morning);

        // 씬에 OPEN 스프라이트가 남아있을 수 있으므로, 시작 시 항상 CLOSED로 명시적으로 맞춘다
        isShopOpen = false;
        SetSign(false);

        // 1일차 시작 전이면(다른 N년차 계절 영상들처럼) 인트로 영상을 무조건 재생한다.
        // 튜토리얼의 첫 메세지("팻말을 눌러...")는 인트로 영상이 화면을 덮고 있는 동안
        // 떴다가 타임아웃으로 사라지면 안 되므로, 영상이 있다면 영상이 끝난 뒤에 시작한다.
        if (currentDayIndex == 0 && introVideoClip != null)
        {
            StoryVideoManager.instance?.Play(introVideoClip, OnGameStartSequenceReady);
        }
        else
        {
            OnGameStartSequenceReady();
        }
    }

    void OnGameStartSequenceReady()
    {
        TutorialManager.instance?.TryStartTutorial();

        // 마지막 날은 팻말을 누를 필요도, 누를 수도 없이 자동으로 영업을 시작한다
        // (저장된 진행 상황을 불러와 마지막 날부터 시작하는 경우도 포함)
        if (IsLastDay) OpenShop();
    }

    // ---------------------------------------------------
    // 팻말 클릭 시 호출 (오픈/마감 토글)
    // ---------------------------------------------------
    public void OnClickSign()
    {
        // 마지막 날은 팻말을 조작할 수 없다 - 자동으로 열리고 닫힌다
        if (IsLastDay) return;

        if (!isShopOpen)
        {
            // 튜토리얼: 팻말 클릭 알림.
            // OpenShop()이 내부에서 RequestNextCustomer()까지 동기적으로 실행해서
            // 첫 손님의 주문 대사(OnOrderDialogueShown)가 곧바로 뜨기 때문에,
            // 반드시 OpenShop()보다 먼저 호출해서 튜토리얼 단계를 미리 넘겨둬야 한다.
            // (거꾸로 하면 "주문 대사가 떴다" 이벤트가 아직 이전 단계일 때 도착해 무시되고,
            //  다음 손님이 되어서야 뒤늦게 반영되는 버그가 있었다)
            TutorialManager.instance?.OnSignClicked();

            OpenShop();
        }
        else
        {
            // 영업 중 팻말을 다시 누르면 마감 시도.
            // (아직 손님이 남아있으면 OnClickCloseSign 내부에서 막고 로그만 남김)
            OnClickCloseSign();
        }
    }

    void OpenShop()
    {
        DayDataSO day = CurrentDay;
        if (day == null)
        {
            Debug.LogWarning("더 이상 진행할 날짜가 없습니다. (일정 종료)");
            return;
        }

        // 게임오버 재시도 등으로 대기 중이던 "다음 손님 등장" 코루틴이 남아있다면 정리
        StopAllCoroutines();

        // 전날 주방에 남아있던 재료(In1~In4)/만든 음료를 새 날 시작 전에 비운다
        GameManager.instance?.ResetIngredients();
        GameManager.instance?.ResetDrink();

        // 오늘 뿐 아니라 지금까지의 모든 날짜 해금분을 누적 적용한다.
        // (저장된 진행 상황을 불러와 중간 날짜부터 시작해도 이전 날짜의 재료/레시피가
        //  전부 해금되어 있어야 하므로, 0일차부터 오늘까지 순서대로 다시 적용한다.
        //  이미 해금된 항목을 다시 적용해도 중복 추가되지 않으므로 안전하다.)
        for (int i = 0; i <= currentDayIndex && i < schedule.Count; i++)
        {
            if (schedule[i] != null)
                ApplyDayUnlocks(schedule[i]);
        }

        // 오늘의 손님 줄 구성: 특별 손님을 먼저 배치하고, 그 다음 일반 손님을 채운다.
        todayQueue.Clear();

        // 1일차 튜토리얼이 진행 중이면 첫 손님을 무조건 아이스 아메리카노를 주문하는
        // 튜토리얼 전용 손님으로 고정한다
        if (TutorialManager.instance != null &&
            TutorialManager.instance.IsTutorialActive &&
            TutorialManager.instance.tutorialFirstCustomer != null)
        {
            todayQueue.Add(TutorialManager.instance.tutorialFirstCustomer);
        }

        foreach (var special in day.specialCustomers)
        {
            todayQueue.Add(special);
        }

        for (int i = 0; i < day.normalCustomerCount; i++)
        {
            CustomerSO previous = todayQueue.Count > 0 ? todayQueue[todayQueue.Count - 1] : null;
            todayQueue.Add(GetRandomNormalCustomer(previous));
        }

        todayCustomerTotal = todayQueue.Count;
        todayCustomerServed = 0;

        isShopOpen = true;
        SetSign(true);
        SetTimeOfDay(TimeOfDay.Morning);

        // 그날의 기본 배경음악 결정 (홀수날/짝수날). 마지막 날은 전용 곡을 튼다.
        if (IsLastDay)
            MusicManager.instance?.SetLastDayMusic();
        else
            MusicManager.instance?.SetDayMusic(currentDayIndex + 1);

        // 새 날의 만족도 점수 재설정
        if (SatisfactionManager.instance != null)
            SatisfactionManager.instance.InitDay();

        Debug.Log($"[{day.GetDisplayLabel()}] 영업 시작. 오늘 손님 수: {todayCustomerTotal}");

        // 날짜 배너를 먼저 보여주고, 배너가 다 끝난 뒤에야 첫 손님을 부른다
        if (DateBannerUI.instance != null)
            DateBannerUI.instance.Show(day.GetDisplayLabel(), RequestNextCustomer);
        else
            RequestNextCustomer();
    }

    // exclude: 바로 직전에 배치된 손님 (연속으로 같은 손님이 나오지 않도록 함)
    // 지금 해금된 재료로 실제로 만들 수 있는 메뉴가 하나도 없는 손님(예: 아이스크림이
    // 아직 해금 안 됐는데 디저트만 주문하는 특수손님)은 애초에 후보에서 제외한다 (issue #6)
    CustomerSO GetRandomNormalCustomer(CustomerSO exclude = null)
    {
        if (normalCustomerPool == null || normalCustomerPool.Count == 0)
        {
            Debug.LogWarning("일반 손님 풀이 비어 있습니다.");
            return null;
        }

        var available = normalCustomerPool.Where(HasAnyMakeableDrink).Where(IsCustomerUnlockedToday).ToList();

        if (available.Count == 0)
        {
            Debug.LogWarning("지금 해금된 재료로 주문을 완료할 수 있는 일반 손님이 없습니다.");
            available = normalCustomerPool; // 안전장치: 전부 제외되면 어쩔 수 없이 기존 방식으로 진행
        }

        if (available.Count == 1)
            return available[0];

        CustomerSO picked;
        int guard = 0;
        do
        {
            picked = PickWeightedCustomer(available);
            guard++;
        } while (picked == exclude && guard < 20);

        return picked;
    }

    // 특수 손님(Preference)은 specialCustomerWeight만큼 가중치를 낮춰서 일반 손님보다 덜 자주 뽑히게 한다
    CustomerSO PickWeightedCustomer(List<CustomerSO> candidates)
    {
        float totalWeight = 0f;
        foreach (var c in candidates)
            totalWeight += c.customerType == CustomerType.Preference ? specialCustomerWeight : 1f;

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;
        foreach (var c in candidates)
        {
            cumulative += c.customerType == CustomerType.Preference ? specialCustomerWeight : 1f;
            if (roll < cumulative) return c;
        }

        return candidates[candidates.Count - 1]; // 부동소수점 오차에 대한 안전장치
    }

    // 특수 손님(CustomerType.Preference)은 1년차 가을(3일차, currentDayIndex=2)부터 등장한다
    const int SpecialCustomerUnlockDayIndex = 2;

    bool IsCustomerUnlockedToday(CustomerSO customer)
    {
        if (customer == null) return false;
        if (customer.customerType != CustomerType.Preference) return true;

        return currentDayIndex >= SpecialCustomerUnlockDayIndex;
    }

    bool HasAnyMakeableDrink(CustomerSO customer)
    {
        if (customer == null || customer.possibleDrinks == null || GameManager.instance == null)
            return false;

        foreach (var drink in customer.possibleDrinks)
        {
            if (drink != null && GameManager.instance.IsRecipeMakeable(drink))
                return true;
        }

        return false;
    }

    void ApplyDayUnlocks(DayDataSO day)
    {
        if (day.unlockedRecipes != null)
        {
            foreach (var recipe in day.unlockedRecipes)
            {
                if (recipe != null && !GameManager.instance.recipes.Contains(recipe))
                {
                    GameManager.instance.recipes.Add(recipe);
                }
            }
        }

        // 이 날 새로 해금되는 재료 반영 (issue #4: 잠긴 재료는 숨겨져야 함)
        if (day.unlockedIngredients != null)
        {
            foreach (var type in day.unlockedIngredients)
            {
                GameManager.instance.UnlockIngredient(type);
            }
        }
        GameManager.instance.RefreshIngredientLocks();
    }

    // ---------------------------------------------------
    // 손님 한 명 응대 완료(만족/불만족 모두 포함) 시 호출
    // ---------------------------------------------------
    public void OnCustomerServed()
    {
        todayCustomerServed++;
        UpdateTimeOfDayByProgress();

        // 1일차 튜토리얼의 첫 손님이 감사 인사(성공 대사)까지 다 보고 나간 시점을 알림.
        // 튜토리얼 마무리 대사는 이제 클릭으로 넘기는 방식이라 얼마나 걸릴지 알 수 없으므로,
        // 그 대사가 전부 끝난 뒤에야(콜백) 다음 손님 진행 여부를 결정한다.
        if (TutorialManager.instance != null && TutorialManager.instance.IsTutorialActive)
        {
            TutorialManager.instance.OnFirstCustomerFullyServed(ProceedAfterCustomerServed);
        }
        else
        {
            ProceedAfterCustomerServed();
        }
    }

    void ProceedAfterCustomerServed()
    {
        if (todayCustomerServed >= todayCustomerTotal)
        {
            EndOfDayReady();
        }
        else
        {
            // 손님이 바로 이어서 등장하면 몰입이 깨지므로 잠깐 텀을 둔다.
            StartCoroutine(RequestNextCustomerAfterDelay(NEXT_CUSTOMER_DELAY));
        }
    }

    IEnumerator RequestNextCustomerAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        RequestNextCustomer();
    }

    // 진행률에 따라 배경을 낮 -> 저녁 -> 밤으로 전환
    void UpdateTimeOfDayByProgress()
    {
        if (todayCustomerTotal <= 0) return;

        float progress = (float)todayCustomerServed / todayCustomerTotal;

        if (progress >= 0.66f)
        {
            SetTimeOfDay(TimeOfDay.Night);
        }
        else if (progress >= 0.33f)
        {
            SetTimeOfDay(TimeOfDay.Evening);
        }
    }

    // 오늘 손님을 모두 응대했을 때: 마감 유도 멘트를 띄우고 플레이어가 팻말을 뒤집게 한다.
    // 마지막 날은 팻말을 조작할 수 없으므로 자동으로 마감한다.
    void EndOfDayReady()
    {
        if (IsLastDay)
        {
            CloseShop();
            return;
        }

        // 팻말을 눌러 마감하기 전까지는 사라지면 안 되므로, 타이머로 자동으로 사라지지
        // 않도록 사실상 무제한(1시간)에 가까운 시간을 준다 - 실제로는 OnClickCloseSign()에서
        // 팻말을 누르는 순간 명시적으로 Hide()해서 지운다.
        MessageUI.instance?.Show("오늘의 장사가 끝났다. 팻말을 뒤집어 영업을 종료하자.", 3600f);
    }

    // 플레이어가 마감 팻말을 클릭했을 때 호출 (UI 버튼에 연결)
    public void OnClickCloseSign()
    {
        if (!isShopOpen) return;
        if (todayCustomerServed < todayCustomerTotal)
        {
            Debug.Log("아직 손님이 남아있습니다.");
            return;
        }

        MessageUI.instance?.Hide();
        CloseShop();
    }

    void CloseShop()
    {
        isShopOpen = false;
        SetSign(false);
        SetTimeOfDay(TimeOfDay.Closed);

        int totalSatisfaction = 0;
        if (SatisfactionManager.instance != null)
        {
            // 오늘 만족도를 누적치에 더한 다음(반드시 저장 전에!) 진행 상황을 저장한다
            SatisfactionManager.instance.AccumulateDayScore();
            totalSatisfaction = SatisfactionManager.instance.TotalSatisfaction;
        }

        SatisfactionManager.SaveProgress(currentDayIndex, gaugeTotal, totalSatisfaction);
        SaveToastUI.instance?.Show("저장 완료!");

        ShowDaySummary();
    }

    void ShowDaySummary()
    {
        string label = CurrentDay?.GetDisplayLabel() ?? "";
        Debug.Log($"[{label}] 하루 결산");

        if (SatisfactionManager.instance != null)
            SatisfactionManager.instance.ShowDaySummary(label);
    }

    // 결산 패널에서 "다음 날" 버튼을 눌렀을 때 호출
    public void AdvanceToNextDay()
    {
        int finishedDayNumber = currentDayIndex + 1; // 방금 끝난 날(1일차=1)
        currentDayIndex++;

        if (currentDayIndex >= schedule.Count)
        {
            TriggerEnding();
            return;
        }

        // 정산창을 닫으면 팻말은 CLOSE 상태를 유지하되, 배경은 아침으로 되돌려서
        // 다음 날 영업을 열기 전까지 밤 배경에 멈춰있지 않도록 한다.
        // 방금 끝난 날짜에 스토리 영상이 지정되어 있으면(한 날짜에 여러 개면 등록된
        // 순서대로 이어서), 영상이 다 끝난 뒤에 스토리 챕터(막간극)가 있는지 확인하고,
        // 그것도 끝난 뒤에야 아침으로 전환한다.
        var storyClips = GetStoryVideosForDay(finishedDayNumber);
        if (storyClips.Count > 0 && StoryVideoManager.instance != null)
        {
            PlayStoryVideoChain(storyClips, 0, finishedDayNumber);
        }
        else
        {
            OnStoryVideoFinished(finishedDayNumber);
        }

        Debug.Log($"다음 날: {CurrentDay.GetDisplayLabel()}");
    }

    // storyVideos에 같은 dayNumber로 여러 편이 등록되어 있으면 순서대로 하나씩 재생한다
    void PlayStoryVideoChain(List<UnityEngine.Video.VideoClip> clips, int index, int finishedDayNumber)
    {
        if (index >= clips.Count)
        {
            OnStoryVideoFinished(finishedDayNumber);
            return;
        }

        StoryVideoManager.instance.Play(clips[index], () => PlayStoryVideoChain(clips, index + 1, finishedDayNumber));
    }

    void OnStoryVideoFinished(int finishedDayNumber)
    {
        if (StoryChapterManager.instance != null && StoryChapterManager.instance.HasChapter(finishedDayNumber))
        {
            // 챕터가 끝나면 아침으로 전환한다. 단, 마지막 챕터(3년차 가을)는 엔딩 영상을
            // 재생하고 Lobby 씬으로 돌아가므로 이 콜백이 호출되지 않는다.
            StoryChapterManager.instance.PlayChapter(finishedDayNumber, BeginNewDayMorning);
        }
        else
        {
            BeginNewDayMorning();
        }
    }

    // 새 날의 아침으로 전환하고, 팻말을 눌러 영업을 시작하라고 안내한다.
    // 1일차는 튜토리얼이 같은 안내를 대신 해주므로 여기서는 중복으로 띄우지 않는다.
    // 마지막 날은 팻말을 조작할 수 없으므로 자동으로 영업을 시작한다.
    void BeginNewDayMorning()
    {
        SetTimeOfDay(TimeOfDay.Morning);

        if (IsLastDay)
        {
            OpenShop();
            return;
        }

        if (TutorialManager.instance == null || !TutorialManager.instance.IsTutorialActive)
            MessageUI.instance?.Show("팻말을 바꿔 영업을 시작하자.");
    }

    // StoryChapterManager가 손님 없이 배경 시간대만 바꿀 때 사용 (3년차 가을 챕터)
    public void ForceTimeOfDay(TimeOfDay time)
    {
        SetTimeOfDay(time);
    }

    List<UnityEngine.Video.VideoClip> GetStoryVideosForDay(int dayNumber)
    {
        var result = new List<UnityEngine.Video.VideoClip>();
        foreach (var entry in storyVideos)
        {
            if (entry.dayNumber == dayNumber && entry.clip != null)
                result.Add(entry.clip);
        }
        return result;
    }

    void TriggerEnding()
    {
        Debug.Log("12일차 종료. 엔딩 시작.");
        SatisfactionManager.DeleteSave();
        StoryChapterManager.instance?.PlayEndingAndReturnToLobby();
    }

    // 플레이어가 게임 오버 패널에서 "재시도"를 클릭하면 만족도 관리자가 호출
    public void RestartCurrentDay()
    {
        Debug.Log($"[Restart] {CurrentDay?.GetDisplayLabel()} 다시 시작");
        isShopOpen = false;
        SetSign(false);
        SetTimeOfDay(TimeOfDay.Closed);
        OpenShop();
    }

    // 관리자용 테스트 명령어(DebugCommands.cs)가 호출 - 지정한 날짜로 즉시 이동해서 바로 영업을 연다
    public void JumpToDay(int dayIndex)
    {
        if (dayIndex < 0 || dayIndex >= schedule.Count)
        {
            Debug.LogWarning($"[Debug] 잘못된 날짜 인덱스: {dayIndex} (일정 {schedule.Count}일)");
            return;
        }

        Debug.Log($"[Debug] {schedule[dayIndex]?.GetDisplayLabel()}(으)로 이동");

        // 만들던 음료/재료, 열려있던 대사창 등 이전 상태가 남아있지 않도록 정리
        if (GameManager.instance != null)
        {
            GameManager.instance.ResetIngredients();
            GameManager.instance.ResetDrink();
        }
        DialogueManager.instance?.ClearPendingOrder();

        currentDayIndex = dayIndex;
        isShopOpen = false;
        SetSign(false);
        SetTimeOfDay(TimeOfDay.Closed);
        OpenShop();
    }

    // ---------------------------------------------------
    // 배경 / 팻말 표시
    // ---------------------------------------------------
    void SetTimeOfDay(TimeOfDay time)
    {
        currentTimeOfDay = time;

        if (nightBackgroundRenderer == null) return;

        // CafeMorning은 항상 그대로 두고, CafeNight의 알파만 목표값으로 서서히 올리거나 내려서
        // 두 배경이 자연스럽게 겹쳐 보이도록 한다 (저녁은 절반만 겹친 상태)
        float targetAlpha = time switch
        {
            TimeOfDay.Morning => 0f,
            TimeOfDay.Evening => 0.5f,
            TimeOfDay.Night => 1f,
            TimeOfDay.Closed => 1f,
            _ => 0f
        };

        if (backgroundFadeRoutine != null)
            StopCoroutine(backgroundFadeRoutine);

        backgroundFadeRoutine = StartCoroutine(FadeNightBackground(targetAlpha));
    }

    IEnumerator FadeNightBackground(float targetAlpha)
    {
        Color color = nightBackgroundRenderer.color;
        float startAlpha = color.a;
        float t = 0f;

        while (t < backgroundFadeDuration)
        {
            t += Time.deltaTime;
            color.a = Mathf.Lerp(startAlpha, targetAlpha, t / backgroundFadeDuration);
            nightBackgroundRenderer.color = color;
            yield return null;
        }

        color.a = targetAlpha;
        nightBackgroundRenderer.color = color;
    }

    void SetSign(bool open)
    {
        if (signRenderer == null) return;
        signRenderer.sprite = open ? signOpenSprite : signClosedSprite;
    }

    // GameManager.PickRandomCustomer()가 호출한 - 오늘 대기열에 있는 다음 고객을 GameManager에게 넘깁니다
    public void RequestNextCustomer()
    {
        if (todayCustomerServed >= todayQueue.Count)
        {
            Debug.LogWarning("RequestNextCustomer called but queue is exhausted.");
            return;
        }

        CustomerSO next = todayQueue[todayCustomerServed];
        GameManager.instance.SetCurrentCustomer(next);
    }

    // 외부(예: 만족도 시스템)에서 오늘 진행도를 확인할 때 사용
    public int TodayServed => todayCustomerServed;
    public int TodayTotal => todayCustomerTotal;
}
