using TMPro;
using UnityEngine;

public class CoinWallet : MonoBehaviour
{
    [SerializeField] private int startingCoins = 999;
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private string textPrefix = "Coins: ";

    private int currentCoins;

    private void Awake()
    {
        if (startingCoins < 0)
        {
            Debug.LogError("CoinWallet: Starting Coins cannot be negative in the Inspector.");
        }

        currentCoins = Mathf.Max(0, startingCoins);
    }

    private void Start()
    {
        if (coinsText == null)
        {
            Debug.LogError("CoinWallet: drag the coins text (TextMeshPro) into the Coins Text field in the Inspector.");
        }

        UpdateCoinsText();
    }

    public int GetCoins()
    {
        return currentCoins;
    }

    public bool CanAfford(int amount)
    {
        return amount >= 0 && currentCoins >= amount;
    }

    public bool Spend(int amount)
    {
        if (!CanAfford(amount))
        {
            Debug.LogWarning("CoinWallet: not enough coins. Needed " + amount + ", have " + currentCoins + ".");
            return false;
        }

        currentCoins -= amount;
        UpdateCoinsText();
        return true;
    }

    public void Add(int amount)
    {
        if (amount < 0)
        {
            Debug.LogError("CoinWallet: Add needs a positive amount. Use Spend to remove coins.");
            return;
        }

        currentCoins += amount;
        UpdateCoinsText();
    }

    private void UpdateCoinsText()
    {
        if (coinsText == null)
        {
            return;
        }

        coinsText.text = textPrefix + currentCoins;
    }
}
