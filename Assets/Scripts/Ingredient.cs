using UnityEngine;

public class Ingredient : MonoBehaviour
{
    //public int ingredientCode; //재료 코드
    public IngredientType ingredientType;

    private void OnMouseDown()
    {
        //Debug.Log("선택한 재료 코드: " + ingredientCode);
        GameManager.instance.AddIngredient(ingredientType);
    }
}
