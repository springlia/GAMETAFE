using UnityEngine;
using UnityEngine.EventSystems;

// 레시피북 스크롤뷰 안의 음료 아이콘 한 칸에 붙는 스크립트.
// 클릭하면 RecipeBookManager에게 이 레시피가 선택되었음을 알린다.
public class RecipeBookItem : MonoBehaviour, IPointerClickHandler
{
    private RecipeSO recipe;
    public RecipeSO Recipe => recipe;

    public void Setup(RecipeSO recipe)
    {
        this.recipe = recipe;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        RecipeBookManager.instance?.OnRecipeItemClicked(recipe);
    }
}
