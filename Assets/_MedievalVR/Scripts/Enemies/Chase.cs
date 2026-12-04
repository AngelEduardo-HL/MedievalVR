using MedievalVR.Combat;
using UnityEngine;

public class Chase : MonoBehaviour
{
    [Header("Chase Settings")]
    public float speed = 3.5f;
    public float stopDistance = 1.8f;
    public float separationRadius = 1.2f;
    public float separationForce = 2f;

    [Header("Cooldown Behavior (Sin animación Idle)")]
    [SerializeField, Min(0f), Tooltip("Velocidad al rodear al jugador durante el cooldown (0 = pausar animación).")]
    float strafeSpeed = 1.6f;

    [Header("Attack & Cooldown")]
    [SerializeField, Min(0f), Tooltip("Daño al jugador.")] float attackDamage = 12f;
    [SerializeField, Range(0f, .99f), Tooltip("Momento del golpe en la animación.")] float hitPoint = .45f;
    [SerializeField, Min(0f), Tooltip("Segundos de espera DESPUÉS de terminar un ataque.")] float attackCooldown = 1.8f;

    [Header("Hit Reaction (Recibir daño / Bloqueo)")]
    [SerializeField] string hitTriggerName = "Hit";
    [SerializeField, Min(0f), Tooltip("Tiempo que se frena el enemigo al recibir un golpe o ser bloqueado.")] float hitStunDuration = 0.5f;

    static readonly int IsAttacking = Animator.StringToHash("IsAttacking");
    static readonly int AttackState = Animator.StringToHash("Attack");
    static readonly int DamageState = Animator.StringToHash("Damage");
    static readonly int RunState = Animator.StringToHash("Run");

    Transform player;
    PlayerCombatRig playerCombat;
    DamageableTarget myHealth;
    Animator anim;

    int hitTriggerHash;
    int lastAttackCycle = -1;
    int strafeDirection = 1;
    float lastKnownHealth;
    float nextAttackTime;
    float stunUntil;
    bool hasDealtDamageThisSwing;

    void Awake()
    {
        anim = GetComponentInChildren<Animator>();
        myHealth = GetComponentInChildren<DamageableTarget>();
        if (myHealth == null) myHealth = GetComponentInParent<DamageableTarget>();

        hitTriggerHash = Animator.StringToHash(hitTriggerName);
        // Cada enemigo elige al azar si rodea por izquierda o derecha
        strafeDirection = Random.value > 0.5f ? 1 : -1;
    }

    void OnEnable()
    {
        if (myHealth != null) myHealth.HealthChanged += OnHealthChanged;
    }

    void OnDisable()
    {
        if (myHealth != null) myHealth.HealthChanged -= OnHealthChanged;
    }

    void Start()
    {
        if (myHealth != null) lastKnownHealth = myHealth.CurrentHealth;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerCombat = playerObj.GetComponent<PlayerCombatRig>();
        }
    }

    void OnHealthChanged(DamageableTarget target)
    {
        float current = target.CurrentHealth;
        if (current < lastKnownHealth && !target.IsDead)
        {
            TriggerHitReaction();
        }
        lastKnownHealth = current;
    }

    /// <summary>
    /// Activa la animación Damage y aturde al enemigo.
    /// También se puede llamar desde PlayerCombatRig al bloquear un golpe.
    /// </summary>
    public void TriggerHitReaction()
    {
        if (myHealth != null && myHealth.IsDead) return;

        stunUntil = Time.time + hitStunDuration;
        hasDealtDamageThisSwing = false;
        lastAttackCycle = -1;

        if (anim != null && anim.runtimeAnimatorController != null)
        {
            anim.speed = 1f;
            anim.SetBool(IsAttacking, false);
            anim.ResetTrigger(hitTriggerHash);
            anim.SetTrigger(hitTriggerHash);
        }
    }

    void Update()
    {
        if (player == null) return;
        if (myHealth != null && myHealth.IsDead)
        {
            if (anim != null) anim.speed = 1f;
            return;
        }

        if (playerCombat != null && playerCombat.Health.IsDead)
        {
            if (anim != null)
            {
                anim.SetBool(IsAttacking, false);
                anim.speed = 0f;
            }
            return;
        }

        // 1. Si está aturdido o reproduciendo Damage, no avanza ni ataca
        var state = anim != null ? anim.GetCurrentAnimatorStateInfo(0) : default;
        bool isPlayingDamage = anim != null && state.shortNameHash == DamageState;

        if (Time.time < stunUntil || isPlayingDamage)
        {
            if (anim != null)
            {
                anim.speed = 1f;
                anim.SetBool(IsAttacking, false);
            }
            return;
        }

        Vector3 targetPosition = playerCombat != null && playerCombat.Head != null
            ? playerCombat.Head.position : player.position;
        Vector3 targetPos = new Vector3(targetPosition.x, transform.position.y, targetPosition.z);
        float distance = Vector3.Distance(transform.position, targetPos);

        if (distance > .01f) transform.LookAt(targetPos);

        bool inRange = distance <= stopDistance;
        UpdateAttack(inRange, state);

        // Actualizamos el estado tras evaluar el ataque
        state = anim != null ? anim.GetCurrentAnimatorStateInfo(0) : default;
        bool isPlayingAttack = anim != null && state.shortNameHash == AttackState;
        bool isWaitingCooldown = inRange && !isPlayingAttack && Time.time < nextAttackTime;

        // 2. Calcular movimiento
        Vector3 move = Vector3.zero;

        if (isPlayingAttack)
        {
            if (anim != null) anim.speed = 1f;
            move = Vector3.zero;
        }
        else if (isWaitingCooldown)
        {
            // Durante el cooldown: rodea lateralmente para que Run tenga sentido
            if (strafeSpeed > 0.01f)
            {
                if (anim != null) anim.speed = 0.75f;
                move = transform.right * (strafeDirection * strafeSpeed);

                // Mantiene la distancia ideal (si está muy pegado retrocede un poco)
                if (distance < stopDistance * 0.85f)
                {
                    move -= transform.forward * (strafeSpeed * 0.6f);
                }
            }
            else
            {
                // Si strafeSpeed es 0, pausa la animación para que no corra en el sitio
                if (anim != null && state.shortNameHash == RunState) anim.speed = 0f;
            }
        }
        else if (!inRange)
        {
            if (anim != null) anim.speed = 1f;
            move = (targetPos - transform.position).normalized * speed;
        }

        // 3. Separación entre enemigos
        Collider[] nearby = Physics.OverlapSphere(transform.position, separationRadius);
        foreach (Collider col in nearby)
        {
            if (col.gameObject != gameObject && col.GetComponent<Chase>() != null)
            {
                Vector3 pushAway = (transform.position - col.transform.position);
                pushAway.y = 0f;
                move += pushAway.normalized * separationForce;
            }
        }

        transform.position += move * Time.deltaTime;
    }

    void UpdateAttack(bool inRange, AnimatorStateInfo state)
    {
        if (anim == null || anim.runtimeAnimatorController == null) return;

        bool isInAttackState = state.shortNameHash == AttackState;

        if (!isInAttackState)
        {
            hasDealtDamageThisSwing = false;
            lastAttackCycle = -1;

            bool canStartAttack = inRange && Time.time >= nextAttackTime;
            anim.SetBool(IsAttacking, canStartAttack);
            return;
        }

        // Apagamos IsAttacking para que vuelva a Run en cuanto acabe el clip (Has Exit Time)
        anim.SetBool(IsAttacking, false);

        if (playerCombat == null) return;

        int currentCycle = Mathf.FloorToInt(state.normalizedTime);
        float cycleProgress = state.normalizedTime - currentCycle;

        if (currentCycle > lastAttackCycle)
        {
            lastAttackCycle = currentCycle;
            hasDealtDamageThisSwing = false;
        }

        if (!hasDealtDamageThisSwing && cycleProgress >= hitPoint)
        {
            hasDealtDamageThisSwing = true;
            nextAttackTime = Time.time + attackCooldown;
            // Cambia de lado de rodeo para el siguiente cooldown
            if (Random.value > 0.5f) strafeDirection *= -1;

            if (inRange)
            {
                playerCombat.ReceiveMeleeHit(attackDamage, transform.position);
            }
        }
    }
}