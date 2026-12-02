using System.Collections;
using System.Collections.Generic;
using MedievalVR.Combat;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MedievalVR.UI
{
    public sealed class ArenaInterface : MonoBehaviour
    {
        [SerializeField] PlayerCombatRig player;
        [SerializeField] WaveLogic waves;
        [SerializeField] GameManager score;
        [SerializeField] Transform arenaEntry;
        [SerializeField] Transform resultEntry;
        [SerializeField] GameObject preparation;
        [SerializeField] GameObject options;
        [SerializeField] GameObject credits;
        [SerializeField] GameObject scoreboard;
        [SerializeField] GameObject victory;
        [SerializeField] GameObject defeat;
        [SerializeField] TMP_Text victoryScore;
        [SerializeField] TMP_Text defeatScore;
        [SerializeField] TMP_Text defeatRounds;

        enum Stage { Preparation, Entering, Battle, Results }

        Stage stage;
        XROrigin origin;
        DamageableTarget health;
        MovimientoConBrazos movement;
        PlayerDamageOverlay screen;
        float fade;

        void Awake()
        {
            origin = player.GetComponent<XROrigin>();
            health = player.GetComponent<DamageableTarget>();
            movement = player.GetComponentInChildren<MovimientoConBrazos>();
            screen = origin.Camera.GetComponent<PlayerDamageOverlay>();
        }

        void OnEnable()
        {
            health.Died += OnDefeat;
            waves.BattleWon += OnVictory;
        }

        void OnDisable()
        {
            if (health != null) health.Died -= OnDefeat;
            if (waves != null) waves.BattleWon -= OnVictory;
        }

        public void ShowPreparation() => ShowPreparationPage(preparation);
        public void ShowOptions() => ShowPreparationPage(options);
        public void ShowCredits() => ShowPreparationPage(credits);

        void ShowPreparationPage(GameObject page)
        {
            if (stage != Stage.Preparation) return;
            preparation.SetActive(page == preparation);
            options.SetActive(page == options);
            credits.SetActive(page == credits);
        }

        public void StartBattle()
        {
            if (stage != Stage.Preparation) return;
            stage = Stage.Entering;
            StartCoroutine(EnterArena());
        }

        IEnumerator EnterArena()
        {
            movement.enabled = false;
            yield return FadeTo(1f);
            MovePlayer(arenaEntry);
            preparation.SetActive(false);
            scoreboard.SetActive(true);
            stage = Stage.Battle;
            waves.BeginWaves();
            movement.enabled = true;
            yield return FadeTo(0f);
        }

        void OnVictory() => Finish(true);
        void OnDefeat(DamageableTarget health) => Finish(false);

        void Finish(bool won)
        {
            if (stage != Stage.Battle) return;
            stage = Stage.Results;
            waves.StopWaves();
            movement.enabled = false;
            StopAllCoroutines();
            StartCoroutine(ShowResults(won, score.score, waves.CompletedWaves));
        }

        IEnumerator ShowResults(bool won, int points, int rounds)
        {
            if (won) yield return new WaitForSecondsRealtime(1.2f);
            yield return FadeTo(1f);
            screen.ShowDamage(false);
            MovePlayer(resultEntry);
            scoreboard.SetActive(false);
            victoryScore.SetText("{0}", points);
            defeatScore.SetText("{0}", points);
            defeatRounds.SetText("Rondas superadas   {0} / {1}", rounds, WaveLogic.FinalWave);
            victory.SetActive(won);
            defeat.SetActive(!won);
            yield return FadeTo(0f);
        }

        IEnumerator FadeTo(float target)
        {
            while (fade != target)
            {
                fade = Mathf.MoveTowards(fade, target, 4f * Time.unscaledDeltaTime);
                screen.SetBlackout(fade);
                yield return null;
            }
        }

        void MovePlayer(Transform target)
        {
            var carried = new HashSet<XRGrabInteractable>();
            CollectHeld(player.LeftHand, carried);
            CollectHeld(player.RightHand, carried);
            foreach (var socket in player.GetComponentsInChildren<EquipmentSocket>())
                CollectHeld(socket, carried);

            var root = origin.Origin.transform;
            Vector3 oldPosition = root.position;
            Quaternion oldRotation = root.rotation;
            float headHeight = Vector3.Dot(origin.Camera.transform.position - oldPosition, root.up);
            var character = origin.Origin.GetComponent<CharacterController>();
            bool restoreController = character != null && character.enabled;
            if (restoreController) character.enabled = false;

            origin.MatchOriginUpCameraForward(target.up, target.forward);
            origin.MoveCameraToWorldLocation(target.position + target.up * headHeight);

            Quaternion turn = root.rotation * Quaternion.Inverse(oldRotation);
            foreach (var grab in carried)
            {
                var body = grab.GetComponent<Rigidbody>();
                body.position = root.position + turn * (body.position - oldPosition);
                body.rotation = turn * body.rotation;
                if (body.isKinematic) continue;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }

            if (restoreController) character.enabled = true;
            Physics.SyncTransforms();
        }

        static void CollectHeld(IXRSelectInteractor hand, HashSet<XRGrabInteractable> carried)
        {
            if (hand == null) return;
            foreach (var selected in hand.interactablesSelected)
                if (selected is XRGrabInteractable grab) carried.Add(grab);
        }
    }
}
