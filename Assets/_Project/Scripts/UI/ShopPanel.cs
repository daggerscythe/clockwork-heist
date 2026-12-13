using TMPro;
using UnityEngine;
using UnityEngine.UI;

// the black market list where coins buy gadgets and upgrades
public class ShopPanel : MonoBehaviour
{
    [SerializeField] private ShopStock stock; // what is on sale and the prices
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private PlayerHealth playerHealth; // filled up when max health is bought
    [SerializeField] private Button rowTemplate; // hidden button in the scroll content copied once per item
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text messageText; // what the last click did
    [SerializeField] private string priceColor = "#F0C478"; // amber for prices like the gadget counts
    [SerializeField] private string ownedColor = "#7FB8A0"; // verdigris for an upgrade bought to its top tier

    private Button[] rows; // one button per item in stock order

    // the open shop or null so esc can close it like a menu layer
    public static ShopPanel Showing { get; private set; }

    // copies the row template once per item the first time the shop opens
    private void Awake()
    {
        rowTemplate.gameObject.SetActive(false);
        rows = new Button[stock.items.Length];
        for (int i = 0; i < rows.Length; i++)
        {
            ShopItem item = stock.items[i];
            rows[i] = Instantiate(rowTemplate, rowTemplate.transform.parent);
            rows[i].onClick.AddListener(() => Buy(item));
            rows[i].gameObject.SetActive(true);
        }
    }

    // a scene change never leaves a closed shop counted as open
    private void OnDestroy()
    {
        if (Showing == this) Showing = null;
    }

    // shows the list takes the controls away and frees the cursor
    public void Open()
    {
        gameObject.SetActive(true);
        Showing = this;
        GameManager.Instance.SetPlayerInput(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        messageText.text = "";
        Refresh();
    }

    // the back button and esc give the controls back and lock the mouse again
    public void Close()
    {
        Showing = null;
        gameObject.SetActive(false);
        GameManager.Instance.SetPlayerInput(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // buys one of an item if the coins are enough and keeps it in the save
    private void Buy(ShopItem item)
    {
        int price = PriceOf(item);
        if (price < 0) return;

        // a full bag takes no more tonics so nothing is spent
        if (item.isTonic && inventory.TonicsFull)
        {
            Sfx.Ui(Sfx.Bank.shopDenied);
            messageText.text = "You can't carry more tonics";
            return;
        }

        if (!inventory.Spend(price))
        {
            Sfx.Ui(Sfx.Bank.shopDenied);
            messageText.text = "Not enough coins";
            return;
        }

        if (item.isUpgrade) RunState.AddUpgrade(item.upgrade);
        else if (item.isTonic) inventory.AddTonic();
        else inventory.Add(item.gadget, 1);

        // more max health starts out full
        if (item.isUpgrade && item.upgrade == Upgrade.MaxHealth) playerHealth.Restore();

        Sfx.Ui(Sfx.Bank.shopBuy);
        messageText.text = "Bought " + item.title;
        GameManager.Instance.SaveAgain();
        Refresh();
    }

    // coins for the next purchase of an item or below 0 once an upgrade is at its top tier
    private int PriceOf(ShopItem item)
    {
        if (!item.isUpgrade) return item.prices[0];
        int level = RunState.UpgradeLevel(item.upgrade);
        return level < item.prices.Length ? item.prices[level] : -1;
    }

    // writes the coins and every row with its price and what the player already has
    private void Refresh()
    {
        coinsText.text = "Coins: " + inventory.Coins;
        for (int i = 0; i < rows.Length; i++)
        {
            ShopItem item = stock.items[i];
            int price = PriceOf(item);
            rows[i].interactable = price >= 0;
            rows[i].GetComponentInChildren<TMP_Text>().text = RowTitle(item, price) + "\n<size=70%>" + item.description + "</size>";
        }
    }

    // the first line of a row with the count or tier and the price
    private string RowTitle(ShopItem item, int price)
    {
        string title = item.title;
        if (item.isTonic) title += "  (you have " + inventory.Tonics + " of " + inventory.MaxTonics + ")";
        else if (!item.isUpgrade) title += "  (you have " + inventory.CountText(item.gadget) + ")";
        else if (price >= 0 && item.prices.Length > 1) title += "  tier " + (RunState.UpgradeLevel(item.upgrade) + 1) + " of " + item.prices.Length;

        string tail = price >= 0 ? "<color=" + priceColor + ">" + price + " coins</color>" : "<color=" + ownedColor + ">Owned</color>";
        return title + "   " + tail;
    }
}