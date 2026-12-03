using UnityEngine;
using MedievalVR.Combat;

public class ArenaEntranceDetector : MonoBehaviour
{
    public enum DetectionMode
    {
        InsideArenaRadius, // Se activa cuando el jugador entra dentro del radio del coliseo (Recomendado)
        CrossThresholdLine // Se activa cuando el jugador cruza una línea invisible en el umbral de la puerta
    }

    [Header("Referencias")]
    public WaveLogic waveLogic;
    public Doors playerDoor;
    public bool closePlayerDoorOnEnter = true;

    [Header("Modo de Detección")]
    public DetectionMode mode = DetectionMode.InsideArenaRadius;

    [Tooltip("Para InsideArenaRadius: arrastra el centro de la arena. Para CrossThresholdLine: pon este objeto en el umbral mirando hacia adentro (flecha azul Z).")]
    public Transform referencePoint;

    [Tooltip("Radio en metros desde el centro de la arena para considerar que ya entró (ej. 10m)")]
    public float arenaRadius = 10f;

    private Transform playerHead;
    private bool triggered;

    void Start()
    {
        if (referencePoint == null) referencePoint = transform;

        // Buscamos la cabeza real del jugador VR (igual que en tu script Chase)
        var rig = FindFirstObjectByType<PlayerCombatRig>();
        if (rig != null && rig.Head != null)
        {
            playerHead = rig.Head;
        }
        else if (Camera.main != null)
        {
            playerHead = Camera.main.transform;
        }
    }

    void Update()
    {
        if (triggered || playerHead == null || referencePoint == null) return;

        bool hasEntered = false;

        if (mode == DetectionMode.InsideArenaRadius)
        {
            // Medimos distancia horizontal (ignorando altura Y) desde el centro de la arena
            Vector3 flatPlayer = new Vector3(playerHead.position.x, 0f, playerHead.position.z);
            Vector3 flatCenter = new Vector3(referencePoint.position.x, 0f, referencePoint.position.z);
            hasEntered = Vector3.Distance(flatPlayer, flatCenter) <= arenaRadius;
        }
        else if (mode == DetectionMode.CrossThresholdLine)
        {
            // Detecta si la posición del jugador ya pasó por delante de la flecha azul (Z) de referencePoint
            Vector3 localPos = referencePoint.InverseTransformPoint(playerHead.position);
            hasEntered = localPos.z > 0f;
        }

        if (hasEntered)
        {
            ActivateArena();
        }
    }

    private void ActivateArena()
    {
        triggered = true;

        if (closePlayerDoorOnEnter && playerDoor != null)
            playerDoor.CloseDoor();

        if (waveLogic != null)
            waveLogic.BeginWaves();

        enabled = false; // Desactiva el Update una vez cumplido
    }

    // Dibuja en la escena el círculo o la línea para que lo ajustes visualmente
    void OnDrawGizmos()
    {
        Transform refPt = referencePoint != null ? referencePoint : transform;
        Gizmos.color = Color.cyan;

        if (mode == DetectionMode.InsideArenaRadius)
        {
            // Dibuja el círculo de activación en el suelo de la arena
            int segments = 40;
            for (int i = 0; i < segments; i++)
            {
                float a1 = (i / (float)segments) * Mathf.PI * 2f;
                float a2 = ((i + 1) / (float)segments) * Mathf.PI * 2f;
                Vector3 p1 = refPt.position + new Vector3(Mathf.Cos(a1) * arenaRadius, 0.1f, Mathf.Sin(a1) * arenaRadius);
                Vector3 p2 = refPt.position + new Vector3(Mathf.Cos(a2) * arenaRadius, 0.1f, Mathf.Sin(a2) * arenaRadius);
                Gizmos.DrawLine(p1, p2);
            }
        }
        else
        {
            // Dibuja la línea del umbral y una flecha indicando hacia dónde se activa
            Vector3 left = refPt.position - refPt.right * 3f;
            Vector3 right = refPt.position + refPt.right * 3f;
            Gizmos.DrawLine(left, right);
            Gizmos.DrawRay(refPt.position, refPt.forward * 2f);
        }
    }
}