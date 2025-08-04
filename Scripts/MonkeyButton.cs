using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider), typeof(Renderer))]
public class MonkeyButton : MonoBehaviour
{
    [HideInInspector] public Color highlightColor = Color.red;
    [HideInInspector] public Color originalColor;
    private AudioClip[] hitClips;

    private Renderer rend;
    private AudioSource audioSource;
    private bool canPlay = true;
    private float cooldown = 0.8f;

    void Awake()
    {
        rend = GetComponent<Renderer>();
        originalColor = rend.material.color;

        var col = GetComponent<Collider>();
        col.isTrigger = true;

        var audioObj = GameObject.FindGameObjectWithTag("AudioSound");
        if (audioObj != null)
        {
            audioSource = audioObj.GetComponent<AudioSource>();
        }

        hitClips = Resources.LoadAll<AudioClip>("hitsounds");
    }

    void OnTriggerEnter(Collider other)
    {
        if (!canPlay || !other.CompareTag("HandTag")) return;

        rend.material.color = highlightColor;

        if (hitClips != null && hitClips.Length > 0 && audioSource != null)
        {
            var matching = System.Array.FindAll(hitClips, c => c.name.Contains("KeyClick"));
            if (matching.Length > 0)
            {
                var clip = matching[Random.Range(0, matching.Length)];
                audioSource.PlayOneShot(clip);
            }
        }

        StartCoroutine(Cooldown());
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("HandTag"))
        {
            rend.material.color = originalColor;
        }
    }

    IEnumerator Cooldown()
    {
        canPlay = false;
        yield return new WaitForSeconds(cooldown);
        canPlay = true;
    }
}
