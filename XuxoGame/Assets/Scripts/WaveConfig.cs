using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "WaveConfig", menuName = "Tower Defense/Wave Config")]
public class WaveConfig : ScriptableObject
{
    [Tooltip("If checked, a wave ends before its timer once every enemy is gone.")]
    public bool endEarlyWhenCleared = true;

    public List<Wave> waves = new List<Wave>();
}

[Serializable]
public class Wave
{
    [Tooltip("Only used to identify the wave in the Inspector and the Console.")]
    public string name = "Wave";

    [Tooltip("Break (seconds) before this wave starts.")]
    [Min(0f)] public float delayBeforeWave = 15f;

    [Tooltip("Seconds the wave lasts. It is extended if the spawns need longer.")]
    [Min(1f)] public float duration = 45f;

    [Tooltip("All groups spawn at the same time, each with its own timing.")]
    public List<EnemyGroup> groups = new List<EnemyGroup>();
}

[Serializable]
public class EnemyGroup
{
    public Enemy enemyPrefab;

    [Min(0)] public int count = 5;

    [Tooltip("Higher levels have more health, damage, speed and reward.")]
    [Min(1)] public int enemyLevel = 1;

    [Tooltip("Seconds from the start of the wave until the first enemy of this group.")]
    [Min(0f)] public float firstSpawnDelay = 0f;

    [Tooltip("Cooldown between two enemies of this group.")]
    [Min(0f)] public float secondsBetweenEnemies = 1f;
}
