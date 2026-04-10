using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Recipe", menuName = "Drink/Recipe")]
public class RecipeSO : ScriptableObject
{
    public string drinkName;
    public List<IngredientType> ingredients;
    public Sprite sprite;
}
