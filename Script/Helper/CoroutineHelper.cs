using System.Collections;
using UnityEngine;

/// <summary>
/// Allows non-MonoBehavior classes to start and stop coroutines. (Behavior graph classes)
/// </summary>
public class CoroutineHelper : MonoBehaviour
{
    public static CoroutineHelper Instance { get; private set; }

    void Awake()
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

    /// <summary>
    /// Starts a Coroutine through CoroutineHelper.
    /// </summary>
    /// <param name="coroutine">The Coroutine reference to be started.</param>
    /// <returns>A reference to the started Coroutine.</returns>
    public Coroutine RunCoroutine(IEnumerator coroutine)
    {
        return StartCoroutine(coroutine);
    }

    /// <summary>
    /// Stops a Coroutine through CoroutineHelper.
    /// </summary>
    /// <param name="coroutine">The Coroutine reference to be stopped.</param>
    public void RemoveCoroutine(Coroutine coroutine)
    {
        StopCoroutine(coroutine);
    }
}
