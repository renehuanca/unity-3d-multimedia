using UnityEngine;

public class PhotoAudioTrigger : MonoBehaviour
{
    public AudioSource audioSource;
    private bool played = false;

    private void OnTriggerEnter(Collider other)
    {
        if (played) return;

        if (other.CompareTag("Player"))
        {
            audioSource.Play();
            played = true;
        }
    }
}