using System;
using System.Collections.Generic;
using UnityEngine;
using MedievalVR.Combat;

public class ArenaManager : MonoBehaviour
{
    public static ArenaManager Instance { get; private set; }

    [Header("Jugador")]
    [Tooltip("Arrastra aquí el objeto del Jugador que tiene DamageableTarget")]
    public DamageableTarget playerTarget;

    [Header("Estado de la Arena")]
    [Range(0f, 1f)]
    public float charisma = 0.5f; // Empieza neutral (50%)

    public bool isPlayerDead { get; private set; }
    public bool hasPlayerWon { get; private set; }

    public event Action<bool> OnImmediateReaction; // true = celebrar, false = abuchear

    private float lastPlayerHealth;
    private readonly Dictionary<DamageableTarget, float> lastEnemyHealths = new Dictionary<DamageableTarget, float>();

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        if (playerTarget != null)
        {
            lastPlayerHealth = playerTarget.CurrentHealth;
            playerTarget.HealthChanged += HandlePlayerHealthChanged;
            playerTarget.Died += HandlePlayerDied;
        }
    }

    void OnDestroy()
    {
        if (playerTarget != null)
        {
            playerTarget.HealthChanged -= HandlePlayerHealthChanged;
            playerTarget.Died -= HandlePlayerDied;
        }

        foreach (var enemy in lastEnemyHealths.Keys)
        {
            if (enemy != null)
            {
                enemy.HealthChanged -= HandleEnemyHealthChanged;
                enemy.Died -= HandleEnemyDied;
            }
        }
    }

    public void RegisterEnemy(DamageableTarget enemy)
    {
        if (enemy == null || lastEnemyHealths.ContainsKey(enemy)) return;

        lastEnemyHealths[enemy] = enemy.CurrentHealth;
        enemy.HealthChanged += HandleEnemyHealthChanged;
        enemy.Died += HandleEnemyDied;
    }

    // --- JUGADOR ---
    void HandlePlayerHealthChanged(DamageableTarget player)
    {
        if (isPlayerDead || hasPlayerWon) return;

        float damageTaken = lastPlayerHealth - player.CurrentHealth;
        lastPlayerHealth = player.CurrentHealth;

        // Ignoramos la curación entre oleadas (roundHealing)
        if (damageTaken > 0f)
        {
            charisma -= damageTaken * 0.005f;

            // Penalización extra si tiene menos del 30% de vida
            if (player.CurrentHealth / player.MaximumHealth < 0.3f)
            {
                charisma -= 0.05f;
            }

            charisma = Mathf.Clamp01(charisma);

            // Golpe fuerte (>= 20 de daño) provoca abucheos inmediatos
            if (damageTaken >= 20f)
            {
                OnImmediateReaction?.Invoke(false);
            }
        }
    }

    void HandlePlayerDied(DamageableTarget player)
    {
        if (hasPlayerWon) return;
        isPlayerDead = true;
        charisma = 0f;
        OnImmediateReaction?.Invoke(false); // Toda la grada abuchea
    }

    // --- ENEMIGOS ---
    void HandleEnemyHealthChanged(DamageableTarget enemy)
    {
        if (isPlayerDead || hasPlayerWon) return;

        if (!lastEnemyHealths.TryGetValue(enemy, out float prevHealth))
            prevHealth = enemy.MaximumHealth;

        float damageDealt = prevHealth - enemy.CurrentHealth;
        lastEnemyHealths[enemy] = enemy.CurrentHealth;

        if (damageDealt > 0f)
        {
            charisma = Mathf.Clamp01(charisma + damageDealt * 0.004f);
        }
    }

    void HandleEnemyDied(DamageableTarget enemy)
    {
        enemy.HealthChanged -= HandleEnemyHealthChanged;
        enemy.Died -= HandleEnemyDied;
        lastEnemyHealths.Remove(enemy);

        if (isPlayerDead || hasPlayerWon) return;

        charisma = Mathf.Clamp01(charisma + 0.15f);
        OnImmediateReaction?.Invoke(true); // Celebración inmediata por baja
    }

    // --- VICTORIA FINAL (Oleada 5 completada) ---
    public void OnPlayerVictory()
    {
        if (isPlayerDead || hasPlayerWon) return;
        hasPlayerWon = true;
        charisma = 1f;
        OnImmediateReaction?.Invoke(true); // Toda la grada celebra junto con los fuegos artificiales
    }
}