using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using GlitchedCatStudios.Wardrobe;

public class GcsRemoveDuplicateItems : MonoBehaviour
{
    private void OnEnable()
    {
        StartCoroutine(Login());
    }

    private IEnumerator Login()
    {
        yield return new WaitUntil(() => PlayFabClientAPI.IsClientLoggedIn());

        PlayFabClientAPI.GetUserInventory(new GetUserInventoryRequest(), result =>
        {
            RemoveDuplicates(result.Inventory);
        },
        error =>
        {
            Debug.LogError(error.GenerateErrorReport());
        });
    }

    private void RemoveDuplicates(List<ItemInstance> inventory)
    {
        Dictionary<string, int> itemCounts = new Dictionary<string, int>();

        foreach (var item in inventory)
        {
            if (itemCounts.ContainsKey(item.ItemId))
            {
                RemoveItem(item);
            }
            else
            {
                itemCounts.Add(item.ItemId, 1);
            }
        }
    }

    private void RemoveItem(ItemInstance item)
    {
        var request = new ExecuteCloudScriptRequest()
        {
            FunctionName = "removeInventoryItem",
            FunctionParameter = new { itemInstanceId = item.ItemInstanceId, id = PlayFabSettings.staticPlayer.PlayFabId },
            GeneratePlayStreamEvent = true
        };

        PlayFabClientAPI.ExecuteCloudScript(request, result =>
        {

        },
        error =>
        {
            Debug.LogError(error.GenerateErrorReport());
        });
    }
}