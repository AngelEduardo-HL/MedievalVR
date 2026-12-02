using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalVR.UI
{
    public sealed class ArenaOptions : MonoBehaviour
    {
        const string VolumeKey = "MedievalVR.Volume";

        [SerializeField] Slider volume;
        [SerializeField] TMP_Text volumeValue;

        static float SavedVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));

        internal static void ApplySavedVolume() => AudioListener.volume = SavedVolume;

        void OnEnable()
        {
            volume.SetValueWithoutNotify(SavedVolume);
            UpdateLabel(volume.value);
        }

        void OnDisable() => PlayerPrefs.Save();

        public void SetVolume(float value)
        {
            AudioListener.volume = value;
            PlayerPrefs.SetFloat(VolumeKey, value);
            UpdateLabel(value);
        }

        void UpdateLabel(float value) => volumeValue.text = Mathf.RoundToInt(value * 100f) + " %";
    }
}
