using UnityEngine;

public class DeathZone : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            if (!collision.GetComponent<Frog_wmg1>().isDead)
            {
                collision.GetComponent<Frog_wmg1>().DeathTrigger();
            }
        }
    }
}
