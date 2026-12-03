using UnityEngine;

public class CrowdSpawner : MonoBehaviour
{
    [Header("Prefabs y Materiales")]
    public GameObject[] citizenPrefabs;
    public Material[] citizenMaterials;

    [Tooltip("Índice del material de ropa en el Mesh (0 si es el único, 1 o 2 si el 0 es piel). Pon -1 para cambiar todos los slots.")]
    public int clothingMaterialIndex = 0;

    [Header("Configuración Circular (Anfiteatro)")]
    public Transform arenaCenter;
    [Tooltip("Distancia desde el centro de la arena hasta la primera fila de espectadores")]
    public float startRadius = 12f;
    [Tooltip("Altura Y donde pisa la primera fila")]
    public float startHeight = 2f;

    [Header("Filas y Escalones")]
    public int rows = 6;
    [Tooltip("Cuánto avanza cada fila hacia atrás (profundidad del escalón)")]
    public float rowDepthStep = 1.2f;
    [Tooltip("Cuánto sube cada fila en Y (altura del escalón)")]
    public float rowHeightStep = 0.6f;

    [Header("Cobertura del Arco")]
    [Range(0f, 360f)]
    public float startAngle = 0f;
    [Range(0f, 360f)]
    public float endAngle = 360f; // Pon 360 para rodear toda la arena, o ej. 0 a 90 para una sección
    [Tooltip("Separación aproximada en metros entre personas de la misma fila")]
    public float personSpacing = 1.4f;

    void Start()
    {
        CreateCircularCrowd();
    }

    void CreateCircularCrowd()
    {
        if (arenaCenter == null || citizenPrefabs.Length == 0) return;

        float arcDegrees = Mathf.Abs(endAngle - startAngle);
        if (arcDegrees <= 0f) return;

        for (int r = 0; r < rows; r++)
        {
            float currentRadius = startRadius + (r * rowDepthStep);
            float currentHeight = startHeight + (r * rowHeightStep);

            // Calculamos la longitud del arco en esta fila para que haya más gente arriba que abajo (como un estadio real)
            float arcLength = (arcDegrees / 360f) * (2f * Mathf.PI * currentRadius);
            int citizensInThisRow = Mathf.Max(1, Mathf.FloorToInt(arcLength / personSpacing));

            float angleStep = arcDegrees / citizensInThisRow;

            for (int c = 0; c < citizensInThisRow; c++)
            {
                // Añadimos un ligero desfase por fila para que no queden tapándose exactamente la vista
                float stagger = (r % 2 == 1) ? (angleStep * 0.5f) : 0f;
                float angleDeg = startAngle + (c * angleStep) + stagger;
                if (angleDeg > endAngle) continue;

                float angleRad = angleDeg * Mathf.Deg2Rad;

                // Posición circular alrededor de arenaCenter
                Vector3 offset = new Vector3(
                    Mathf.Cos(angleRad) * currentRadius,
                    currentHeight,
                    Mathf.Sin(angleRad) * currentRadius
                );

                Vector3 worldPos = arenaCenter.position + offset;

                GameObject prefab = citizenPrefabs[Random.Range(0, citizenPrefabs.Length)];
                GameObject citizen = Instantiate(prefab, worldPos, Quaternion.identity, transform);

                // Mirar hacia el centro de la arena
                Vector3 lookTarget = new Vector3(arenaCenter.position.x, citizen.transform.position.y, arenaCenter.position.z);
                citizen.transform.LookAt(lookTarget);

                DressCitizen(citizen);
            }
        }
    }

    void DressCitizen(GameObject citizen)
    {
        if (citizenMaterials == null || citizenMaterials.Length == 0) return;

        Material chosenMat = citizenMaterials[Random.Range(0, citizenMaterials.Length)];

        // Buscamos en TODOS los renderers hijos (cuerpo, vestido, túnica, etc.)
        Renderer[] renderers = citizen.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer rend in renderers)
        {
            // Ignoramos sistemas de partículas si los hubiera
            if (rend is ParticleSystemRenderer) continue;

            Material[] mats = rend.sharedMaterials;
            if (mats.Length == 0) continue;

            if (clothingMaterialIndex < 0)
            {
                // Cambia todos los materiales del objeto
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = chosenMat;
            }
            else if (clothingMaterialIndex < mats.Length)
            {
                // Cambia solo el slot de ropa indicado
                mats[clothingMaterialIndex] = chosenMat;
            }

            rend.materials = mats;
        }
    }

    // Dibuja líneas guía en la vista Scene para que ajustes Start Radius, Height y Steps sin dar Play
    void OnDrawGizmosSelected()
    {
        if (arenaCenter == null) return;
        Gizmos.color = Color.yellow;

        float arcDegrees = Mathf.Abs(endAngle - startAngle);
        for (int r = 0; r < rows; r++)
        {
            float rad = startRadius + (r * rowDepthStep);
            float h = startHeight + (r * rowHeightStep);
            int segments = 32;
            for (int i = 0; i < segments; i++)
            {
                float a1 = (startAngle + (arcDegrees * i / segments)) * Mathf.Deg2Rad;
                float a2 = (startAngle + (arcDegrees * (i + 1) / segments)) * Mathf.Deg2Rad;
                Vector3 p1 = arenaCenter.position + new Vector3(Mathf.Cos(a1) * rad, h, Mathf.Sin(a1) * rad);
                Vector3 p2 = arenaCenter.position + new Vector3(Mathf.Cos(a2) * rad, h, Mathf.Sin(a2) * rad);
                Gizmos.DrawLine(p1, p2);
            }
        }
    }
}