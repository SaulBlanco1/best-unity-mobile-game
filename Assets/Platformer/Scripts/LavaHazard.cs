using UnityEngine;

public sealed class LavaHazard : MonoBehaviour
{
    private SpriteRenderer lavaRenderer;

    private void Awake()
    {
        lavaRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (lavaRenderer != null)
        {
            float pulse = (Mathf.Sin(Time.time * 3f) + 1f) * 0.5f;
            lavaRenderer.color = Color.Lerp(
                new Color(1f, 0.82f, 0.58f),
                Color.white,
                pulse * 0.18f);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlatformerPlayerController player = other.GetComponent<PlatformerPlayerController>();
        if (player != null)
        {
            player.Die();
        }
    }
}
