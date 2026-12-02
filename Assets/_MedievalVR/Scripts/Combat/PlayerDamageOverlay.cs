using UnityEngine;

namespace MedievalVR.Combat
{
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class PlayerDamageOverlay : MonoBehaviour
    {
        [SerializeField] Material overlayMaterial;
        [SerializeField, Range(0f, .9f), Tooltip("Vida crítica.")] float criticalHealth = .2f;
        [SerializeField, Min(.01f), Tooltip("Duración del fundido.")] float fadeTime = .18f;

        static readonly int OpacityId = Shader.PropertyToID("_Opacity");
        static readonly int BlackoutId = Shader.PropertyToID("_Blackout");

        DamageableTarget health;
        Material material;
        float opacity;
        float blackout;
        bool damageVisible = true;

        internal Material RenderMaterial => isActiveAndEnabled && (opacity > 0f || blackout > 0f) ? material : null;

        void Awake()
        {
            health = GetComponentInParent<DamageableTarget>();
            if (overlayMaterial != null) material = new Material(overlayMaterial);
        }

        void Update()
        {
            if (health == null || material == null) return;

            float remaining = health.CurrentHealth / health.MaximumHealth;
            float desired = damageVisible ? Mathf.InverseLerp(1f, criticalHealth, remaining) : 0f;
            opacity = Mathf.MoveTowards(opacity, desired, Time.unscaledDeltaTime / fadeTime);
            material.SetFloat(OpacityId, opacity);
        }

        public void SetBlackout(float value)
        {
            blackout = Mathf.Clamp01(value);
            if (material != null) material.SetFloat(BlackoutId, blackout);
        }

        public void ShowDamage(bool visible)
        {
            damageVisible = visible;
            if (visible) return;
            opacity = 0f;
            if (material != null) material.SetFloat(OpacityId, 0f);
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
