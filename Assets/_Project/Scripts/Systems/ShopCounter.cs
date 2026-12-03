using UnityEngine;

// the black market counter where e opens the shop
public class ShopCounter : MonoBehaviour
{
    [SerializeField] private string prompt = "Browse the black market"; // what the e prompt says at the counter

    // what the e prompt says at the counter
    public string Prompt => prompt;

    // opens the shop list on the hud
    public void Open()
    {
        FindAnyObjectByType<ShopPanel>(FindObjectsInactive.Include).Open();
    }
}