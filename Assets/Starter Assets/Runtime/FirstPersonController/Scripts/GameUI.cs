using UnityEngine;
using TMPro;

public class GameUI : MonoBehaviour
{
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timeSpentText;
    [SerializeField] private GameState gameState;

    private void Awake()
    {
        if (gameState == null)
        {
            gameState = FindFirstObjectByType<GameState>();
        }
    }

    private void Update()
    {
        if (gameState == null)
        {
            return;
        }

        if (scoreText != null)
        {
            scoreText.text = $"Score: {gameState.score}";
        }

        if (timeSpentText != null)
        {
            timeSpentText.text = $"Time: {gameState.timeSpent:F1}";
        }
    }
}
