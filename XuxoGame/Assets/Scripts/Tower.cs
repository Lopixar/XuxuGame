using System.Collections.Generic;
using UnityEngine;

public class Tower : MonoBehaviour
{
    [SerializeField] private string displayName = "Tower";
    [SerializeField] private int cost = 50;
    [SerializeField] private float range = 2f;
    [SerializeField] [Range(1, 2)] private int size = 1;
    [SerializeField] private SpriteRenderer rangeIndicator;
    [SerializeField] private Color beamColor = Color.white;

    [Header("Attack")]
    [SerializeField] private int damage = 1;
    [SerializeField] private float attackInterval = 0.5f;
    [SerializeField] [Min(1)] private int maxTargets = 1;

    [Header("Big tower: single hit on big enemies, slow area hit on small ones")]
    [SerializeField] private bool prioritizesBigEnemies = false;
    [SerializeField] private int bigEnemyMinHealth = 4;
    [SerializeField] private int areaDamage = 2;
    [SerializeField] private float areaInterval = 4f;
    [SerializeField] private int areaMaxTargets = 8;

    [Header("Fullness (empachamiento)")]
    [SerializeField] [Min(1)] private int fullnessCapacity = 5;

    [Header("Resistance against rebel towers")]
    [SerializeField] [Min(1)] private int maxHealth = 30;

    [Header("Upgrades")]
    [SerializeField] [Min(1)] private int maxLevel = 5;
    [SerializeField] private float upgradeCostFactor = 0.6f;
    [SerializeField] private float statBonusPerLevel = 0.35f;
    [SerializeField] private float capacityBonusPerLevel = 0.5f;

    [Header("Stats if it turns into an enemy")]
    [Tooltip("1.3 = 30% better than the tower it was.")]
    [SerializeField] private float rebelBonus = 1.3f;
    [SerializeField] private float rebelSpeed = 1.5f;
    [SerializeField] private int rebelReward = 10;

    // Only the tutorial changes these, to make the player's towers overpowered.
    public static float CapacityBoost = 1f;
    public static float HealthBoost = 1f;
    public static float RebelBoost = 1f;

    public static readonly List<Tower> Placed = new List<Tower>();

    private bool isPlaced;
    private Vector3Int startCell;
    private int fullness;
    private int currentHealth;
    private Transform healthFill;
    private float cooldown;
    // Only used by the big tower: its area hit recharges on its own.
    private float areaCooldown;
    private SpriteRenderer body;
    private Color bodyColor;
    private CharacterAnimator animator;
    private Transform barFill;
    private GameObject bar;

    private GameObject arrow;
    private int levelsGained;
    // A tower saved while full can still be upgraded after being placed again.
    private bool savedUpgrade;

    public int Level => 1 + levelsGained;
    public int UpgradeCost => Mathf.RoundToInt(cost * upgradeCostFactor * Level);
    private int Capacity => Mathf.Max(1, Mathf.CeilToInt(Scale(fullnessCapacity, capacityBonusPerLevel) * CapacityBoost));
    private int MaxHealth => Mathf.CeilToInt(Scale(maxHealth, statBonusPerLevel) * HealthBoost);

    private int Scale(int value, float bonus)
    {
        return Mathf.CeilToInt(value * (1f + bonus * (Level - 1)));
    }

    private int Scaled(int value)
    {
        return Scale(value, statBonusPerLevel);
    }

    private float Faster(float interval)
    {
        return interval * Mathf.Pow(0.9f, Level - 1);
    }

    public bool CanUpgrade()
    {
        return isPlaced && Level < maxLevel && (IsFull() || savedUpgrade);
    }

    // Used on a preview taken from the reserve.
    public void RestoreLevel(int level)
    {
        levelsGained = level - 1;
        savedUpgrade = true;
        UpdateRangeIndicatorSize();
    }

    public void ExpireSavedUpgrade()
    {
        savedUpgrade = false;
    }

    // Costs coins, empties the fullness and improves every stat.
    public bool Upgrade(CoinWallet wallet)
    {
        if (!CanUpgrade() || !wallet.Spend(UpgradeCost))
        {
            return false;
        }

        levelsGained++;
        fullness = 0;
        savedUpgrade = false;
        currentHealth = MaxHealth;
        UpdateRangeIndicatorSize();
        GameAudio.Play("upgrade");
        Destroy(bar);
        CreateBar();
        return true;
    }

    private void CreateArrow()
    {
        arrow = new GameObject("UpgradeArrow");
        arrow.transform.SetParent(transform, false);
        Color yellow = new Color(1f, 0.9f, 0.1f);

        Transform stem = Battlefield.NewRectangle("Stem", arrow.transform, yellow, 8).transform;
        stem.localScale = new Vector3(0.1f, 0.3f, 1f);

        for (int side = -1; side <= 1; side += 2)
        {
            Transform tip = Battlefield.NewRectangle("Tip", arrow.transform, yellow, 8).transform;
            tip.localPosition = new Vector3(side * 0.07f, 0.11f, 0f);
            tip.rotation = Quaternion.Euler(0f, 0f, -side * 45f);
            tip.localScale = new Vector3(0.23f, 0.09f, 1f);
        }

        arrow.SetActive(false);
    }

    private void Awake()
    {
        animator = GetComponent<CharacterAnimator>();
        CheckInspectorValues();
        UpdateRangeIndicatorSize();

        foreach (SpriteRenderer child in GetComponentsInChildren<SpriteRenderer>())
        {
            if (child != rangeIndicator)
            {
                body = child;
                bodyColor = child.color;
                break;
            }
        }
    }

    private void OnDisable()
    {
        Placed.Remove(this);
    }

    private void Update()
    {
        if (!isPlaced)
        {
            return;
        }

        // The tower "swells" a bit when it swallows and then goes back to normal.
        transform.localScale = Vector3.MoveTowards(transform.localScale, Vector3.one, Time.deltaTime);

        bool canUpgrade = CanUpgrade();
        if (canUpgrade && !arrow.activeSelf)
        {
            GameAudio.Play("upgrade_ready");
        }
        arrow.SetActive(canUpgrade);
        arrow.transform.localPosition = new Vector3(0f, size * 0.5f + 0.25f + Mathf.Sin(Time.time * 5f) * 0.07f, 0f);

        // Paused (tutorial explanations): nothing attacks.
        if (Time.timeScale == 0f)
        {
            return;
        }

        cooldown -= Time.deltaTime;
        areaCooldown -= Time.deltaTime;
        bool ready = cooldown <= 0f || (prioritizesBigEnemies && areaCooldown <= 0f);
        if (ready && !IsFull())
        {
            Attack();
        }
    }

    public bool IsFull()
    {
        return fullness >= Capacity;
    }

    public Vector3Int GetStartCell()
    {
        return startCell;
    }

    // A rebel tower is hitting this one. A destroyed tower is lost for good.
    public void TakeHit(int amount)
    {
        currentHealth -= amount;

        if (healthFill != null)
        {
            float width = size * 0.8f;
            float ratio = Mathf.Max(0f, (float)currentHealth / MaxHealth);
            healthFill.localScale = new Vector3(width * ratio, 0.08f, 1f);
            healthFill.localPosition = new Vector3(-width * (1f - ratio) * 0.5f, -0.14f, 0f);
        }

        if (currentHealth > 0)
        {
            return;
        }

        MapGrid mapGrid = FindFirstObjectByType<MapGrid>();
        if (mapGrid != null)
        {
            mapGrid.FreeArea(startCell, size, size);
        }

        isPlaced = false;
        Placed.Remove(this);
        GameAudio.Play("tower_destroyed");
        Destroy(gameObject);
    }

    public void Feed(int amount, bool fromRebel)
    {
        // A rebel tower has huge health: cap it so one kill cannot fill a tower.
        if (fromRebel)
        {
            amount = Mathf.Min(amount, Capacity / 2);
        }

        bool wasFull = IsFull();
        fullness = Mathf.Min(Capacity, fullness + amount);
        if (!wasFull && IsFull())
        {
            GameAudio.Play("full", 0.9f, 0.08f);
        }
        transform.localScale = Vector3.one * 1.25f;
        UpdateBar();
    }

    private void Attack()
    {
        List<Enemy> inRange = Enemy.Alive.FindAll(e => Vector2.Distance(e.transform.position, transform.position) <= GetRange());
        if (inRange.Count == 0)
        {
            return;
        }

        inRange.Sort((a, b) => a.DistanceToBase.CompareTo(b.DistanceToBase));

        if (!prioritizesBigEnemies)
        {
            Hit(inRange, maxTargets, Scaled(damage), ShotSound());
            cooldown = Faster(attackInterval);
            return;
        }

        // Two separate abilities: using one does not delay the other.
        Enemy big = inRange.Find(e => e.MaxHealth >= bigEnemyMinHealth);
        if (big != null && cooldown <= 0f)
        {
            Hit(new List<Enemy> { big }, 1, Scaled(damage), ShotSound());
            cooldown = Faster(attackInterval);
        }

        List<Enemy> small = inRange.FindAll(e => e.MaxHealth < bigEnemyMinHealth);
        if (small.Count > 0 && areaCooldown <= 0f)
        {
            Hit(small, areaMaxTargets + 2 * (Level - 1), Scaled(areaDamage), "area");
            areaCooldown = Faster(areaInterval);
        }
    }

    // Each character has its own attack: shoot_dog, shoot_boy or shoot_man.
    private string ShotSound()
    {
        return animator != null ? "shoot_" + animator.Character.ToLowerInvariant() : "shoot_boy";
    }

    private void Hit(List<Enemy> targets, int limit, int amount, string sound)
    {
        for (int i = 0; i < targets.Count && i < limit; i++)
        {
            // Stop eating as soon as it is full.
            if (IsFull())
            {
                return;
            }

            if (i == 0)
            {
                GameAudio.Play(sound, 0.7f, 0.08f, 0.1f);
            }

            if (i == 0 && animator != null)
            {
                animator.Attack(targets[i].transform.position, Faster(attackInterval));
            }

            ShowBeam(targets[i].transform.position);
            targets[i].TakeDamage(amount, this);
        }
    }

    private void ShowBeam(Vector3 target)
    {
        Battlefield.Beam(transform.position, target, beamColor, 0.06f * size * size);
    }

    private void CreateBar()
    {
        bar = new GameObject("FullnessBar");
        bar.transform.SetParent(transform, false);
        bar.transform.localPosition = new Vector3(0f, size * 0.5f - 0.05f, 0f);

        SpriteRenderer back = Battlefield.NewRectangle("Back", bar.transform, new Color(0.33f, 0.1f, 0.02f, 0.95f), 6);
        back.transform.localScale = new Vector3(size * 0.8f + 0.08f, 0.16f, 1f);
        barFill = Battlefield.NewRectangle("Fill", bar.transform, Color.green, 7).transform;
        healthFill = Battlefield.NewRectangle("Health", bar.transform, Color.red, 7).transform;
        healthFill.localScale = new Vector3(size * 0.8f, 0.08f, 1f);
        healthFill.localPosition = new Vector3(0f, -0.14f, 0f);
        Battlefield.Pips(bar.transform, Level - 1, -0.28f);
        UpdateBar();
    }

    private void UpdateBar()
    {
        if (barFill == null)
        {
            return;
        }

        float ratio = (float)fullness / Capacity;
        float width = size * 0.8f;
        barFill.localScale = new Vector3(width * ratio, 0.08f, 1f);
        barFill.localPosition = new Vector3(-width * (1f - ratio) * 0.5f, 0f, 0f);
        barFill.GetComponent<SpriteRenderer>().color = Color.Lerp(Color.green, new Color(1f, 0.4f, 0f), ratio);

        if (body != null)
        {
            body.color = IsFull() ? Color.Lerp(bodyColor, Color.gray, 0.6f) : bodyColor;
        }
    }

    // Called at the end of a wave on towers that are still hungry.
    public void BecomeEnemy(PlayerBase targetBase, CoinWallet wallet, float standUpSeconds)
    {
        isPlaced = false;
        Destroy(bar);
        Destroy(arrow);
        if (rangeIndicator != null)
        {
            Destroy(rangeIndicator.gameObject);
        }

        transform.localScale = Vector3.one;
        if (body != null)
        {
            body.color = Color.Lerp(bodyColor, Color.black, 0.35f);
            body.sortingOrder = 4;
        }

        Enemy rebel = gameObject.AddComponent<Enemy>();
        rebel.InitializeRebel(body, targetBase, wallet,
            Mathf.Max(1, Mathf.RoundToInt(Scaled(maxHealth) * rebelBonus * RebelBoost)), rebelSpeed * (1f + 0.1f * (Level - 1)),
            Mathf.Max(1, Mathf.RoundToInt(Scaled(damage) * rebelBonus)), Scaled(rebelReward), standUpSeconds);
        Battlefield.Pips(transform, Level - 1, -size * 0.5f);
        // Same hit as the tower and more often (rebelBonus), but exactly the same reach.
        rebel.SetRebelCombat(Scaled(damage), Faster(attackInterval) / rebelBonus, GetRange(), size);
        enabled = false;
    }

    public string GetDisplayName()
    {
        return displayName;
    }

    public int GetCost()
    {
        return cost;
    }

    public float GetRange()
    {
        return range * (1f + 0.12f * (Level - 1));
    }

    public int GetSize()
    {
        return size;
    }

    public bool IsPlaced()
    {
        return isPlaced;
    }

    public void MarkAsPlaced(Vector3Int cell)
    {
        isPlaced = true;
        startCell = cell;
        currentHealth = MaxHealth;
        Placed.Add(this);
        CreateBar();
        CreateArrow();
        SetRangeVisible(false);
    }

    public void SetRangeVisible(bool visible)
    {
        if (rangeIndicator == null)
        {
            return;
        }

        rangeIndicator.enabled = visible;
    }

    public void SetRangeColor(Color color)
    {
        if (rangeIndicator == null)
        {
            return;
        }

        rangeIndicator.color = color;
    }

    private void UpdateRangeIndicatorSize()
    {
        if (rangeIndicator == null || rangeIndicator.sprite == null)
        {
            return;
        }

        float spriteDiameter = rangeIndicator.sprite.bounds.size.x;
        float scale = GetRange() * 2f / spriteDiameter;
        rangeIndicator.transform.localScale = new Vector3(scale, scale, 1f);
    }

    private void CheckInspectorValues()
    {
        if (cost < 0)
        {
            Debug.LogError(name + ": Cost cannot be negative in the Inspector.");
        }

        if (range <= 0f)
        {
            Debug.LogError(name + ": Range must be greater than 0 in the Inspector.");
        }

        if (rangeIndicator == null)
        {
            Debug.LogError(name + ": drag the RangeIndicator child into the Range Indicator field in the Inspector.");
        }
        else if (rangeIndicator.sprite == null)
        {
            Debug.LogError(name + ": the RangeIndicator has no sprite. Set it to the Circle sprite.");
        }
    }
}
