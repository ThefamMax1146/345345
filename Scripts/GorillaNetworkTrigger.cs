using UnityEngine;

public class GorillaNetworkTrigger : MonoBehaviour
{
    [Header("Queue Settings")]
    public string TargetQueue = "DEFAULT";

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && other.GetComponent<NetworkPlayer>()?.View.IsMine == true)
        {
        }
    }
}