    using UnityEngine;
using UnityEngine.UI;

public class CastleController : MonoBehaviour
{
    public int maxHealth = 10;
    [SerializeField] private Slider healthSlider;

    public int CurrentHealth { get; private set; }

    void Start()
    {
        CurrentHealth = maxHealth;
        UpdateHealthSlider();
    }

    public void DealDamage(int damage)
    {
        if (damage <= 0 || CurrentHealth <= 0)
        {
            return;
        }

        CurrentHealth = Mathf.Max(CurrentHealth - damage, 0);
        UpdateHealthSlider();

        if (CurrentHealth == 0)
        {
            Debug.Log("Castle destroyed");
        }
    }

    private void UpdateHealthSlider()
    {
        if (healthSlider == null)
        {
            return;
        }

        float healthPercent = maxHealth > 0 ? (float)CurrentHealth / maxHealth : 0f;
        healthSlider.value = Mathf.Clamp01(healthPercent);
    }
}
