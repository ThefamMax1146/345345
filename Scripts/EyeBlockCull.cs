using UnityEngine;
using Photon.Pun;

public class EyeBlockCull : MonoBehaviourPunCallbacks
{
    [SerializeField] public string layerName = "Cull";
    public int LayerIndex = 10;

    private void Start()
    {
        LayerIndex = LayerMask.NameToLayer(layerName);

        if (photonView.IsMine)
        {
            gameObject.layer = LayerIndex;
        }
    }
}
