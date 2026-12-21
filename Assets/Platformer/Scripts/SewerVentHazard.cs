using UnityEngine;

public sealed class SewerVentHazard : MonoBehaviour
{
    private SpriteRenderer[] smokePuffs;

    private void Awake()
    {
        Transform smoke = transform.Find("Smoke Puffs");
        smokePuffs = smoke == null ? null : smoke.GetComponentsInChildren<SpriteRenderer>(true);
    }

    private void Update()
    {
        if (smokePuffs == null)
        {
            return;
        }

        for (int i = 0; i < smokePuffs.Length; i++)
        {
            SpriteRenderer puff = smokePuffs[i];
            if (puff == null)
            {
                continue;
            }

            float age = Mathf.Repeat(Time.time * 0.7f + i / (float)smokePuffs.Length, 1f);
            float drift = Mathf.Sin(Time.time * 2.1f + i * 2.2f) * 0.07f;
            puff.transform.localPosition = new Vector3(drift, 0.16f + age * 0.86f, -0.02f);
            puff.transform.localScale = Vector3.one * Mathf.Lerp(0.34f, 0.78f, age);
            puff.color = new Color(0.68f, 0.72f, 0.78f, Mathf.Lerp(0.48f, 0f, age));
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
