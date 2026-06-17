using UnityEngine;

[CreateAssetMenu(fileName = "New Customer", menuName = "Cafe/Customer")]
public class CustomerSO : ScriptableObject
{
    public string customerName;
    public Sprite customerSprite;

    public RecipeSO orderDrink;
    public RecipeSO[] possibleDrinks;

    [Range(0, 100)]
    public int satisfaction;

    [TextArea]
    public string[] orderLines;

    [TextArea]
    public string successLine;

    [TextArea]
    public string failLine;

    [TextArea]
    public string wrongDrinkLine;

    public void PickRandomDrink()
    {
        if (possibleDrinks == null || possibleDrinks.Length == 0)
        {
            orderDrink = null;
            return;
        }

        orderDrink = possibleDrinks[Random.Range(0, possibleDrinks.Length)];
    }

    public string GetRandomOrderLine()
    {
        if (orderLines == null || orderLines.Length == 0)
            return "";

        string line = orderLines[Random.Range(0, orderLines.Length)];

        return line.Replace("{drink}", orderDrink.drinkName);
    }
}