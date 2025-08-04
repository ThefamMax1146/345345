using UnityEngine;

public class TagQueue : MonoBehaviour
{
    public TagPlayerManager playerManager;

    private void Update()
    {
        if (playerManager == null || NetworkManager.Instance == null)
            return;

        if (NetworkManager.Instance.Queue == "Tag")
        {
            if (!playerManager.enabled)
                playerManager.enabled = true;
        }
        else
        {
            if (playerManager.enabled)
                playerManager.enabled = false;
        }
    }
}
