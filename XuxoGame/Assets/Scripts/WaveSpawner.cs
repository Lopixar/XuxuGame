using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CoinWallet), typeof(TowerPlacer))]
public class WaveSpawner : MonoBehaviour
{
    [SerializeField] private WaveConfig waveConfig;
    [SerializeField] private WaypointPath path;
    [SerializeField] private PlayerBase playerBase;
    [SerializeField] private Transform enemiesParent;

    [Header("Passive income (only while a wave is running)")]
    [SerializeField] private float passiveIncomeInterval = 3f;
    [SerializeField] private int passiveIncomeAmount = 1;

    [Header("End of wave")]
    [SerializeField] private float towerStandUpSeconds = 2f;

    private enum Phase { Break, Wave, AllDone, Over }

    private readonly List<(float time, Enemy prefab, int level)> pendingSpawns = new List<(float, Enemy, int)>();

    private CoinWallet wallet;
    private TowerPlacer placer;
    private MapGrid mapGrid;
    private PlayerMessage message;
    private WaveHud hud;
    private Phase phase;
    private int waveIndex;
    private float timeLeft;
    private float elapsed;
    private float incomeTimer;
    private LevelMenu menu;
    private string levelName;
    private int lastTick;

    private void Start()
    {
        if (waveConfig == null || path == null || playerBase == null || waveConfig.waves.Count == 0)
        {
            Debug.LogError("WaveSpawner: fill the Wave Config (with waves), Path and Player Base fields in the Inspector.");
            enabled = false;
            return;
        }

        if (path.GetPointCount() < 2)
        {
            Debug.LogError("WaveSpawner: the path needs at least 2 points.");
            enabled = false;
            return;
        }

        wallet = GetComponent<CoinWallet>();
        placer = GetComponent<TowerPlacer>();
        mapGrid = FindFirstObjectByType<MapGrid>();
        message = FindFirstObjectByType<PlayerMessage>();
        hud = gameObject.AddComponent<WaveHud>();

        // Nothing runs until a level is chosen.
        enabled = false;
        menu = gameObject.AddComponent<LevelMenu>();
        menu.Open(waveConfig, BeginLevel, BeginTutorial);
    }

    private int Score => Mathf.Max(0, wallet.TotalEarned + Enemy.Kills * 10
        - (playerBase.GetMaxHealth() - playerBase.GetCurrentHealth()) * 50);

    // The tutorial drives the game by itself, so the normal wave logic stays off.
    private void BeginTutorial()
    {
        Enemy.Kills = 0;
        GameAudio.PlayMusic("music_game");
        gameObject.AddComponent<ExitButton>();
        gameObject.AddComponent<TowerUpgrader>();
        gameObject.AddComponent<Tutorial>().Begin(this, mapGrid, path, playerBase);
    }

    // Tutorial only. Type: 0 = light, 1 = heavy, 2 = fast (groups of the first wave of level 1).
    public void SpawnForTutorial(int type)
    {
        Enemy enemy = Instantiate(waveConfig.waves[0].groups[type].enemyPrefab, enemiesParent);
        enemy.Initialize(path, playerBase, wallet, 1);
    }

    public void ShowTutorialHud()
    {
        hud.Show("Tutorial - Wave 1 / 1", "Wave time left 00:45", "");
        hud.ShowScore(Score);
    }

    private void LateUpdate()
    {
        if (enabled)
        {
            hud.ShowScore(Score);
        }
    }

    // One road per entrance. Enemies take turns between them.
    private readonly List<WaypointPath> lanes = new List<WaypointPath>();
    private int nextLane;
    private float extraTravelSeconds;

    private void LoadMap(int index)
    {
        LevelMap map = LevelMap.All[index % LevelMap.All.Length];
        mapGrid.Build(map);
        FindFirstObjectByType<CameraFitter>().SetMapSize(map.Width, map.Height);

        float longest = 0f;
        foreach (Vector2Int[] tiles in map.Lanes)
        {
            Vector3[] points = System.Array.ConvertAll(tiles, map.TileCenter);
            WaypointPath lane = new GameObject("Lane").AddComponent<WaypointPath>();
            lane.SetPoints(points);
            lanes.Add(lane);

            float length = 0f;
            for (int i = 1; i < points.Length; i++)
            {
                length += Vector3.Distance(points[i - 1], points[i]);
            }
            longest = Mathf.Max(longest, length);
        }

        // Longer roads need longer waves (about 2 tiles per second).
        extraTravelSeconds = Mathf.Max(0f, (longest - 18f) / 2f);
    }

    private void BeginLevel(WaveConfig level, int index)
    {
        waveConfig = level;
        levelName = "Level " + (index + 1);
        Enemy.Kills = 0;
        LoadMap(index);
        enabled = true;
        GameAudio.PlayMusic("music_game");
        gameObject.AddComponent<ExitButton>();
        gameObject.AddComponent<TowerUpgrader>();
        StartBreak(0);
    }

    // Score = coins earned + 10 per enemy eliminated - 50 per life lost.
    private void Finish(bool won)
    {
        phase = Phase.Over;
        GameAudio.StopMusic();
        GameAudio.Play(won ? "victory" : "defeat");
        int livesLost = playerBase.GetMaxHealth() - playerBase.GetCurrentHealth();
        int score = Score;
        menu.ShowResult(won, wallet.TotalEarned, Enemy.Kills, livesLost, score);
    }

    private void Update()
    {
        if (phase == Phase.Over)
        {
            return;
        }

        if (playerBase.GetCurrentHealth() <= 0)
        {
            Finish(false);
            return;
        }

        string counter = levelName + "  -  Wave " + (waveIndex + 1) + " / " + waveConfig.waves.Count;

        if (phase == Phase.Break)
        {
            timeLeft -= Time.deltaTime;
            hud.Show(counter, "", "Next wave in " + Format(timeLeft));

            // Countdown beeps for the last three seconds.
            int second = Mathf.CeilToInt(timeLeft);
            if (second >= 1 && second <= 3 && second != lastTick)
            {
                lastTick = second;
                GameAudio.Play("tick");
            }

            if (timeLeft <= 0f)
            {
                StartWave();
            }
        }
        else if (phase == Phase.Wave)
        {
            RunWave();
            hud.Show(counter, "Wave time left " + Format(timeLeft), "");
        }
        else
        {
            hud.Show(counter, "Defend the base!", "");
            if (Enemy.Alive.Count == 0)
            {
                Finish(true);
            }
        }
    }

    private void RunWave()
    {
        elapsed += Time.deltaTime;
        timeLeft -= Time.deltaTime;

        incomeTimer += Time.deltaTime;
        if (incomeTimer >= passiveIncomeInterval)
        {
            incomeTimer -= passiveIncomeInterval;
            wallet.Add(passiveIncomeAmount);
            GameAudio.Play("coin_tick", 0.5f);
        }

        for (int i = pendingSpawns.Count - 1; i >= 0; i--)
        {
            if (pendingSpawns[i].time <= elapsed)
            {
                Enemy enemy = Instantiate(pendingSpawns[i].prefab, enemiesParent);
                enemy.Initialize(lanes[nextLane++ % lanes.Count], playerBase, wallet, pendingSpawns[i].level);
                pendingSpawns.RemoveAt(i);
            }
        }

        bool cleared = pendingSpawns.Count == 0 && Enemy.Alive.Count == 0;
        if (timeLeft <= 0f || (waveConfig.endEarlyWhenCleared && cleared))
        {
            EndWave();
        }
    }

    private void StartBreak(int index)
    {
        waveIndex = index;
        lastTick = 0;
        phase = Phase.Break;
        timeLeft = waveConfig.waves[index].delayBeforeWave;
        // The very first break works as a normal shop (coins, grass only).
        placer.ReserveOnly = index > 0;
    }

    private void StartWave()
    {
        Wave wave = waveConfig.waves[waveIndex];
        phase = Phase.Wave;
        GameAudio.Play("wave_start");
        placer.ReserveOnly = false;
        Battlefield.ClearPieces();
        pendingSpawns.Clear();
        elapsed = 0f;
        incomeTimer = 0f;
        float lastSpawn = 0f;

        foreach (EnemyGroup group in wave.groups)
        {
            if (group.enemyPrefab == null)
            {
                Debug.LogError("WaveSpawner: a group in wave " + (waveIndex + 1) + " has no Enemy Prefab.");
                continue;
            }

            for (int n = 0; n < group.count; n++)
            {
                float time = group.firstSpawnDelay + n * group.secondsBetweenEnemies;
                pendingSpawns.Add((time, group.enemyPrefab, group.enemyLevel));
                lastSpawn = Mathf.Max(lastSpawn, time);
            }
        }

        timeLeft = Mathf.Max(wave.duration, lastSpawn + 5f) + extraTravelSeconds;

        // Upgrades kept from the reserve must be used during the break.
        foreach (Tower tower in Tower.Placed)
        {
            tower.ExpireSavedUpgrade();
        }
    }

    // Full towers are stored to be placed again; hungry ones turn against the player.
    public void StoreOrRebel()
    {
        int saved = 0;
        int rebels = 0;

        foreach (Tower tower in Tower.Placed.ToArray())
        {
            if (mapGrid != null)
            {
                mapGrid.FreeArea(tower.GetStartCell(), tower.GetSize(), tower.GetSize());
            }

            Tower.Placed.Remove(tower);

            if (tower.IsFull())
            {
                saved++;
                placer.Store(tower);
                Destroy(tower.gameObject);
            }
            else
            {
                rebels++;
                tower.BecomeEnemy(playerBase, wallet, towerStandUpSeconds);
            }
        }

        if (saved > 0)
        {
            GameAudio.Play("tower_saved");
        }
        if (rebels > 0)
        {
            GameAudio.Play("rebel");
        }

        if (message != null)
        {
            message.Show("Full towers saved: " + saved + ". Rebel towers: " + rebels);
        }
    }

    private void EndWave()
    {
        StoreOrRebel();
        GameAudio.Play("wave_end", 0.7f);

        if (waveIndex + 1 < waveConfig.waves.Count)
        {
            StartBreak(waveIndex + 1);
        }
        else
        {
            phase = Phase.AllDone;
            placer.ReserveOnly = true;
        }
    }

    private static string Format(float seconds)
    {
        int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
        return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
    }
}
