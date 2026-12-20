using UnityEngine;

public sealed class SpikeHazard : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        PlatformerPlayerController player = other.GetComponent<PlatformerPlayerController>();
        if (player != null)
        {
            player.Die();
        }
    }
}
