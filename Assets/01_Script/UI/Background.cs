using UnityEngine;

public class Background : MonoBehaviour
{
    private Camera cam;
    private Vector3 startPos;

    private void Awake()
    {
        cam = GameObject.Find("Main Camera").GetComponent<Camera>();
        startPos = transform.position;
    }

    private void Start()
    {
        GameManager.I.OnRestart += InitializeBackground;
    }

    private void OnDisable()
    {
        GameManager.I.OnRestart -= InitializeBackground;
    }

    private void OnBecameInvisible()
    {
        if (Application.isPlaying)
        {
            Vector3 camRange = cam.WorldToViewportPoint(this.transform.position);

            if (camRange.y < 0)
            {
                transform.position = new Vector3(transform.position.x, transform.position.y + 30f);
            }
        }
    }

    private void InitializeBackground()
    {
        transform.position = startPos;
    }
}
