using UnityEngine;

/// <summary>
/// Represents the central core. Any bullet that reaches it ends the game.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Core : MonoBehaviour
{
    public void HandleHit()
    {
        GameManager.Instance.GameOver();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Bullet"))
        {
            HandleHit();
        }
    }
}
