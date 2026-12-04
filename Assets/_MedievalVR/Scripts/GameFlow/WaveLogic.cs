using System;
using MedievalVR.Combat;
using UnityEngine;
using Random = UnityEngine.Random;

public class WaveLogic : MonoBehaviour
{
    public const int FinalWave = 5;

    public EnemySpawner spawner;
    public Doors arenaDoors;
    public float spawnInterval = 3f;
    public float timeBetweenWaves = 5f;
    [SerializeField] bool startOnPlay = false;
    [SerializeField] DamageableTarget playerHealth;
    [SerializeField, Min(0f), Tooltip("Vida entre rondas.")] float roundHealing = 20f;

    public int currentWave = 1;
    public int enemiesPerWave;
    public float enemiesHealth;

    public int enemiesSpawned;
    public int enemiesAlive;

    public Victory victory;

    public int CompletedWaves { get; private set; }
    public bool IsRunning { get; private set; }
    public event Action ProgressChanged;
    public event Action BattleWon;

    bool started;

    void Start()
    {
        if (startOnPlay) BeginWaves();
    }

    void Update()
    {
        if (currentWave == 5 && enemiesSpawned == 15 && enemiesAlive == 0)
        {
            if (victory != null) victory.PlayFireworks();
        }
    }

    void OnEnable()
    {
        if (playerHealth != null) playerHealth.Died += OnPlayerDied;
    }

    void OnDisable()
    {
        if (playerHealth != null) playerHealth.Died -= OnPlayerDied;
        StopWaves();
    }

    public bool BeginWaves()
    {
        if (started || spawner == null || (playerHealth != null && playerHealth.IsDead)) return false;

        started = true;
        IsRunning = true;
        SetWave();
        return true;
    }

    public void StopWaves()
    {
        IsRunning = false;
        CancelInvoke();
    }

    void OnPlayerDied(DamageableTarget player) => StopWaves();

    void SetWave()
    {
        if (!IsRunning) return;
        if (currentWave == FinalWave + 1)
        {
            StopWaves();
            if (arenaDoors != null) arenaDoors.CloseDoor();
            if (victory != null) victory.PlayConfetti();
            ArenaManager.Instance?.OnPlayerVictory();
            BattleWon?.Invoke();
            return;
        }

        switch (currentWave)
        {
            case 1:
                enemiesPerWave = 3;
                enemiesHealth = 20f;
                break;
            case 2:
                enemiesPerWave = 5;
                enemiesHealth = 40f;
                break;
            case 3:
                enemiesPerWave = 7;
                enemiesHealth = 60f;
                break;
            case 4:
                enemiesPerWave = 10;
                enemiesHealth = 80f;
                break;
            case 5:
                enemiesPerWave = 15;
                enemiesHealth = 100f;
                break;
            default:
                StopWaves();
                return;
        }



        enemiesSpawned = 0;
        enemiesAlive = enemiesPerWave;
        ProgressChanged?.Invoke();

        // Abre las puertas al comenzar la oleada
        if (arenaDoors != null) arenaDoors.OpenDoor();

        InvokeRepeating(nameof(SpawnNextEnemy), 1f, spawnInterval);
    }

    void SpawnNextEnemy()
    {
        if (enemiesSpawned >= enemiesPerWave)
        {
            CancelInvoke(nameof(SpawnNextEnemy));
            return;
        }

        int maxEnemyIndex = Mathf.Min(currentWave - 1, 4);
        int enemyType = Random.Range(0, maxEnemyIndex + 1);
        GameObject enemy = spawner.SpawnEnemy(enemyType);
        enemiesSpawned++;

        AssignWeaponForEnemy(enemy);

        DamageableTarget target = enemy.GetComponentInChildren<DamageableTarget>();
        if (target != null)
        {
            target.SetHealth(enemiesHealth);
            ArenaManager.Instance?.RegisterEnemy(target);
            target.Died += OnEnemyDied;
        }

        // Cuando sale el último enemigo de esta oleada, espera closeDelay y sube las puertas
        if (enemiesSpawned >= enemiesPerWave)
        {
            CancelInvoke(nameof(SpawnNextEnemy));
            if (arenaDoors != null) arenaDoors.CloseDoorDelayed();
        }
    }

    void AssignWeaponForEnemy(GameObject enemy)
    {
        EnemyWeapon weaponHolder = enemy.GetComponent<EnemyWeapon>();
        if (weaponHolder != null) weaponHolder.EquipRandomWeapon();
    }

    void OnEnemyDied(DamageableTarget deadEnemy)
    {
        deadEnemy.Died -= OnEnemyDied;
        if (!IsRunning) return;

        enemiesAlive--;
        if (enemiesAlive == 0) CompletedWaves = currentWave;
        ProgressChanged?.Invoke();
        if (enemiesAlive != 0) return;

        CancelInvoke(nameof(SpawnNextEnemy));
        if (currentWave < FinalWave && playerHealth != null) playerHealth.TryHeal(roundHealing);

        Invoke(nameof(NextWave), timeBetweenWaves);
    }

    void NextWave()
    {
        currentWave++;
        SetWave();
    }

    [ContextMenu("Matar Todos (Prueba)")]
    void KillAllEnemies()
    {
        foreach (var enemy in FindObjectsByType<DamageableTarget>(FindObjectsSortMode.None))
        {
            if (enemy != playerHealth && enemy.GetComponent<PlayerCombatRig>() == null)
                enemy.TakeDamage(enemy.MaximumHealth);
        }
    }


    [ContextMenu("Hacer Daño a Todos (Prueba Animación)")]
    void DamageAllEnemies()
    {
        foreach (var enemy in FindObjectsByType<DamageableTarget>(FindObjectsSortMode.None))
        {
            if (enemy != playerHealth && enemy.GetComponent<PlayerCombatRig>() == null && !enemy.IsDead)
            {
                float testDamage = Mathf.Min(5f, enemy.CurrentHealth * 0.25f);
                if (testDamage > 0.1f)
                {
                    enemy.TakeDamage(testDamage);
                }
            }
        }
    }
}