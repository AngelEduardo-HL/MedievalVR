using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

[DisallowMultipleComponent, RequireComponent(typeof(DynamicMoveProvider))]
public sealed class MovimientoConBrazos : MonoBehaviour, IXRInputValueReader<Vector2>
{
    [SerializeField, Min(.02f), Tooltip("Balanceo mínimo (m/s).")] float umbralBalanceo = .08f;
    [SerializeField, Min(.1f), Tooltip("Balanceo al correr (m/s).")] float balanceoParaCorrer = .70f;

    const float RecorridoMinimo = .018f;
    const float RecorridoConRitmo = .010f;
    const float VentanaManos = .17f;
    const float PausaAlInvertir = .27f;
    const float SuavizadoVelocidad = .05f;

    Transform raiz;
    TrackedPoseDriver visor, manoIzquierda, manoDerecha;
    Vector3 anteriorIzquierda, anteriorDerecha, frenteAnterior;
    Balanceo izquierda, derecha;
    int ultimoFrame = -1;
    int faseActual;
    bool hayMuestra;
    float recorridoIzq, recorridoDer, tiempoUltimaPareja, tiempoUltimoImpulso, objetivo, intensidad;

    void OnEnable()
    {
        var movimiento = GetComponent<DynamicMoveProvider>();
        raiz = GetComponentInParent<XROrigin>()?.Origin?.transform;
        visor = movimiento.headTransform?.GetComponent<TrackedPoseDriver>();
        manoIzquierda = movimiento.leftControllerTransform?.GetComponent<TrackedPoseDriver>();
        manoDerecha = movimiento.rightControllerTransform?.GetComponent<TrackedPoseDriver>();
        ultimoFrame = -1;
        ReiniciarGesto();
    }

    Vector2 IXRInputValueReader<Vector2>.ReadValue() => LeerMovimiento();

    bool IXRInputValueReader<Vector2>.TryReadValue(out Vector2 valor)
    {
        valor = LeerMovimiento();
        return valor != Vector2.zero;
    }

    Vector2 LeerMovimiento()
    {
        if (!isActiveAndEnabled) return Vector2.zero;

        int frame = Time.frameCount;
        if (frame != ultimoFrame)
        {
            if (frame != ultimoFrame + 1) ReiniciarGesto();
            ultimoFrame = frame;
            MedirBalanceo();
        }

        return new Vector2(0f, intensidad);
    }

    void MedirBalanceo()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || dt > .15f || raiz == null || !TienePosicion(visor) ||
            !TienePosicion(manoIzquierda) || !TienePosicion(manoDerecha))
        {
            ReiniciarGesto();
            return;
        }

        Vector3 cabeza = raiz.InverseTransformPoint(visor.transform.position);
        Vector3 manoIzq = raiz.InverseTransformPoint(manoIzquierda.transform.position) - cabeza;
        Vector3 manoDer = raiz.InverseTransformPoint(manoDerecha.transform.position) - cabeza;
        Vector3 frente = Vector3.ProjectOnPlane(raiz.InverseTransformDirection(visor.transform.forward), Vector3.up);
        frente = frente.sqrMagnitude >= .01f ? frente.normalized : frenteAnterior;
        Vector3 lateral = Vector3.Cross(Vector3.up, frente);
        float deltaIzq = Avance(manoIzq, anteriorIzquierda, frente);
        float deltaDer = Avance(manoDer, anteriorDerecha, frente);
        anteriorIzquierda = manoIzq;
        anteriorDerecha = manoDer;
        frenteAnterior = frente;

        if (!hayMuestra)
        {
            hayMuestra = true;
            return;
        }

        float ahora = Time.time;
        if (manoIzq.y <= -.14f && manoDer.y <= -.14f &&
            Vector3.Dot(manoIzq, lateral) <= -.04f && Vector3.Dot(manoDer, lateral) >= .04f)
        {
            float suavizado = 1f - Mathf.Exp(-dt / SuavizadoVelocidad);
            izquierda.Registrar(deltaIzq, dt, suavizado, umbralBalanceo, ahora);
            derecha.Registrar(deltaDer, dt, suavizado, umbralBalanceo, ahora);
            DetectarImpulso(deltaIzq, deltaDer, ahora);
        }
        else
        {
            izquierda = derecha = default;
            faseActual = 0;
        }

        float destino = ahora - tiempoUltimoImpulso <= PausaAlInvertir ? objetivo : 0f;
        intensidad = Mathf.MoveTowards(intensidad, destino, dt * (destino > intensidad ? 5f : 10f));
    }

    // Compensa los giros de cabeza y del cuerpo al medir el avance de las manos.
    float Avance(Vector3 actual, Vector3 anterior, Vector3 frente)
    {
        float delta = Vector3.Dot(actual - anterior, frente);
        float relativo = Vector3.Dot(actual, frente) - Vector3.Dot(anterior, frenteAnterior);
        return delta * relativo > 0f ? Mathf.Sign(delta) * Mathf.Min(Mathf.Abs(delta), Mathf.Abs(relativo)) : 0f;
    }

    void DetectarImpulso(float deltaIzq, float deltaDer, float ahora)
    {
        int fase = izquierda.Sentido;
        if (fase == 0 || derecha.Sentido != -fase ||
            ahora - izquierda.Tiempo > VentanaManos || ahora - derecha.Tiempo > VentanaManos)
            return;

        if (fase != faseActual || ahora - tiempoUltimaPareja > VentanaManos)
        {
            faseActual = fase;
            recorridoIzq = recorridoDer = 0f;
        }
        tiempoUltimaPareja = ahora;

        float avanceIzq = fase * deltaIzq;
        float avanceDer = -fase * deltaDer;
        recorridoIzq = Mathf.Max(0f, recorridoIzq + avanceIzq);
        recorridoDer = Mathf.Max(0f, recorridoDer + avanceDer);
        float minimo = ahora - tiempoUltimoImpulso <= PausaAlInvertir + .10f ? RecorridoConRitmo : RecorridoMinimo;
        if (Mathf.Min(recorridoIzq, recorridoDer) < minimo || avanceIzq + avanceDer <= 0f) return;

        float rapidez = (Mathf.Abs(izquierda.Velocidad) + Mathf.Abs(derecha.Velocidad)) * .5f;
        float nivel = Mathf.InverseLerp(umbralBalanceo, Mathf.Max(umbralBalanceo + .01f, balanceoParaCorrer), rapidez);
        objetivo = Mathf.Lerp(.28f, 1f, nivel);
        tiempoUltimoImpulso = ahora;
    }

    static bool TienePosicion(TrackedPoseDriver pose)
    {
        if (pose == null || !pose.isActiveAndEnabled) return false;
        var estado = pose.trackingStateInput.action;
        return estado != null && (estado.ReadValue<int>() & (int)InputTrackingState.Position) != 0;
    }

    void ReiniciarGesto()
    {
        hayMuestra = false;
        frenteAnterior = Vector3.forward;
        izquierda = derecha = default;
        faseActual = 0;
        recorridoIzq = recorridoDer = objetivo = intensidad = 0f;
        tiempoUltimoImpulso = float.NegativeInfinity;
    }

    struct Balanceo
    {
        public float Velocidad;
        public float Tiempo;
        public int Sentido;

        public void Registrar(float delta, float dt, float suavizado, float umbral, float ahora)
        {
            Velocidad = Mathf.Lerp(Velocidad, delta / dt, suavizado);
            if (Mathf.Abs(Velocidad) < umbral || delta * Velocidad <= 0f) return;

            Sentido = Velocidad > 0f ? 1 : -1;
            Tiempo = ahora;
        }
    }
}
