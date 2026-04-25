using UnityEngine;

public class ParallaxBackground : MonoBehaviour
{
    [SerializeField] private float parallaxFactorX;
    [SerializeField] private float parallaxFactorY;
    [SerializeField] private GameObject playerFollowCamera;

    private float lowestPos; // lowest position of the background sprites
    private Vector2 startPos;
    private float spriteLength;

    // for smoothing 
    //public float smoothTime;
    //private Vector2 vel = Vector2.zero;

    void Start()
    {
        startPos = transform.position;
        spriteLength = GetComponent<SpriteRenderer>().bounds.size.x;
        lowestPos = transform.position.y;
    }

    void FixedUpdate()
    {
        float distanceX = playerFollowCamera.transform.position.x * parallaxFactorX;
        float distanceY = playerFollowCamera.transform.position.y * parallaxFactorY;

        Vector2 targetPos = new(Round(startPos.x + distanceX), Mathf.Max(Round(startPos.y + distanceY), lowestPos));
        transform.position = targetPos;

        // smoothing
        //transform.position = Vector2.SmoothDamp(transform.position, targetPos, ref vel, smoothTime);
        
        // camera position relative to this (for infinite scrolling)
        float cameraMovement = playerFollowCamera.transform.position.x * (1f - parallaxFactorX); 

        if (cameraMovement > startPos.x + spriteLength)
        {
            startPos.x += spriteLength;
        }
        else if (cameraMovement < startPos.x - spriteLength)
        {
            startPos.x -= spriteLength;
        }
    }

    private float Round(float num)
    {
        return Mathf.Round(num * 100.0f) * 0.01f;
    }
}
