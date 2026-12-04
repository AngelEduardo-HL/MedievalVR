using System.Collections;
using UnityEngine;

public class Doors : MonoBehaviour
{
    [Header("Configuración de Puertas")]
    [Tooltip("Arrastra aquí las puertas/rejas que bajarán y subirán")]
    public Transform[] doors;

    [Tooltip("Distancia en metros que bajarán las puertas")]
    public float openDistance = 3.5f;

    [Tooltip("Segundos que tarda en bajar o subir la puerta")]
    public float timeMoving = 2f;

    [Tooltip("Segundos de espera antes de cerrarse tras salir el último enemigo")]
    public float closeDelay = 2.5f;

    private Vector3[] closedPositions;
    private Vector3[] openPositions;
    private Coroutine moveRoutine;
    private bool initialized;
    private bool isOpen;

    void Awake()
    {
        InitializePositions();
    }

    private void InitializePositions()
    {
        if (initialized || doors == null || doors.Length == 0) return;

        closedPositions = new Vector3[doors.Length];
        openPositions = new Vector3[doors.Length];

        for (int i = 0; i < doors.Length; i++)
        {
            if (doors[i] != null)
            {
                closedPositions[i] = doors[i].localPosition;
                openPositions[i] = closedPositions[i] - new Vector3(0f, openDistance, 0f);
            }
        }
        initialized = true;
    }

    public void OpenDoor()
    {
        InitializePositions();
        if (isOpen) return;
        isOpen = true;
        StartMoving(openPositions, 0f);
    }

    public void CloseDoor()
    {
        InitializePositions();
        if (!isOpen) return;
        isOpen = false;
        StartMoving(closedPositions, 0f);
    }

    public void CloseDoorDelayed()
    {
        InitializePositions();
        if (!isOpen) return;
        isOpen = false;
        StartMoving(closedPositions, closeDelay);
    }

    private void StartMoving(Vector3[] targetPositions, float delay)
    {
        if (doors == null || doors.Length == 0) return;
        if (moveRoutine != null) StopCoroutine(moveRoutine);
        moveRoutine = StartCoroutine(MoveDoorsRoutine(targetPositions, delay));
    }

    private IEnumerator MoveDoorsRoutine(Vector3[] targetPositions, float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        Vector3[] startPositions = new Vector3[doors.Length];
        for (int i = 0; i < doors.Length; i++)
        {
            if (doors[i] != null) startPositions[i] = doors[i].localPosition;
        }

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, timeMoving);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float smoothT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));

            for (int i = 0; i < doors.Length; i++)
            {
                if (doors[i] != null)
                    doors[i].localPosition = Vector3.Lerp(startPositions[i], targetPositions[i], smoothT);
            }

            yield return null;
        }

        for (int i = 0; i < doors.Length; i++)
        {
            if (doors[i] != null) doors[i].localPosition = targetPositions[i];
        }
    }
}