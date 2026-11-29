using UnityEngine;

public class LevelTransition : MonoBehaviour
{
    [SerializeField] private string nextSceneName = "LevelBos";
    [SerializeField] private float delay = 0.5f;

    private bool triggered;

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("[LevelTransition] Trigger masuk: " + other.name);
        if (triggered) return;
        if (other.GetComponent<PlayerMovement>() == null)
        {
            Debug.Log("[LevelTransition] Bukan player, diabaikan: " + other.name);
            return;
        }
        Debug.Log("[LevelTransition] Player ketemu! Pindah ke " + nextSceneName);
        triggered = true;
        Invoke(nameof(LoadNextLevel), delay);
    }

    private void LoadNextLevel()
    {
        LoadingScreenManager.LoadScene(nextSceneName);
    }
}