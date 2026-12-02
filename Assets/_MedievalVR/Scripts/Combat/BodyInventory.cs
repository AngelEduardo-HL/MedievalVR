using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MedievalVR.Combat
{
    [RequireComponent(typeof(PlayerCombatRig))]
    public sealed class BodyInventory : MonoBehaviour
    {
        [SerializeField] XRGrabInteractable arrowPrefab;
        [SerializeField, Min(1)] int arrowCapacity = 6;
        [SerializeField, Min(0)] int startingArrows = 6;
        [SerializeField] Vector3 backOffset = new Vector3(.36f, -.45f, -.30f);
        [SerializeField] Vector3 bowOffset = new Vector3(-.25f, -.33f, -.28f);
        [SerializeField] Vector3 quiverOffset = new Vector3(.24f, -.23f, -.25f);

        PlayerCombatRig rig;
        EquipmentSocket leftBack;
        EquipmentSocket rightBack;
        EquipmentSocket bowMount;
        EquipmentSocket quiver;
        bool leftGrip;
        bool rightGrip;

        public int Arrows { get; private set; }

        void Start()
        {
            rig = GetComponent<PlayerCombatRig>();
            if (rig.Head == null || rig.RightHand == null || arrowPrefab == null)
            {
                Debug.LogError("Falta el mando derecho o el prefab de flecha.", this);
                enabled = false;
                return;
            }

            Arrows = Mathf.Clamp(startingArrows, 0, arrowCapacity);
            var manager = rig.RightHand.interactionManager;
            leftBack = CreateSocket("Espalda izquierda", EquipmentKind.MeleeWeapon, .22f, manager);
            rightBack = CreateSocket("Espalda derecha", EquipmentKind.MeleeWeapon, .22f, manager);
            bowMount = CreateSocket("Soporte del arco", EquipmentKind.Bow, .20f, manager);
            quiver = CreateSocket("Carcaj", EquipmentKind.Arrow, .21f, manager);
            quiver.selectEntered.AddListener(StoreArrow);
            PositionSockets();
        }

        void LateUpdate()
        {
            if (rig.HasHeadPosition) PositionSockets();
            TryDrawBackWeapon(rig.LeftHand, rig.LeftController, leftBack, bowMount, bowMount.hasSelection, ref leftGrip);
            TryDrawBackWeapon(rig.RightHand, rig.RightController, rightBack, quiver, Arrows > 0, ref rightGrip);
        }

        void PositionSockets()
        {
            Quaternion heading = rig.BodyRotation;
            Quaternion hanging = heading * Quaternion.Euler(0f, 0f, 180f);
            Vector3 head = rig.Head.position;
            Vector3 side = Vector3.ProjectOnPlane(rig.Head.right, transform.up);
            Quaternion backHeading = side.sqrMagnitude >= .01f
                ? Quaternion.LookRotation(Vector3.Cross(side, transform.up), transform.up) : heading;
            Vector3 back = head + backHeading * new Vector3(0f, backOffset.y, backOffset.z);
            float floorClearance = Vector3.Dot(back - transform.position, transform.up);
            back += transform.up * Mathf.Max(0f, .30f - floorClearance);

            Vector3 shoulderOffset = backHeading * (Vector3.right * Mathf.Abs(backOffset.x));
            leftBack.transform.SetPositionAndRotation(back - shoulderOffset, backHeading * Quaternion.Euler(0f, 0f, 166f));
            rightBack.transform.SetPositionAndRotation(back + shoulderOffset, backHeading * Quaternion.Euler(0f, 0f, 194f));
            bowMount.transform.SetPositionAndRotation(head + heading * bowOffset, hanging);
            quiver.transform.SetPositionAndRotation(head + heading * quiverOffset, heading);
            quiver.socketActive = Arrows < arrowCapacity;
        }

        void TryDrawBackWeapon(NearFarInteractor hand, Transform controller, EquipmentSocket socket,
            EquipmentSocket nearby, bool nearbyHasGear, ref bool wasGripping)
        {
            bool gripping = hand != null && hand.isActiveAndEnabled && hand.selectInput.ReadIsPerformed();
            bool pressed = gripping && !wasGripping;
            wasGripping = gripping;

            if (!pressed || hand.hasSelection || !socket.hasSelection) return;

            Vector3 position = controller.position;
            if (nearbyHasGear && (nearby.transform.position - position).sqrMagnitude <
                (socket.transform.position - position).sqrMagnitude) return;

            var weapon = socket.firstInteractableSelected;
            var manager = hand.interactionManager;
            if (manager != null && manager.IsSelectPossible(hand, weapon))
                manager.SelectEnter((IXRSelectInteractor)hand, weapon);
        }

        public bool IsReachingForQuiver(Vector3 handPosition)
        {
            if (quiver == null || rig.RelativeToHead(handPosition).z >= -.10f) return false;

            float distance = (quiver.transform.position - handPosition).sqrMagnitude;
            return distance <= .28f * .28f && (!rightBack.hasSelection ||
                distance <= (rightBack.transform.position - handPosition).sqrMagnitude);
        }

        public bool TryDrawArrow()
        {
            var hand = rig.RightHand;
            if (Arrows <= 0 || hand == null || !hand.isActiveAndEnabled || hand.hasSelection ||
                hand.interactionManager == null) return false;

            var arrow = Instantiate(arrowPrefab, hand.transform.position, hand.transform.rotation);
            var handAttach = hand.GetAttachTransform(arrow);
            var arrowAttach = arrow.GetAttachTransform(hand);
            Quaternion correction = handAttach.rotation * Quaternion.Inverse(arrowAttach.rotation);
            Vector3 offset = arrow.transform.position - arrowAttach.position;
            arrow.transform.SetPositionAndRotation(
                handAttach.position + correction * offset, correction * arrow.transform.rotation);

            hand.interactionManager.SelectEnter((IXRSelectInteractor)hand, (IXRSelectInteractable)arrow);
            if (!hand.IsSelecting(arrow))
            {
                Destroy(arrow.gameObject);
                return false;
            }

            Arrows--;
            quiver.socketActive = true;
            return true;
        }

        void StoreArrow(SelectEnterEventArgs args)
        {
            if (Arrows >= arrowCapacity) return;
            Arrows++;
            quiver.socketActive = Arrows < arrowCapacity;
            Destroy(args.interactableObject.transform.gameObject);
        }

        EquipmentSocket CreateSocket(string socketName, EquipmentKind kind, float radius, XRInteractionManager manager)
        {
            var holder = new GameObject(socketName);
            holder.SetActive(false);
            holder.transform.SetParent(transform, false);
            var trigger = holder.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = radius;
            var socket = holder.AddComponent<EquipmentSocket>();
            socket.Kind = kind;
            socket.interactionManager = manager;
            socket.showInteractableHoverMeshes = false;
            socket.BackOwner = kind == EquipmentKind.MeleeWeapon ? rig : null;
            socket.recycleDelayTime = kind == EquipmentKind.MeleeWeapon ? .1f : .35f;
            holder.SetActive(true);
            return socket;
        }
    }
}
