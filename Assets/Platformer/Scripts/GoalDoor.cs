using UnityEngine;

public sealed class GoalDoor : MonoBehaviour
{
    [SerializeField] private LevelController levelController;

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlatformerPlayerController player = other.GetComponent<PlatformerPlayerController>();
        if (player != null && !player.IsDead)
        {
            levelController.CompleteLevel();
        }
    }
}
