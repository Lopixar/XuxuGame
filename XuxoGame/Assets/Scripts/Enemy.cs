using UnityEngine;

public class Enemy : MonoBehaviour
{
    [SerializeField] private float speed = 2f;
    [SerializeField] private int damageToBase = 1;
     [SerializeField] private int Vides = 1;

    private WaypointPath path;
    private PlayerBase playerBase;
    private int nextPointIndex;

    // Called by WaveSpawner right after creating the enemy.
    public void Initialize(WaypointPath enemyPath, PlayerBase targetBase)
    {
        path = enemyPath;
        playerBase = targetBase;
        transform.position = path.GetPointPosition(0);
        nextPointIndex = 1;
    }

    private void Update()
    {
        if (path == null)
        {
            return;
        }

        Move(speed * Time.deltaTime);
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

    private void ReachBase()
    {
        playerBase.SetCurrentHealth(playerBase.GetCurrentHealth() - damageToBase);
        path = null;
        Destroy(gameObject);
    }
}