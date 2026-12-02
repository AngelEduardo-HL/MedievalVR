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

        DamageableTarget health;
        Material material;
        float opacity;

        internal Material RenderMaterial => isActiveAndEnabled && opacity > 0f ? material : null;

        void Awake()
        {
            health = GetComponentInParent<DamageableTarget>();
            if (overlayMaterial != null) material = new Material(overlayMaterial);
        }

        void Update()
        {
            if (health == null || material == null) return;

            float remaining = health.CurrentHealth / health.MaximumHealth;
            float desired = Mathf.InverseLerp(1f, criticalHealth, remaining);
            opacity = Mathf.MoveTowards(opacity, desired, Time.unscaledDeltaTime / fadeTime);
            material.SetFloat(OpacityId, opacity);
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
