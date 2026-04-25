using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Bug fixing: invalidate the cache after the initialization of PixelPerfect component
/// </summary>
public class CameraInitializer : MonoBehaviour
{
    private void OnEnable()
    {
        if (TryGetComponent<CinemachineConfiner2D>(out var confiner))
        {
            StartCoroutine(InvalidateConfinerCache(confiner));
        }
    }

    private IEnumerator InvalidateConfinerCache(CinemachineConfiner2D confiner)
    {
        yield return new WaitForEndOfFrame();
        confiner.InvalidateBoundingShapeCache();
    }
}
