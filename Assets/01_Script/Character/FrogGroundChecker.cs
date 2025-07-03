using UnityEngine;

public class FrogGroundChecker : MonoBehaviour
{
    public Frog_wmg frog;

    public float elapsedHight = 1f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Platform"))
        {
            float frogY = frog.transform.position.y;
            float savedY = frog.GetSavedPosition().y;

            if (frog.GetComponent<Rigidbody2D>().linearVelocityY <= 0f && frogY > savedY + elapsedHight)
            {
                frog.UpdateSavedPosition(frog.transform.position);
                
                Camera.main.GetComponent<CameraFollower>().MoveCameraToY(frogY);
            }
        }
    }
}
