using UnityEngine;

public class GameState : MonoBehaviour
{
    public int score;
    public float timeSpent;
    public bool timerStarted;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        score = 0;
        timeSpent = 0f;
        timerStarted = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (timerStarted)
        {
            timeSpent += Time.deltaTime;
        }
    }
}
