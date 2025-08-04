using UnityEngine;
using System.Collections.Generic;
using Photon.Pun;

public class OfflineRig : MonoBehaviour
{
    public List<GameObject> offlineObjects = new List<GameObject>();
    public NetworkManager NetworkManager;
    public Renderer[] OfflineColors;

    private void Update()
    {
        if (PhotonNetwork.InRoom == false)
        {
            foreach (GameObject obj in offlineObjects)
            {
                if (obj != null)
                {
                    obj.SetActive(true);

                    foreach (Renderer rend in OfflineColors)
                    {
                        rend.material.color = NetworkManager.PlayerColor;
                    }
                }
            }
        }
        if (PhotonNetwork.InRoom)
        {
            foreach (GameObject obj in offlineObjects)
            {
                if (obj != null)
                {
                    obj.SetActive(false);
                }
            }
        }
    }
}