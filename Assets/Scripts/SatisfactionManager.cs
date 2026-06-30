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
    [SerializeField] TextMeshProUGUI summaryText;       // 결산 내용 텍스트

    // 런타임 상태
    private int currentScore;
    private int drinksMade;
    private int customersServedOk;
    private int customersServedFail;
    private bool isGameOver = false;

    // -------------------------------------------------------
    // PlayerPrefs 키
    // -------------------------------------------------------
    const string KEY_DAY_INDEX   = "SavedDayIndex";
    const string KEY_GAUGE_TOTAL = "GaugeTotal";  // 특별 손님 게이지 누적 (다음 작업)

    private void Awake()
    {
        instance = this;
    }

    // -------------------------------------------------------
    // 하루 시작 시 초기화 (DayManager.OpenShop()에서 호출)
    // -------------------------------------------------------
    public void InitDay()
    {
        currentScore       = startScore;
        drinksMade         = 0;
        customersServedOk  = 0;
        customersServedFail = 0;
        isGameOver         = false;

        UpdateUI();

        if (gameOverPanel != null)  gameOverPanel.SetActive(false);
        if (daySummaryPanel != null) daySummaryPanel.SetActive(false);
    }

    // -------------------------------------------------------
    // 음료 결과 보고 — GameManager.CheckCustomerOrder()에서 호출
    // -------------------------------------------------------

    // 올바른 음료를 냈을 때
    public void ReportCorrectDrink(bool isSpecialCustomer, float remainingAffinityRatio)
    {
        if (isGameOver) return;

        int delta = correctDrinkScore;
        if (isSpecialCustomer)   delta += correctSpecialBonus;
        if (remainingAffinityRatio >= timeBonusThreshold)  delta += timeBonusScore;

        ApplyScore(delta);
        customersServedOk++;
        drinksMade++;
    }

    // 잘못된 음료를 냈을 때 (손님이 25% 확률로 그냥 가져감)
    public void ReportWrongDrink()
    {
        if (isGameOver) return;
        ApplyScore(wrongDrinkPenalty);
        customersServedFail++;
        drinksMade++;
    }

    // 망친 음료 (손님이 재제작 요구)
    public void ReportBrokenDrink()
    {
        if (isGameOver) return;
        ApplyScore(brokenDrinkPenalty);
        // drinksMade는 재제작 완료 후에 카운트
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
    }

    // "다시하기" 버튼 — 게임오버 패널 버튼에 연결
    public void OnClickRetry()
    {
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

    // -------------------------------------------------------
    // 하루 결산 표시 (DayManager.CloseShop()에서 호출)
    // -------------------------------------------------------
    public void ShowDaySummary(string dayLabel)
    {
        if (daySummaryPanel != null)
            daySummaryPanel.SetActive(true);

        if (summaryText != null)
        {
            summaryText.text =
                $"{dayLabel}\n\n" +
                $"만족도: {currentScore}점\n" +
                $"제작한 음료: {drinksMade}개\n" +
                $"만족한 손님: {customersServedOk}명\n" +
                $"불만족한 손님: {customersServedFail}명";
        }
    }

    // "다음 날" 버튼 — 결산 패널 버튼에 연결
    public void OnClickNextDay()
    {
        if (daySummaryPanel != null)
            daySummaryPanel.SetActive(false);

        if (DayManager.instance != null)
            DayManager.instance.AdvanceToNextDay();
    }

    // -------------------------------------------------------
    // PlayerPrefs 저장 / 불러오기
    // -------------------------------------------------------
    public static void SaveProgress(int dayIndex, int gaugeTotal)
    {
        PlayerPrefs.SetInt(KEY_DAY_INDEX,   dayIndex);
        PlayerPrefs.SetInt(KEY_GAUGE_TOTAL, gaugeTotal);
        PlayerPrefs.Save();
        Debug.Log($"[Save] day={dayIndex}, gauge={gaugeTotal}");
    }

    public static (int dayIndex, int gaugeTotal) LoadProgress()
    {
        int day   = PlayerPrefs.GetInt(KEY_DAY_INDEX,   0);
        int gauge = PlayerPrefs.GetInt(KEY_GAUGE_TOTAL, 0);
        Debug.Log($"[Load] day={day}, gauge={gauge}");
        return (day, gauge);
    }

    public static void DeleteSave()
    {
        PlayerPrefs.DeleteKey(KEY_DAY_INDEX);
        PlayerPrefs.DeleteKey(KEY_GAUGE_TOTAL);
        PlayerPrefs.Save();
        Debug.Log("[Save] deleted");
    }

    // 외부에서 현재 점수를 읽을 때
    public int CurrentScore => currentScore;
    public bool IsGameOver  => isGameOver;
}
