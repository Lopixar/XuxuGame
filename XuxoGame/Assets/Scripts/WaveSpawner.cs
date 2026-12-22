using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaveSpawner : MonoBehaviour
{
    [SerializeField] private WaveConfig waveConfig;
    [SerializeField] private WaypointPath path;
    [SerializeField] private PlayerBase playerBase;
    [SerializeField] private Transform enemiesParent;

    private readonly List<Enemy> aliveEnemies = new List<Enemy>();

    private void Start()
    {
        if (waveConfig == null || path == null || playerBase == null)
        {
            Debug.LogError("WaveSpawner: fill the Wave Config, Path and Player Base fields in the Inspector.");
            return;
        }

        if (path.GetPointCount() < 2)
        {
            Debug.LogError("WaveSpawner: the path needs at least 2 points.");
            return;
        }

        StartCoroutine(RunWaves());
    }

    private IEnumerator RunWaves()
    {
        for (int i = 0; i < waveConfig.waves.Count; i++)
        {
            Wave wave = waveConfig.waves[i];
            yield return new WaitForSeconds(wave.delayBeforeWave);

            if (IsBaseDestroyed())
            {
                yield break;
            }

            Debug.Log("WaveSpawner: wave " + (i + 1) + " / " + waveConfig.waves.Count + " (" + wave.name + ")");

            // Every group runs its own coroutine, so they spawn in parallel.
            List<Coroutine> runningGroups = new List<Coroutine>();

            foreach (EnemyGroup group in wave.groups)
            {
                if (group.enemyPrefab == null)
                {
                    Debug.LogError("WaveSpawner: a group in wave " + (i + 1) + " has no Enemy Prefab.");
                    continue;
                }

                runningGroups.Add(StartCoroutine(SpawnGroup(group)));
            }

            // Wait until all groups have finished spawning.
            foreach (Coroutine runningGroup in runningGroups)
            {
                yield return runningGroup;
            }

            if (waveConfig.waitUntilEnemiesGone)
            {
                yield return new WaitUntil(NoEnemiesLeft);
            }
        }
    }

    private IEnumerator SpawnGroup(EnemyGroup group)
    {
        yield return new WaitForSeconds(group.firstSpawnDelay);

        for (int n = 0; n < group.count; n++)
        {
            if (IsBaseDestroyed())
            {
                yield break;
            }

            Spawn(group.enemyPrefab);

            if (n < group.count - 1)
            {
                yield return new WaitForSeconds(group.secondsBetweenEnemies);
            }
        }
    }

    private void Spawn(Enemy enemyPrefab)
    {
        Enemy enemy = Instantiate(enemyPrefab, enemiesParent);
        enemy.Initialize(path, playerBase);
        aliveEnemies.Add(enemy);
    }

    // Destroyed enemies (reached the base or killed by a tower) compare equal to null.
    private bool NoEnemiesLeft()
    {
        aliveEnemies.RemoveAll(enemy => enemy == null);
        return aliveEnemies.Count == 0;
    }

    private bool IsBaseDestroyed()
    {
        return playerBase.GetCurrentHealth() <= 0;
    }
}