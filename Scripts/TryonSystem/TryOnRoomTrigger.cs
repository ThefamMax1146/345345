using UnityEngine;
using System.Collections.Generic;

public class TryOnRoomTrigger : MonoBehaviour
{
    public static bool ActiveZone = false;

    private static HashSet<GameObject> playersInZone = new HashSet<GameObject>();

    private static Dictionary<string, string> lastTriedOnCosmetics = new();

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") || IsPlayerObject(other))
        {
            playersInZone.Add(other.gameObject);
            ActiveZone = playersInZone.Count > 0;

            foreach (var changer in FindObjectsOfType<CosmeticChanger>())
            {
                if (lastTriedOnCosmetics.TryGetValue(changer.CosmeticType, out var cosmeticName) &&
                    changer.CosmeticName == cosmeticName)
                {
                    changer.ReequipTryOn();
                }
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") || IsPlayerObject(other))
        {
            playersInZone.Remove(other.gameObject);
            ActiveZone = playersInZone.Count > 0;

            if (!ActiveZone)
            {
                RestoreOriginalCosmetics();
            }
        }
    }

    private bool IsPlayerObject(Collider other)
    {
        NetworkPlayer networkPlayer = other.GetComponentInParent<NetworkPlayer>();
        if (networkPlayer != null)
            return true;

        if (other.CompareTag("HandTag"))
        {
            Transform parent = other.transform;
            while (parent != null)
            {
                if (parent.CompareTag("Player"))
                    return true;
                parent = parent.parent;
            }
        }

        return false;
    }

    private void RestoreOriginalCosmetics()
    {
        var changers = FindObjectsOfType<CosmeticChanger>();
        var wardrobe = GlitchedCatStudios.Wardrobe.GcsWardrobeManager.GetInstance();

        foreach (var changer in changers)
        {
            if (!changer.IsEquippedOnPlayer) continue;

            lastTriedOnCosmetics[changer.CosmeticType] = changer.CosmeticName;

            NetworkManager.Instance.SetCosmetic(changer.CosmeticType, "Empty");
            changer.ForceUnequipVisuals();

            if (wardrobe != null && wardrobe.cosData != null &&
                wardrobe.cosData.TryGetValue(changer.CosmeticType, out var originalCosmetic) &&
                !string.IsNullOrEmpty(originalCosmetic) &&
                originalCosmetic != "Empty" && originalCosmetic != "EmptyLol")
            {
                NetworkManager.Instance.SetCosmetic(changer.CosmeticType, originalCosmetic);
            }
        }
    }

    private void Update()
    {
        playersInZone.RemoveWhere(player => player == null);
        ActiveZone = playersInZone.Count > 0;
    }
}
