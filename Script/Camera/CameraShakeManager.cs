using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// The manager for the camera shake.
/// </summary>
public class CameraShakeManager : MonoBehaviour
{
    public static CameraShakeManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void GenerateCameraShake(CinemachineImpulseSource source, float shakeForce)
    {
        source.GenerateImpulseWithForce(shakeForce);
    }
}
