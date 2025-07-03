using UnityEngine;
using System;

public class FrogGroundChecker : MonoBehaviour
{
    public event Action OnLanded;

    public bool IsGrounded { get; private set; }

    [Header("Ground Check Settings")]
    [SerializeField] private Vector2 boxSize = new Vector2(0.5f, 0.1f);
    [SerializeField] private LayerMask platformLayer;
    [SerializeField] private Vector2 boxOffset = Vector2.zero;

    private bool wasGrounded = false;

    void FixedUpdate()
    {
        Vector2 checkPos = (Vector2)transform.position + boxOffset;

        bool groundedNow = Physics2D.OverlapBox(checkPos, boxSize, 0f, platformLayer);
        IsGrounded = groundedNow;

        if (!wasGrounded && groundedNow)
        {
            OnLanded?.Invoke();
        }

        wasGrounded = groundedNow;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector2 checkPos = (Vector2)transform.position + boxOffset;
        Gizmos.DrawWireCube(checkPos, boxSize);
    }
}
