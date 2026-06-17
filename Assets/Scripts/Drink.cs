using UnityEngine;

public class Drink : MonoBehaviour
{
    private void OnMouseDown()
    {
        GameManager.instance.CheckCustomerOrder();
    }
}
