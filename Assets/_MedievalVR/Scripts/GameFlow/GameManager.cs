using System;
using TMPro;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    public int score = 0;
    public TextMeshProUGUI scoreText;
    public event Action<int> ScoreChanged;

    void Awake()
    {
        instance = this;
        UpdateUI();
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public void AddPoints(int points)
    {
        score += points;
        UpdateUI();
        ScoreChanged?.Invoke(score);
    }

    void UpdateUI()
    {
        if (scoreText != null)
            scoreText.text = "Puntos: " + score;
    }
}
