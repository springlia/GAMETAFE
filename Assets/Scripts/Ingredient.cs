using UnityEngine;

public class Ingredient : MonoBehaviour
{
    public IngredientType ingredientType;

    private void OnMouseDown()
    {
        Sprite ingredientSprite = GetComponent<SpriteRenderer>().sprite;
        GameManager.instance.AddIngredient(ingredientType, ingredientSprite);
    }
}
