using UnityEngine;

public class GunRecoil : MonoBehaviour
{
    [SerializeField] private float recoilDistance = 0.05f;
    [SerializeField] private float recoverySpeed = 10f;
    [SerializeField] private float maxRecoil = 0.2f;

    private float currentRecoil;
    private Vector3 baseLocalPosition;

    private void Awake()
    {
        baseLocalPosition = transform.localPosition;
    }

    private void Update()
    {
        currentRecoil = Mathf.MoveTowards(currentRecoil, 0f, recoverySpeed * Time.deltaTime);
        transform.localPosition = baseLocalPosition + new Vector3(0f, 0f, -currentRecoil);
    }

    public void Recoil()
    {
        ApplyRecoil(recoilDistance);
    }

    public void ApplyRecoil(float recoilDistance)
    {
        currentRecoil = Mathf.Clamp(currentRecoil + recoilDistance, 0f, maxRecoil);
    }
}
