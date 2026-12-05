using UnityEngine;

public class Goal : MonoBehaviour
{
    private GameState _gameState;

    private void Awake()
    {
        _gameState = FindFirstObjectByType<GameState>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_gameState == null)
        {
            return;
        }

        _gameState.timerStarted = false;
    }
}
