using System.Collections;
using UnityEngine;

public class AudioTrigger : MonoBehaviour
{
    public AudioSource audioSource;

	public AudioClip[] possibleSounds;

	private bool canClick;

	public float cooldownTime = 0.8f;

	private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("HandTag"))
        {
			PlayRandomSound();

			StartCoroutine(Cooldown());
		}
    }

    private void Start()
    {
        canClick = true;

        {
            GameObject audioObject = GameObject.FindGameObjectWithTag("AudioSound");
            {
                audioSource = audioObject.GetComponent<AudioSource>();
            }
        }
    }

    private void PlayRandomSound()
	{
		if (possibleSounds.Length > 0)
		{
			AudioClip randomClip = possibleSounds[Random.Range(0, possibleSounds.Length)];

			audioSource.PlayOneShot(randomClip);
		}
	}

	private IEnumerator Cooldown()
	{
		canClick = false; 

		yield return new WaitForSeconds(cooldownTime);

		canClick = true; 
	}
}