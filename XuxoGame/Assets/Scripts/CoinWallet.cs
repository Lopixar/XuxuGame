using TMPro;
using UnityEngine;

public class CoinWallet : MonoBehaviour
{
    [SerializeField] private int startingCoins = 100;
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private string textPrefix = "Coins: ";

    private int currentCoins;

    // Coins gained during the level (starting coins not included), for the score.
    public int TotalEarned { get; private set; }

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

    // Free coins (tutorial): they do not count for the score.
    public void Grant(int amount)
    {
        currentCoins += amount;
        UpdateCoinsText();
    }

    public void Add(int amount)
    {
        if (amount < 0)
        {
            Debug.LogError("CoinWallet: Add needs a positive amount. Use Spend to remove coins.");
            return;
        }

        currentCoins += amount;
        TotalEarned += amount;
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
