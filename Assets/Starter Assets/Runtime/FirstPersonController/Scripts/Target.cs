using UnityEngine;

public class Target : MonoBehaviour
{
    private GameState _gameState;

    private void Awake()
    {
        _gameState = FindFirstObjectByType<GameState>();
    }

    private void OnDestroy()
    {
        if (_gameState == null)
        {
            return;
        }

        _gameState.score += 1;
        _gameState.timerStarted = true;
    }
}
