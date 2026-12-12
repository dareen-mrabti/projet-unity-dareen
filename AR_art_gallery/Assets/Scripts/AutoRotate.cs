using UnityEngine;

public class AutoRotate : MonoBehaviour
{
    [Tooltip("Vitesse de rotation en degrés par seconde")]
    public float rotationSpeed = 30f;

    void Update()
    {
        transform.Rotate(0f, rotationSpeed * Time.deltaTime, 0f, Space.Self);
    }
}
