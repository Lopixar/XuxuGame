using TMPro;
using UnityEngine;

public class PlayerBase : MonoBehaviour
{
    [SerializeField] private int maxHealth = 20;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private string textPrefix = "HP: ";
    [SerializeField] private Vector2Int sizeInTiles = new Vector2Int(1, 3);

    private int currentHealth;

    private void Awake()
    {
        if (maxHealth <= 0)
        {
            Debug.LogError("PlayerBase: Max Health must be greater than 0 in the Inspector.");
        }

        currentHealth = maxHealth;
    }

    private void Start()
    {
        if (healthText == null)
        {
            Debug.LogError("PlayerBase: drag the HP text (TextMeshPro) into the Health Text field in the Inspector.");
        }

        UpdateHealthText();
        ShowGate();
    }

    // The city gate of the main menu instead of a plain rectangle.
    private void ShowGate()
    {
        SpriteRenderer visual = GetComponentInChildren<SpriteRenderer>();
        visual.sprite = UiStyle.Load("gate");
        visual.color = Color.white;
        visual.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
    }

    public int GetMaxHealth()
    {
        return maxHealth;
    }

    public Vector2Int GetSizeInTiles()
    {
        return sizeInTiles;
    }

    public int GetCurrentHealth()
    {
        return currentHealth;
    }

    public void SetCurrentHealth(int newHealth)
    {
        currentHealth = Mathf.Clamp(newHealth, 0, maxHealth);
        UpdateHealthText();
    }

    private void UpdateHealthText()
    {
        if (healthText == null)
        {
            return;
        }

        healthText.text = textPrefix + currentHealth + " / " + maxHealth;
    }
}
