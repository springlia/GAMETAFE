using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// -------------------------------------------------------
// 기획서 만족도 규칙
//   올바른 음료       +10  (특별 손님 +20)
//   시간 보너스       +5   (인내심 슬라이더 > 0.5 남았을 때)
//   시간 초과         -5   (인내심 슬라이더 <= 0 일 때 응대)
//   잘못된 음료       -10
//   망친 음료         -20  (재제작 요구 → 재제작 후 결과로 다시 판정)
//
//   매일 60점으로 시작, 40점 미만이면 게임오버
//   게임오버: 해당 일차 다시하기 / 게임 종료 선택
// -------------------------------------------------------
public class SatisfactionManager : MonoBehaviour
{
    public static SatisfactionManager instance;

    [Header("점수 규칙")]
    public int startScore         = 60;
    public int gameOverThreshold  = 40;

    public int correctDrinkScore       = 10;
    public int correctSpecialBonus     = 10;  // 특별 손님은 +10 추가 (합계 +20)
    public int timeBonusScore          = 5;
    public float timeBonusThreshold    = 0.5f; // 인내심이 이 비율 이상 남으면 보너스
    public int timeOverPenalty         = -5;
    public int wrongDrinkPenalty       = -10;
    public int brokenDrinkPenalty      = -20;

    [Header("UI")]
    //[SerializeField] Text  scoreText;        // 현재 점수 텍스트
    [SerializeField] Slider scoreSlider;     // 만족도 게이지 (0~100 기준)
    [SerializeField] GameObject gameOverPanel;  // 게임오버 패널
    [SerializeField] GameObject daySummaryPanel; // 하루 결산 패널
    [SerializeField] TextMeshProUGUI dayText;           // 날짜 텍스트 (2020년(1년차) 여름 등)
    [SerializeField] TextMeshProUGUI summaryText;       // 만족도/손님/음료 등 결산 내용 텍스트

    [Header("정산창 슬라이드 애니메이션")]
    [SerializeField] float summaryPanelSlideDuration = 0.35f;
    const float SUMMARY_PANEL_HIDDEN_Y = -1085f;
    const float SUMMARY_PANEL_SHOWN_Y  = 0f;

    private RectTransform daySummaryRect;
    private Coroutine summaryPanelRoutine;

    // 런타임 상태
    private int currentScore;
    private int drinksMade;
    private int customersServedOk;
    private int customersServedFail;
    private bool isGameOver = false;
    private bool isDaySummaryShown = false;

    // 하루가 끝날 때마다 그 날의 만족도를 더해가는 누적 만족도 (여러 날에 걸쳐 유지/저장됨)
    private int totalSatisfaction;

    // 패널을 띄운 바로 그 클릭이 곧바로 "다음으로 진행" 클릭으로 오인되지 않도록,
    // 한 번 손을 뗄 때까지는 새 클릭으로 치지 않는다 (issue #5)
    private bool waitingForClickRelease = false;

    // 1일차 첫 정산창의 누적 만족도 안내 대사가 나오는 동안 true - "아무 곳이나 클릭하면
    // 다음 날" 안전장치가 대사를 가로채지 못하도록 막는 용도
    private bool isShowingFirstHint = false;

    // -------------------------------------------------------
    // PlayerPrefs 키
    // -------------------------------------------------------
    const string KEY_DAY_INDEX          = "SavedDayIndex";
    const string KEY_GAUGE_TOTAL        = "GaugeTotal";  // 특별 손님 게이지 누적 (다음 작업)
    const string KEY_TOTAL_SATISFACTION = "TotalSatisfaction"; // 누적 만족도

    private void Awake()
    {
        instance = this;

        if (daySummaryPanel != null)
            daySummaryRect = daySummaryPanel.GetComponent<RectTransform>();
    }

    // -------------------------------------------------------
    // 하루 시작 시 초기화 (DayManager.OpenShop()에서 호출)
    // -------------------------------------------------------
    public void InitDay()
    {
        // 원인 진단용 로그 - 하루 도중에 예상치 못하게 다시 호출되면(카운트가 0으로 리셋됨) 여기서 잡힌다
        Debug.Log($"[Satisfaction] InitDay 호출됨 (초기화 직전 customersServedOk={customersServedOk})");

        currentScore       = startScore;
        drinksMade         = 0;
        customersServedOk  = 0;
        customersServedFail = 0;
        isGameOver         = false;
        isDaySummaryShown  = false;
        waitingForClickRelease = false;
        isShowingFirstHint = false;

        UpdateUI();

        if (gameOverPanel != null)  gameOverPanel.SetActive(false);

        if (daySummaryPanel != null)
        {
            if (summaryPanelRoutine != null)
            {
                StopCoroutine(summaryPanelRoutine);
                summaryPanelRoutine = null;
            }

            daySummaryPanel.SetActive(false);

            if (daySummaryRect != null)
            {
                Vector2 pos = daySummaryRect.anchoredPosition;
                pos.y = SUMMARY_PANEL_HIDDEN_Y;
                daySummaryRect.anchoredPosition = pos;
            }
        }
    }

    // -------------------------------------------------------
    // 음료 결과 보고 — GameManager.CheckCustomerOrder()에서 호출
    // -------------------------------------------------------

    // 올바른 음료를 냈을 때
    public void ReportCorrectDrink(bool isSpecialCustomer, float remainingAffinityRatio)
    {
        // 원인 진단용 로그 - "특별손님이 만족한 손님으로 안 세어짐" 재현 시 정확한 지점을 확인하기 위함
        if (isGameOver)
        {
            Debug.LogWarning($"[Satisfaction] ReportCorrectDrink 호출되었지만 isGameOver=true라서 무시됨 (special={isSpecialCustomer})");
            return;
        }

        int delta = correctDrinkScore;
        if (isSpecialCustomer)   delta += correctSpecialBonus;
        if (remainingAffinityRatio >= timeBonusThreshold)  delta += timeBonusScore;

        ApplyScore(delta);
        customersServedOk++;
        drinksMade++;

        Debug.Log($"[Satisfaction] ReportCorrectDrink 완료 (special={isSpecialCustomer}) -> customersServedOk={customersServedOk}");
    }

    // 잘못된 음료를 냈을 때 (손님이 25% 확률로 그냥 가져감)
    public void ReportWrongDrink()
    {
        if (isGameOver) return;
        ApplyScore(wrongDrinkPenalty);
        customersServedFail++;
        drinksMade++;
    }

    // 망친 음료 (어떤 레시피와도 일치하지 않아 손님이 바로 퇴장)
    public void ReportBrokenDrink()
    {
        if (isGameOver) return;
        ApplyScore(brokenDrinkPenalty);
        customersServedFail++;
    }

    // 시간 초과 (인내심 0 도달)
    public void ReportTimeOver()
    {
        if (isGameOver) return;
        ApplyScore(timeOverPenalty);
        customersServedFail++;
    }

    // -------------------------------------------------------
    // 내부 점수 적용 + 게임오버 체크
    // -------------------------------------------------------
    void ApplyScore(int delta)
    {
        currentScore += delta;
        currentScore = Mathf.Max(currentScore, 0); // 음수 방지

        UpdateUI();

        if (currentScore < gameOverThreshold)
        {
            TriggerGameOver();
        }
    }

    void UpdateUI()
    {
        //if (scoreText != null)
        //    scoreText.text = currentScore.ToString();

        if (scoreSlider != null)
            scoreSlider.value = (float)currentScore / 100f;
    }

    private void Update()
    {
        if (!isGameOver && !isDaySummaryShown) return;

        // 누적 만족도 안내 대사가 나오는 동안에는 "아무 곳이나 클릭하면 다음 날" 안전장치가
        // 오작동해 대사를 건너뛰고 곧바로 다음 날로 넘어가 버리므로, 그동안은 막아둔다.
        if (isShowingFirstHint) return;

        // 패널을 띄운 그 클릭이 곧바로 "진행" 클릭으로 오인되지 않도록,
        // 마우스/터치를 한 번 뗄 때까지는 무시한다 (issue #5)
        if (waitingForClickRelease)
        {
            if (!Input.GetMouseButton(0) && Input.touchCount == 0)
                waitingForClickRelease = false;
            return;
        }

        if (Input.GetMouseButtonDown(0) || Input.touchCount > 0)
        {
            if (isGameOver) OnClickRetry();
            else if (isDaySummaryShown) OnClickNextDay();
        }
    }

    // -------------------------------------------------------
    // 게임오버
    // -------------------------------------------------------
    void TriggerGameOver()
    {
        if (isGameOver) return;
        isGameOver = true;

        Debug.Log($"[GameOver] score={currentScore}");

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        // 게임 전체를 정지 (Time.deltaTime을 쓰는 모든 타이머/애니메이션이 함께 멈춘다) - issue #4
        Time.timeScale = 0f;

        // 지금 막 누르고 있는 클릭(게임오버를 유발한 바로 그 클릭)으로 즉시 재시작되지 않도록 함 (issue #5)
        waitingForClickRelease = Input.GetMouseButton(0) || Input.touchCount > 0;
    }

    // "다시하기" 버튼 — 게임오버 패널 버튼에 연결 (혹은 게임오버 중 화면 클릭 시 자동 호출)
    public void OnClickRetry()
    {
        isGameOver = false;
        Time.timeScale = 1f;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        // 날짜를 되돌리지 않고 오늘 일차를 다시 시작
        if (DayManager.instance != null)
            DayManager.instance.RestartCurrentDay();
    }

    // "게임 종료" 버튼 — 게임오버 패널 버튼에 연결
    public void OnClickQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // 하루가 끝날 때 그 날의 만족도를 누적 만족도에 더한다.
    // DayManager.CloseShop()에서 저장(SaveProgress)하기 전에 먼저 호출해야
    // 오늘 점수가 저장 데이터에 반영된다.
    public void AccumulateDayScore()
    {
        totalSatisfaction += currentScore;
    }

    // 저장된 누적 만족도를 불러와 게임 시작 시 1회 세팅할 때 사용 (DayManager.Start()에서 호출)
    public void SetTotalSatisfaction(int value)
    {
        totalSatisfaction = value;
    }

    public int TotalSatisfaction => totalSatisfaction;

    // -------------------------------------------------------
    // 하루 결산 표시 (DayManager.CloseShop()에서 호출)
    // -------------------------------------------------------
    public void ShowDaySummary(string dayLabel)
    {
        if (daySummaryPanel != null)
        {
            if (summaryPanelRoutine != null) StopCoroutine(summaryPanelRoutine);
            summaryPanelRoutine = StartCoroutine(SlideSummaryPanel(true));
        }

        // 원인 진단용 로그 - 정산창에 실제로 표시되는 순간의 값을 확인
        Debug.Log($"[Satisfaction] ShowDaySummary 표시 -> customersServedOk={customersServedOk}, customersServedFail={customersServedFail}");

        if (dayText != null)
        {
            dayText.text = dayLabel;
        }

        if (summaryText != null)
        {
            summaryText.text =
                $"만족도: {currentScore}점\n" +
                $"누적 만족도: {totalSatisfaction}점\n" +
                $"제작한 음료: {drinksMade}개\n" +
                $"만족한 손님: {customersServedOk}명\n" +
                $"불만족한 손님: {customersServedFail}명";
        }

        UnlockedIngredientsUI.instance?.Refresh();

        // 1일차(2020년 봄) 첫 정산창에서만 뜨는 누적 만족도 안내 대사
        if (DayManager.instance != null && DayManager.instance.currentDayIndex == 0)
        {
            StartCoroutine(PlayFirstSummaryHint());
        }

        // "다음 날" 버튼이 씬에 없거나 연결이 안 되어 있어도 진행할 수 있도록,
        // 화면 아무 곳이나 클릭하면 다음 날로 넘어가는 안전장치 추가 (issue #3)
        isDaySummaryShown = true;
        waitingForClickRelease = Input.GetMouseButton(0) || Input.touchCount > 0;
    }

    // 1일차에 처음으로 정산창을 볼 때만 나오는 누적 만족도 관련 대사(클릭으로 넘김)
    System.Collections.IEnumerator PlayFirstSummaryHint()
    {
        if (MessageUI.instance == null) yield break;

        isShowingFirstHint = true;

        bool advanced = false;
        MessageUI.instance.ShowUntilAdvance(MessageUI.Speaker.Seoi, "근데 저 누적 만족도는 뭘까?", () => advanced = true);
        yield return new WaitUntil(() => advanced);

        advanced = false;
        MessageUI.instance.ShowUntilAdvance(MessageUI.Speaker.Baram, "글쎄? 어쨌든 많이 채우면 좋지 않을까?", () => advanced = true);
        yield return new WaitUntil(() => advanced);

        isShowingFirstHint = false;
    }

    // "다음 날" 버튼 — 결산 패널 버튼에 연결 (혹은 정산창 표시 중 화면 클릭 시 자동 호출)
    public void OnClickNextDay()
    {
        isDaySummaryShown = false;

        if (daySummaryPanel != null)
        {
            if (summaryPanelRoutine != null) StopCoroutine(summaryPanelRoutine);
            summaryPanelRoutine = StartCoroutine(SlideDownThenAdvance());
        }
        else if (DayManager.instance != null)
        {
            DayManager.instance.AdvanceToNextDay();
        }
    }

    // 정산창이 화면 밖으로 완전히 내려간 뒤에야 다음 날(스토리 영상 등)로 넘어간다 -
    // 그래야 영상이 정산창과 겹쳐 보이지 않는다.
    IEnumerator SlideDownThenAdvance()
    {
        yield return SlideSummaryPanel(false);

        if (DayManager.instance != null)
            DayManager.instance.AdvanceToNextDay();
    }

    // 정산창을 y=-1085(화면 밖)와 y=0(화면 중앙) 사이로 슬라이드시킨다.
    IEnumerator SlideSummaryPanel(bool show)
    {
        if (daySummaryRect == null)
        {
            daySummaryPanel.SetActive(show);
            yield break;
        }

        float startY = show ? SUMMARY_PANEL_HIDDEN_Y : SUMMARY_PANEL_SHOWN_Y;
        float endY   = show ? SUMMARY_PANEL_SHOWN_Y  : SUMMARY_PANEL_HIDDEN_Y;

        if (show) daySummaryPanel.SetActive(true);

        Vector2 pos = daySummaryRect.anchoredPosition;
        pos.y = startY;
        daySummaryRect.anchoredPosition = pos;

        float t = 0f;
        while (t < summaryPanelSlideDuration)
        {
            // 게임오버로 Time.timeScale이 0이어도 애니메이션은 끊기지 않아야 하므로 unscaledDeltaTime 사용
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / summaryPanelSlideDuration);
            float eased = 1f - Mathf.Pow(1f - p, 3f); // ease-out: 빠르게 튀어오르다 부드럽게 도착
            pos.y = Mathf.Lerp(startY, endY, eased);
            daySummaryRect.anchoredPosition = pos;
            yield return null;
        }

        pos.y = endY;
        daySummaryRect.anchoredPosition = pos;

        if (!show) daySummaryPanel.SetActive(false);

        summaryPanelRoutine = null;
    }

    // -------------------------------------------------------
    // PlayerPrefs 저장 / 불러오기
    // -------------------------------------------------------
    public static void SaveProgress(int dayIndex, int gaugeTotal, int totalSatisfaction)
    {
        PlayerPrefs.SetInt(KEY_DAY_INDEX,          dayIndex);
        PlayerPrefs.SetInt(KEY_GAUGE_TOTAL,        gaugeTotal);
        PlayerPrefs.SetInt(KEY_TOTAL_SATISFACTION, totalSatisfaction);
        PlayerPrefs.Save();
        Debug.Log($"[Save] day={dayIndex}, gauge={gaugeTotal}, totalSatisfaction={totalSatisfaction}");
    }

    public static (int dayIndex, int gaugeTotal, int totalSatisfaction) LoadProgress()
    {
        int day   = PlayerPrefs.GetInt(KEY_DAY_INDEX,          0);
        int gauge = PlayerPrefs.GetInt(KEY_GAUGE_TOTAL,        0);
        int total = PlayerPrefs.GetInt(KEY_TOTAL_SATISFACTION, 0);
        Debug.Log($"[Load] day={day}, gauge={gauge}, totalSatisfaction={total}");
        return (day, gauge, total);
    }

    public static void DeleteSave()
    {
        PlayerPrefs.DeleteKey(KEY_DAY_INDEX);
        PlayerPrefs.DeleteKey(KEY_GAUGE_TOTAL);
        PlayerPrefs.DeleteKey(KEY_TOTAL_SATISFACTION);
        PlayerPrefs.Save();
        Debug.Log("[Save] deleted");
    }

    // 외부에서 현재 점수를 읽을 때
    public int CurrentScore => currentScore;
    public bool IsGameOver  => isGameOver;
}
