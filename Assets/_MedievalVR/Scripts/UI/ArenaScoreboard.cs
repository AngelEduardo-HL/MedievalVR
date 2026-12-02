using TMPro;
using UnityEngine;

namespace MedievalVR.UI
{
    public sealed class ArenaScoreboard : MonoBehaviour
    {
        [SerializeField] GameManager score;
        [SerializeField] WaveLogic waves;
        [SerializeField] TMP_Text scoreValue;
        [SerializeField] TMP_Text waveValue;
        [SerializeField] TMP_Text enemiesValue;

        void OnEnable()
        {
            score.ScoreChanged += UpdateScore;
            waves.ProgressChanged += UpdateWave;
            UpdateScore(score.score);
            UpdateWave();
        }

        void OnDisable()
        {
            score.ScoreChanged -= UpdateScore;
            waves.ProgressChanged -= UpdateWave;
        }

        void UpdateScore(int points) => scoreValue.SetText("{0}", points);

        void UpdateWave()
        {
            waveValue.SetText("{0} / {1}", Mathf.Min(waves.currentWave, WaveLogic.FinalWave), WaveLogic.FinalWave);
            enemiesValue.SetText("{0}", waves.enemiesAlive);
        }
    }
}
