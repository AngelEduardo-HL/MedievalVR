using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MedievalVR.Combat
{
    public sealed class HealthPickup : XRSimpleInteractable
    {
        [SerializeField, Min(1f), Tooltip("Vida que recupera.")]
        float healing = 30f;

        [Header("Efecto Visual en VR")]
        [SerializeField] float rotateSpeed = 60f;
        [SerializeField] float bobAmplitude = 0.08f;
        [SerializeField] float bobFrequency = 2f;

        Vector3 startPos;
        bool collected;

        void Start()
        {
            startPos = transform.position;
        }

        void Update()
        {
            if (collected) return;
            // Rotación y flotación suave para que destaque en la arena
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
            float newY = startPos.y + Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);
        }

        public override bool IsSelectableBy(IXRSelectInteractor interactor)
        {
            var player = interactor.transform.GetComponentInParent<PlayerCombatRig>();
            return !collected && player != null && player.Health.CanHeal && base.IsSelectableBy(interactor);
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            var player = args.interactorObject.transform.GetComponentInParent<PlayerCombatRig>();
            if (!collected && player != null && player.Health.TryHeal(healing))
            {
                collected = true;
                Destroy(gameObject);
            }
        }
    }
}