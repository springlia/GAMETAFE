using System.Collections.Generic;
using UnityEngine;

public enum Season
{
    Spring, // 봄
    Summer, // 여름
    Autumn, // 가을
    Winter  // 겨울
}

// 기획서의 "N년차 N일" 한 칸에 해당하는 데이터.
[CreateAssetMenu(fileName = "New Day", menuName = "Cafe/Day Data")]
public class DayDataSO : ScriptableObject
{
    [Header("날짜 정보")]
    public int yearIndex = 1;          // 1년차 / 2년차 / 3년차
    public Season season = Season.Spring;

    [Header("손님 구성")]
    [Tooltip("이 날 등장하는 일반 손님 수 (랜덤 풀에서 추첨)")]
    public int normalCustomerCount = 5;

    [Tooltip("이 날 등장하는 특별 손님들 (순서대로 등장, 정해진 순서)")]
    public List<CustomerSO> specialCustomers = new List<CustomerSO>();

    [Header("이 날 새로 해금되는 재료")]
    public List<IngredientType> unlockedIngredients = new List<IngredientType>();

    [Header("이 날 새로 해금되는 레시피")]
    public List<RecipeSO> unlockedRecipes = new List<RecipeSO>();

    public string GetDisplayLabel()
    {
        return $"{GetCalendarYear()}년({yearIndex}년차) {SeasonToKorean(season)}";
    }

    // 1년차 -> 2020년, 2년차 -> 2021년, 3년차 -> 2022년
    public int GetCalendarYear()
    {
        return 2019 + yearIndex;
    }

    public static string SeasonToKorean(Season s)
    {
        switch (s)
        {
            case Season.Spring: return "봄";
            case Season.Summer: return "여름";
            case Season.Autumn: return "가을";
            case Season.Winter: return "겨울";
            default: return "";
        }
    }
}
