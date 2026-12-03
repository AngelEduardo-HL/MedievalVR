using UnityEngine;
using MedievalVR.Combat;

public class EnemySpawner : MonoBehaviour
{
    public GameObject[] enemyPrefabs;

    [Tooltip("Arrastra aquí los 3 puntos de aparición (las 3 puertas/entradas)")]
    public Transform[] spawnPoints;

    public GameObject SpawnEnemy(int prefabIndex)
    {
        Transform chosenPoint = GetRandomSpawnPoint();
        if (chosenPoint == null) return null;

        // Usamos chosenPoint.rotation para que el enemigo salga mirando hacia la arena
        GameObject enemy = Instantiate(enemyPrefabs[prefabIndex], chosenPoint.position, chosenPoint.rotation);
        RegisterInArena(enemy);
        return enemy;
    }

    public GameObject SpawnRandomEnemy(int maxTypeIndex)
    {
        Transform chosenPoint = GetRandomSpawnPoint();
        if (chosenPoint == null) return null;

        int randomIndex = Random.Range(0, maxTypeIndex + 1);
        GameObject enemy = Instantiate(enemyPrefabs[randomIndex], chosenPoint.position, chosenPoint.rotation);
        RegisterInArena(enemy);
        return enemy;
    }

    private Transform GetRandomSpawnPoint()
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning("EnemySpawner: No hay puntos asignados en Spawn Points.");
            return null;
        }

        return spawnPoints[Random.Range(0, spawnPoints.Length)];
    }

    private void RegisterInArena(GameObject enemy)
    {
        if (ArenaManager.Instance == null) return;

        DamageableTarget target = enemy.GetComponentInChildren<DamageableTarget>();
        if (target != null)
        {
            ArenaManager.Instance.RegisterEnemy(target);
        }
    }
}