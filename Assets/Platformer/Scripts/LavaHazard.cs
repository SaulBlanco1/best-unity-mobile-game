using UnityEngine;

public sealed class LavaHazard : MonoBehaviour
{
    private SpriteRenderer lavaRenderer;
    private Transform flowLayer;
    private float flowTravelDistance;

    private void Awake()
    {
        lavaRenderer = GetComponent<SpriteRenderer>();
        flowLayer = transform.Find("Lava Flow");
        SpriteRenderer flowRenderer = flowLayer == null ? null : flowLayer.GetComponent<SpriteRenderer>();
        if (lavaRenderer != null && flowRenderer != null)
        {
            flowTravelDistance = Mathf.Max(0f, lavaRenderer.size.x - flowRenderer.bounds.size.x);
        }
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

        if (flowLayer != null)
        {
            float flowX = flowTravelDistance > 0f
                ? Mathf.PingPong(Time.time * 0.35f, flowTravelDistance) - flowTravelDistance * 0.5f
                : 0f;
            float flowY = 0.06f + Mathf.Sin(Time.time * 2.2f) * 0.02f;
            flowLayer.localPosition = new Vector3(flowX, flowY, -0.01f);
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
