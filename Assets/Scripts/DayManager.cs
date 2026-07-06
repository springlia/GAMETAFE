using System.Collections.Generic;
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

    [Header("배경 스프라이트 (낮/저녁/밤)")]
    [SerializeField] SpriteRenderer hallBackgroundRenderer;
    [SerializeField] Sprite morningSprite;
    [SerializeField] Sprite eveningSprite;
    [SerializeField] Sprite nightSprite;

    [Header("팻말 오브젝트 (OPEN/CLOSED 스프라이트 토글)")]
    [SerializeField] SpriteRenderer signRenderer;
    [SerializeField] Sprite signOpenSprite;
    [SerializeField] Sprite signClosedSprite;

    // 현재 진행 상태
    public int currentDayIndex = 0; // schedule 리스트 인덱스 (0부터 시작, 0 = 1년차 1일)
    public TimeOfDay currentTimeOfDay = TimeOfDay.Closed;
    public bool isShopOpen = false;

    private List<CustomerSO> todayQueue = new List<CustomerSO>();
    private int todayCustomerTotal = 0;
    private int todayCustomerServed = 0;

    // 현재 특별 게스트 게이지 총합(PlayerPrefs를 통해 유지됨)
    // 특별한 고객의 이야기가 해결되면 DialogueManager가 증가
    public int gaugeTotal = 0;

    public DayDataSO CurrentDay => (currentDayIndex >= 0 && currentDayIndex < schedule.Count)
        ? schedule[currentDayIndex]
        : null;

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        // Load saved progress on startup
        var (savedDay, savedGauge) = SatisfactionManager.LoadProgress();
        currentDayIndex = savedDay;
        gaugeTotal      = savedGauge;

        SetTimeOfDay(TimeOfDay.Closed);
    }

    // ---------------------------------------------------
    // 팻말 클릭 시 호출 (오픈/마감 토글)
    // ---------------------------------------------------
    public void OnClickSign()
    {
        if (!isShopOpen)
        {
            OpenShop();

            // 튜토리얼: 팻말 클릭 알림 (Hall_OpenSign -> Hall_CustomerArrived로 진행)
            TutorialManager.instance?.OnSignClicked();
        }
        else
        {
            // 영업 중에는 손님이 다 끝나야 마감 가능 (CloseShop은 내부적으로만 호출되도록)
            Debug.Log("아직 영업 중입니다.");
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

        // 이 날 해금되는 재료/레시피 반영
        ApplyDayUnlocks(day);

        // 오늘의 손님 줄 구성: 일반 손님 + 특별 손님(순서 고정), 그 다음 랜덤하게 섞을지는
        // 기획 의도상 특별 손님은 중간/끝에 등장하는 편이 자연스러우므로 일단 일반 -> 특별 순서로 둔다.
        // 필요하면 ShuffleNormalAmongSpecial() 등으로 추후 조정 가능.
        todayQueue.Clear();

        for (int i = 0; i < day.normalCustomerCount; i++)
        {
            todayQueue.Add(GetRandomNormalCustomer());
        }

        foreach (var special in day.specialCustomers)
        {
            todayQueue.Add(special);
        }

        todayCustomerTotal = todayQueue.Count;
        todayCustomerServed = 0;

        isShopOpen = true;
        SetSign(true);
        SetTimeOfDay(TimeOfDay.Morning);

        // 새 날의 만족도 점수 재설정
        if (SatisfactionManager.instance != null)
            SatisfactionManager.instance.InitDay();

        Debug.Log($"[{day.GetDisplayLabel()}] 영업 시작. 오늘 손님 수: {todayCustomerTotal}");

        // 오늘 대기열의 첫 번째 고객에게 즉시 서비스 제공
        RequestNextCustomer();
    }

    CustomerSO GetRandomNormalCustomer()
    {
        if (normalCustomerPool == null || normalCustomerPool.Count == 0)
        {
            Debug.LogWarning("일반 손님 풀이 비어 있습니다.");
            return null;
        }
        return normalCustomerPool[Random.Range(0, normalCustomerPool.Count)];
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
        // unlockedIngredients는 주방 오브젝트 활성화 등 별도 처리가 필요하면
        // 여기서 이벤트를 쏴서 KitchenUnlockManager 같은 곳에서 받아 처리
    }

    // ---------------------------------------------------
    // 손님 한 명 응대 완료(만족/불만족 모두 포함) 시 호출
    // ---------------------------------------------------
    public void OnCustomerServed()
    {
        todayCustomerServed++;

        UpdateTimeOfDayByProgress();

        if (todayCustomerServed >= todayCustomerTotal)
        {
            EndOfDayReady();
        }
        else
        {
            RequestNextCustomer();
        }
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
    void EndOfDayReady()
    {
        Debug.Log("오늘의 장사가 끝났다. 팻말을 뒤집어 영업을 종료하자.");
        // TODO: 실제 UI 멘트 출력은 DialogueUI 쪽에서 처리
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

        CloseShop();
    }

    void CloseShop()
    {
        isShopOpen = false;
        SetSign(false);
        SetTimeOfDay(TimeOfDay.Closed);

        // 요약을 표시하기 전에 진행 상황 저장
        SatisfactionManager.SaveProgress(currentDayIndex, gaugeTotal);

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
        currentDayIndex++;

        if (currentDayIndex >= schedule.Count)
        {
            TriggerEnding();
            return;
        }

        Debug.Log($"다음 날: {CurrentDay.GetDisplayLabel()}");
    }

    void TriggerEnding()
    {
        Debug.Log("12일차 종료. 엔딩 시작.");
        SatisfactionManager.DeleteSave();
        // TODO: 엔딩 씬/시퀀스 호출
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

    // ---------------------------------------------------
    // 배경 / 팻말 표시
    // ---------------------------------------------------
    void SetTimeOfDay(TimeOfDay time)
    {
        currentTimeOfDay = time;

        if (hallBackgroundRenderer == null) return;

        switch (time)
        {
            case TimeOfDay.Morning:
                hallBackgroundRenderer.sprite = morningSprite;
                break;
            case TimeOfDay.Evening:
                hallBackgroundRenderer.sprite = eveningSprite;
                break;
            case TimeOfDay.Night:
            case TimeOfDay.Closed:
                hallBackgroundRenderer.sprite = nightSprite;
                break;
        }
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
