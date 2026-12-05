using UnityEngine;

public class camerarecoil : MonoBehaviour
{
    [SerializeField] private Transform recoilTarget;
    [SerializeField] private float recoilAngle = 2f;
    [SerializeField] private float recoverySpeed = 10f;
    [SerializeField] private float maxRecoil = 10f;

    private float currentRecoil;
    private Quaternion baseLocalRotation;

    private void Awake()
    {
        if (recoilTarget == null)
        {
            recoilTarget = transform;
        }

        baseLocalRotation = recoilTarget.localRotation;
    }

    private void Update()
    {
        currentRecoil = Mathf.MoveTowards(currentRecoil, 0f, recoverySpeed * Time.deltaTime);
        recoilTarget.localRotation = baseLocalRotation * Quaternion.Euler(-currentRecoil, 0f, 0f);
    }

    public void Recoil()
    {
        ApplyRecoil(recoilAngle);
    }

    public void ApplyRecoil(float recoilAngle)
    {
        currentRecoil = Mathf.Clamp(currentRecoil + recoilAngle, 0f, maxRecoil);
    }
}
