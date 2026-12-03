using MedievalVR.Combat;
using UnityEngine;

public class Chase : MonoBehaviour
{
    [Header("Chase Settings")]
    public float speed = 3.5f;
    public float stopDistance = 1.8f;
    public float separationRadius = 1.2f;
    public float separationForce = 2f;

    [Header("Attack & Cooldown")]
    [SerializeField, Min(0f), Tooltip("Daño al jugador.")] float attackDamage = 12f;
    [SerializeField, Range(0f, .99f), Tooltip("Momento del golpe en la animación.")] float hitPoint = .45f;
    [SerializeField, Min(0f), Tooltip("Segundos mínimos entre cada golpe al jugador.")] float attackCooldown = 1.8f;

    [Header("Hit Reaction (Recibir daño)")]
    [SerializeField] string hitTriggerName = "Hit";
    [SerializeField, Min(0f), Tooltip("Tiempo que se frena el enemigo al recibir un golpe.")] float hitStunDuration = 0.4f;

    static readonly int IsAttacking = Animator.StringToHash("IsAttacking");
    static readonly int AttackState = Animator.StringToHash("Attack");

    Transform player;
    PlayerCombatRig playerCombat;
    DamageableTarget myHealth;
    Animator anim;

    int hitTriggerHash;
    int lastAttackCycle = -1;
    float lastKnownHealth;
    float nextAttackTime;
    float stunUntil;

    void Awake()
    {
        anim = GetComponentInChildren<Animator>();
        myHealth = GetComponentInChildren<DamageableTarget>();
        hitTriggerHash = Animator.StringToHash(hitTriggerName);
    }

    void OnEnable()
    {
        if (myHealth != null)
        {
            lastKnownHealth = myHealth.CurrentHealth;
            myHealth.HealthChanged += OnHealthChanged;
        }
    }

    void OnDisable()
    {
        if (myHealth != null)
        {
            myHealth.HealthChanged -= OnHealthChanged;
        }
    }

    void Start()
    {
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
        // Solo reproducimos la reacción si recibió daño (no al curarse o hacer SetHealth) y sigue vivo
        if (current < lastKnownHealth && !target.IsDead)
        {
            if (anim != null && anim.runtimeAnimatorController != null)
            {
                anim.SetTrigger(hitTriggerHash);
            }
            stunUntil = Time.time + hitStunDuration;
        }
        lastKnownHealth = current;
    }

    void Update()
    {
        if (player == null) return;
        if (myHealth != null && myHealth.IsDead) return;

        if (playerCombat != null && playerCombat.Health.IsDead)
        {
            if (anim != null) anim.SetBool(IsAttacking, false);
            return;
        }

        // Si está aturdido por recibir un golpe, pausamos el avance y el ataque
        if (Time.time < stunUntil)
        {
            if (anim != null) anim.SetBool(IsAttacking, false);
            return;
        }

        Vector3 targetPosition = playerCombat != null && playerCombat.Head != null
            ? playerCombat.Head.position : player.position;
        Vector3 targetPos = new Vector3(targetPosition.x, transform.position.y, targetPosition.z);
        float distance = Vector3.Distance(transform.position, targetPos);

        if (distance > .01f) transform.LookAt(targetPos);

        bool inRange = distance <= stopDistance;
        UpdateAttack(inRange);
        Vector3 move = inRange ? Vector3.zero : (targetPos - transform.position).normalized * speed;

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

    void UpdateAttack(bool inRange)
    {
        if (anim == null || anim.runtimeAnimatorController == null) return;

        // Solo activa la animación de ataque si está en rango Y ya pasó el cooldown
        bool canAttackNow = inRange && Time.time >= nextAttackTime;
        anim.SetBool(IsAttacking, canAttackNow);

        if (playerCombat == null) return;

        var state = anim.GetCurrentAnimatorStateInfo(0);
        if (state.shortNameHash != AttackState)
        {
            lastAttackCycle = -1;
            return;
        }

        int cycle = Mathf.FloorToInt(state.normalizedTime - hitPoint);
        if (cycle < 0 || cycle <= lastAttackCycle) return;
        lastAttackCycle = cycle;

        if (inRange && Time.time >= nextAttackTime)
        {
            playerCombat.ReceiveMeleeHit(attackDamage, transform.position);
            nextAttackTime = Time.time + attackCooldown; // Reinicia el cooldown tras golpear
            anim.SetBool(IsAttacking, false); // Vuelve a pose de espera hasta que pase el cooldown
        }
    }
}