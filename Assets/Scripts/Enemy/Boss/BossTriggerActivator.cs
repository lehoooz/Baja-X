using UnityEngine;

public class BossTriggerActivator : MonoBehaviour
{
    [SerializeField] private GameObject bossTrigger; // drag BossTrigger (child Boss) ke sini

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerMovement>() != null)
        {
            if (bossTrigger != null)
                bossTrigger.SetActive(true); // aktifkan trigger boss
            gameObject.SetActive(false); // nonaktifkan diri sendiri
        }
    }
}
