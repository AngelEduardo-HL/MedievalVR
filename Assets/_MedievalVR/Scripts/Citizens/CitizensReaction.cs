using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class CitizensReaction : MonoBehaviour
{
    [Header("Animaciones (7 de cada tipo)")]
    public string[] cheerAnimations = { "Clap 01", "Clap 02", "Clap 03", "Clap 04", "Cheer 01", "Cheer 02", "Cheer 03" };
    public string[] booAnimations = { "Disbelief 01", "Disbelief 02", "Disbelief 03", "Angry", "Yell 01", "Yell 02", "Boo 01" };

    private Animator anim;
    private Coroutine reactionLoop;

    void Awake()
    {
        anim = GetComponent<Animator>();
    }

    void OnEnable()
    {
        if (ArenaManager.Instance != null)
            ArenaManager.Instance.OnImmediateReaction += ForceReaction;
    }

    void OnDisable()
    {
        if (ArenaManager.Instance != null)
            ArenaManager.Instance.OnImmediateReaction -= ForceReaction;
    }

    void Start()
    {
        if (anim.runtimeAnimatorController == null) return;
        // Desfase inicial para que no se muevan como robots sincronizados
        reactionLoop = StartCoroutine(ReactionRoutine(Random.Range(0f, 1.5f)));
    }

    // Se ejecuta al instante cuando el jugador gana, muere o hace una baja
    void ForceReaction(bool isPositive)
    {
        if (reactionLoop != null) StopCoroutine(reactionLoop);

        // Pequeño desfase de 0 a 0.3s para que parezca una reacción humana natural en cadena
        float humanDelay = Random.Range(0f, 0.3f);
        reactionLoop = StartCoroutine(ReactionRoutine(humanDelay, forceState: isPositive));
    }

    IEnumerator ReactionRoutine(float initialDelay, bool? forceState = null)
    {
        if (initialDelay > 0f)
            yield return new WaitForSeconds(initialDelay);

        bool? currentForced = forceState;

        while (true)
        {
            bool shouldCheer;

            // 1. Verificar estados definitivos o forzados
            if (ArenaManager.Instance != null && ArenaManager.Instance.isPlayerDead)
                shouldCheer = false;
            else if (ArenaManager.Instance != null && ArenaManager.Instance.hasPlayerWon)
                shouldCheer = true;
            else if (currentForced.HasValue)
            {
                shouldCheer = currentForced.Value;
                currentForced = null; // Solo forzamos el primer ciclo, luego vuelve al carisma
            }
            else
            {
                // 2. Comportamiento normal basado en el porcentaje de carisma
                float charisma = ArenaManager.Instance != null ? ArenaManager.Instance.charisma : 0.5f;
                shouldCheer = Random.value <= charisma;
            }

            string[] pool = shouldCheer ? cheerAnimations : booAnimations;
            if (pool.Length == 0) yield break;

            string chosen = pool[Random.Range(0, pool.Length)];
            anim.CrossFadeInFixedTime(anim.GetLayerName(0) + "." + chosen, 0.25f, 0);

            yield return new WaitForSeconds(0.25f);

            float clipLength = anim.GetCurrentAnimatorStateInfo(0).length;
            yield return new WaitForSeconds(clipLength + Random.Range(0.1f, 0.4f));
        }
    }
}