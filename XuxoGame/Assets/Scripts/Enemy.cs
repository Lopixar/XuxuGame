using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    [SerializeField] private float speed = 2f;
    [SerializeField] private int damageToBase = 1;
    [SerializeField] private int Vides = 1;
    [SerializeField] private int coinReward = 5;

    // Every enemy that can currently be targeted (rebel towers included).
    public static readonly List<Enemy> Alive = new List<Enemy>();

    // Enemies eliminated in the current level, for the score.
    public static int Kills;

    private WaypointPath path;
    private PlayerBase playerBase;
    private CoinWallet wallet;
    private SpriteRenderer body;
    private int nextPointIndex;
    private int currentHealth;
    private bool isDead;

    // Only used by towers that turned into enemies.
    private bool isRebel;
    private float wakeUpSeconds;
    private float age;
    private int rebelAttack;
    private float rebelAttackInterval;
    private float rebelEngageRange;
    private float attackCooldown;
    private Transform healthFill;
    private float barWidth;
    private int cuts;

    public int MaxHealth => Vides;

    // Distance left to the base: towers shoot first at the enemy closest to it.
    public float DistanceToBase
    {
        get
        {
            if (path == null)
            {
                return Vector3.Distance(transform.position, playerBase.transform.position);
            }

            Vector3 from = transform.position;
            float total = 0f;
            for (int i = nextPointIndex; i < path.GetPointCount(); i++)
            {
                total += Vector3.Distance(from, path.GetPointPosition(i));
                from = path.GetPointPosition(i);
            }
            return total;
        }
    }

    // Called by WaveSpawner right after creating the enemy.
    public void Initialize(WaypointPath enemyPath, PlayerBase targetBase, CoinWallet coinWallet, int level)
    {
        path = enemyPath;
        playerBase = targetBase;
        wallet = coinWallet;
        body = GetComponentInChildren<SpriteRenderer>();
        int extra = Mathf.Max(0, level - 1);
        Vides = Mathf.RoundToInt(Vides * (1f + 0.6f * extra));
        damageToBase += extra;
        coinReward *= extra + 1;
        speed *= 1f + 0.08f * extra;
        currentHealth = Vides;

        if (extra > 0 && body != null)
        {
            body.color = Color.Lerp(body.color, Color.red, 0.25f * extra);
            Battlefield.Pips(transform, extra, 0.65f);
        }

        transform.position = path.GetPointPosition(0);
        nextPointIndex = 1;
        Alive.Add(this);
        GameAudio.Play("spawn", 0.35f, 0.15f, 0.2f);
    }

    // Turns a hungry tower into an enemy that walks straight to the base.
    public void InitializeRebel(SpriteRenderer towerBody, PlayerBase targetBase, CoinWallet coinWallet,
        int health, float moveSpeed, int damage, int reward, float standUpSeconds)
    {
        isRebel = true;
        body = towerBody;
        playerBase = targetBase;
        wallet = coinWallet;
        Vides = health;
        currentHealth = health;
        speed = moveSpeed;
        damageToBase = damage;
        coinReward = reward;
        wakeUpSeconds = standUpSeconds;
        Alive.Add(this);
    }

    public void SetRebelCombat(int attack, float interval, float engageRange, int size)
    {
        rebelAttack = attack;
        rebelAttackInterval = interval;
        rebelEngageRange = engageRange;
        barWidth = size * 0.8f;

        healthFill = Battlefield.NewRectangle("RebelHealth", transform, Color.red, 7).transform;
        healthFill.localPosition = new Vector3(0f, size * 0.5f, 0f);
        healthFill.localScale = new Vector3(barWidth, 0.1f, 1f);
    }

    private void OnDisable()
    {
        Alive.Remove(this);
    }

    private void Update()
    {
        if (isDead || playerBase == null || playerBase.GetCurrentHealth() <= 0)
        {
            return;
        }

        if (isRebel)
        {
            MoveRebel();
        }
        else if (path != null)
        {
            Move(speed * Time.deltaTime);
        }
    }

    private void Move(float distanceLeft)
    {
        while (nextPointIndex < path.GetPointCount())
        {
            Vector3 target = path.GetPointPosition(nextPointIndex);
            float distanceToTarget = Vector3.Distance(transform.position, target);

            if (distanceLeft < distanceToTarget)
            {
                transform.position = Vector3.MoveTowards(transform.position, target, distanceLeft);
                return;
            }

            // Reached this point: keep the leftover distance for the next segment.
            transform.position = target;
            distanceLeft -= distanceToTarget;
            nextPointIndex++;
        }

        ReachBase();
    }

    private void MoveRebel()
    {
        age += Time.deltaTime;

        // First it stands up, trembling; then it walks, swaying from side to side.
        if (age < wakeUpSeconds)
        {
            float t = age / wakeUpSeconds;
            transform.localScale = new Vector3(1f, Mathf.Lerp(0.5f, 1f, t), 1f);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(age * 40f) * 4f);
            return;
        }

        transform.localScale = Vector3.one;

        // A tower in the way is fought before going on to the base.
        Tower rival = FindRival();
        if (rival != null)
        {
            transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            attackCooldown -= Time.deltaTime;
            if (attackCooldown <= 0f)
            {
                attackCooldown = rebelAttackInterval;
                CharacterAnimator animator = GetComponent<CharacterAnimator>();
                if (animator != null)
                {
                    animator.Attack(rival.transform.position, rebelAttackInterval);
                }
                GameAudio.Play("rebel_hit", 0.8f, 0.1f, 0.1f);
                Battlefield.Beam(transform.position, rival.transform.position, new Color(1f, 0.4f, 0.35f), 0.14f);
                rival.TakeHit(rebelAttack);
            }
            return;
        }

        CharacterAnimator walker = GetComponent<CharacterAnimator>();
        if (walker != null)
        {
            walker.Face(playerBase.transform.position);
        }

        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(age * speed * 8f) * 10f);
        transform.position = Vector3.MoveTowards(transform.position, playerBase.transform.position, speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, playerBase.transform.position) < 0.5f)
        {
            ReachBase();
        }
    }

    private Tower FindRival()
    {
        Tower closest = null;
        float best = rebelEngageRange;

        foreach (Tower tower in Tower.Placed)
        {
            float distance = Vector2.Distance(transform.position, tower.transform.position);
            if (distance <= best)
            {
                best = distance;
                closest = tower;
            }
        }

        return closest;
    }

    public void TakeDamage(int amount, Tower attacker)
    {
        if (isDead)
        {
            return;
        }

        currentHealth -= amount;

        if (currentHealth > 0)
        {
            if (healthFill != null)
            {
                healthFill.localScale = new Vector3(barWidth * currentHealth / Vides, 0.1f, 1f);
            }

            // At most two cuts. Rebels only lose a piece at 2/3 and 1/3 of their health.
            if (cuts < 2 && (!isRebel || currentHealth * 3 <= Vides * (2 - cuts)))
            {
                cuts++;
                CutInHalf();
            }
            return;
        }

        isDead = true;
        Alive.Remove(this);
        Kills++;

        if (wallet != null)
        {
            wallet.Add(coinReward);
        }

        GameAudio.Play("gulp", 0.8f, 0.12f, 0.08f);
        GameAudio.Play("coin", 0.7f, 0f, 0.12f);
        attacker.Feed(Vides, isRebel);
        StartCoroutine(BeSwallowed(attacker.transform));
    }

    // One half (top or bottom, at random) stays on the ground, the other one keeps walking.
    private void CutInHalf()
    {
        if (body == null || body.sprite == null || body.sprite.rect.height < 2f)
        {
            return;
        }

        GameAudio.Play("cut", 0.7f, 0.15f, 0.08f);
        bool dropTop = Random.value < 0.5f;
        Sprite whole = body.sprite;
        float quarter = whole.bounds.size.y * body.transform.lossyScale.y * 0.25f;
        Vector3 piecePosition = body.transform.position + Vector3.up * (dropTop ? quarter : -quarter);

        Battlefield.DropPiece(body, Battlefield.Half(whole, dropTop), piecePosition);
        CharacterAnimator animator = GetComponent<CharacterAnimator>();
        if (animator != null)
        {
            animator.Cut(!dropTop);
        }
        else
        {
            body.sprite = Battlefield.Half(whole, !dropTop);
        }
    }

    private IEnumerator BeSwallowed(Transform mouth)
    {
        Vector3 start = transform.position;
        Vector3 startScale = transform.localScale;
        const float duration = 0.4f;

        for (float t = 0f; t < duration && mouth != null; t += Time.deltaTime)
        {
            float k = t / duration;
            transform.position = Vector3.Lerp(start, mouth.position, k * k);
            transform.localScale = startScale * (1f - 0.9f * k);
            yield return null;
        }

        Destroy(gameObject);
    }

    private void ReachBase()
    {
        isDead = true;
        Alive.Remove(this);
        GameAudio.Play("base_hit", 1f, 0.05f, 0.15f);
        playerBase.SetCurrentHealth(playerBase.GetCurrentHealth() - damageToBase);
        Destroy(gameObject);
    }
}
