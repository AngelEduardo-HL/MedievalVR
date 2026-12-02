using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MedievalVR.Combat
{
    public sealed class EquipmentSocket : XRSocketInteractor, IXRSelectFilter
    {
        const float DrawReach = .26f;

        public EquipmentKind Kind { get; set; }
        internal PlayerCombatRig BackOwner { get; set; }

        bool IXRSelectFilter.canProcess => isActiveAndEnabled;

        public override bool CanHover(IXRHoverInteractable interactable)
        {
            return socketActive && !hasSelection && Accepts(interactable) && base.CanHover(interactable);
        }

        public override bool CanSelect(IXRSelectInteractable interactable)
        {
            return socketActive && Accepts(interactable) && base.CanSelect(interactable);
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (BackOwner != null && args.interactableObject is XRGrabInteractable grab)
                grab.selectFilters.Add(this);

            base.OnSelectEntered(args);
        }

        protected override void OnSelectExiting(SelectExitEventArgs args)
        {
            if (args.interactableObject is XRGrabInteractable grab)
                grab.selectFilters.Remove(this);

            base.OnSelectExiting(args);
        }

        bool IXRSelectFilter.Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
        {
            if (ReferenceEquals(interactor, this)) return true;

            var rig = BackOwner;
            if (rig == null || !rig.HasHeadPosition) return false;

            Transform hand = ReferenceEquals(interactor, rig.LeftHand) && rig.HasLeftPosition ? rig.LeftController
                : ReferenceEquals(interactor, rig.RightHand) && rig.HasRightPosition ? rig.RightController : null;
            return hand != null &&
                (hand.position - transform.position).sqrMagnitude <= DrawReach * DrawReach &&
                Vector3.Dot(hand.position - rig.Head.position, transform.forward) < -.08f;
        }

        bool Accepts(IXRInteractable interactable)
        {
            if (interactable is not XRGrabInteractable grab || !grab.TryGetComponent(out WeaponImpact weapon) ||
                (grab.TryGetComponent(out ArrowProjectile arrow) && arrow.IsFlying))
                return false;

            return weapon.Kind == Kind || (Kind == EquipmentKind.MeleeWeapon && weapon.Kind == EquipmentKind.Shield);
        }
    }
}
