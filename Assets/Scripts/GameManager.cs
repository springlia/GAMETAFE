using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;
using JetBrains.Annotations;
using System.Linq;

public enum IngredientType
{
    Shot = 1,
    Water = 2,
    Ice = 3,
    Milk = 4,
    Sparkling = 5,
    Strawberry = 6,
    Orange = 7,
    IceTeaPeach = 8,
    IceTeaLemon = 9,
    SugarSyrup = 10,
    HazelnutSyrup = 11,
    CaramelSyrup = 12,
    VanillaSyrup = 13,
    MatchaPowder = 14,
    Icecream = 15,
    Bread = 16
}

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    public List<IngredientType> selectedIngredients = new List<IngredientType>();
    public List<RecipeSO> recipes = new List<RecipeSO>();

    private void Awake()
    {
        instance = this;
    }

    public void AddIngredient(IngredientType type)
    {

        if (selectedIngredients.Count >= 4)
        {
            Debug.Log("더 넣으면 코드맛되고말거야");
            return;
        }

        selectedIngredients.Add(type);

        Debug.Log("현재 선택 : " + string.Join(", ", selectedIngredients));
    }

    public void CheckRecipe()
    {
        var sortedSelected = new List<IngredientType>(selectedIngredients);
        sortedSelected.Sort();


        foreach (var recipe in recipes)
        {
            var sortedRecipe = new List<IngredientType>(recipe.ingredients);
            sortedRecipe.Sort();

            if (sortedSelected.Count == sortedRecipe.Count &&
                sortedSelected.SequenceEqual(sortedRecipe))
            {
                Debug.Log("완성된 음료: " + recipe.drinkName);
                ResetIngredients();
                return;
            }
        }

        Debug.Log("꽝 음료 탄생... 집사는 먹지 않을까?");
        ResetIngredients();
    }

    public void ResetIngredients()
    {
        selectedIngredients.Clear();
        Debug.Log("재료 초기화되었지롱");
    }
}
