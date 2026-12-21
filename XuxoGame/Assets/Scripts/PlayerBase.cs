using UnityEngine;

public class PlayerBase : MonoBehaviour
{
    [SerializeField] private int maxHealth = 20;

    private int currentHealth;

    private void Awake()
    {
        if (maxHealth <= 0)
        {
            Debug.LogError("PlayerBase: Max Health must be greater than 0 in the Inspector.");
        }

        currentHealth = maxHealth;
    }

    public int GetMaxHealth()
    {
        return maxHealth;
    }

    public int GetCurrentHealth()
    {
        return currentHealth;
    }

    public void SetCurrentHealth(int newHealth)
    {
        currentHealth = Mathf.Clamp(newHealth, 0, maxHealth);
    }
}
