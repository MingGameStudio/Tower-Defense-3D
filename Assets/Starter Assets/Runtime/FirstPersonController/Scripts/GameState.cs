using System.Data;
using UnityEngine;

public class GameState : MonoBehaviour
{
    public int score;
    public float timeSpent;
    public bool timerStarted;

    private float reloadTime = 2f;
    public float reloadTimer;
    public int bulletNumber;
    private int maxBulletNumber = 6;
    public bool isAiming;

    void Start()
    {
        score = 0;
        timeSpent = 0f;
        timerStarted = false;

        reloadTimer = 0f;
        bulletNumber = 6;
        isAiming = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (timerStarted)
        {
            timeSpent += Time.deltaTime;
        }
        if (reloadTimer > 0)
        {
            reloadTimer -= Time.deltaTime;
            if (reloadTimer <= 0)
            {
                bulletNumber = maxBulletNumber;
            }
        }   
    }
}
