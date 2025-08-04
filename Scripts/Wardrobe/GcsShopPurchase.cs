using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
#if UNITY_EDITOR
using UnityEditor;
#endif
namespace GlitchedCatStudios.ShopSystem
{
    public class GcsShopPurchase : MonoBehaviour
    {
        [Header("This package was made by Glitched Cat Studios!\nPlease give credits!   Edited by WTX_Gigo")]
        [Space]
        public TextMeshPro statusText;
        public TextMeshPro itemIdText;
        public TextMeshPro priceText;
        [Space]
        [SerializeField] internal GcsShopSystemSlot itemInfo = new GcsShopSystemSlot();
        [Space(20)]
        public string handTag = "HandTag";

        [Header("Bundle Support")]
        [Tooltip("Leave empty if this is a regular item, not a bundle")]
        public string bundleId = "";
        [Tooltip("Check this if this object represents a bundle purchase")]
        public bool isBundle = false;

        private void Start()
        {
            if (isBundle && !string.IsNullOrEmpty(bundleId))
            {
                itemInfo.name = bundleId;
                itemIdText.text = bundleId;
                priceText.text = itemInfo.price.ToString();
            }
            else if (!string.IsNullOrEmpty(itemInfo.name) && itemInfo.name != "Empty")
            {
                itemIdText.text = itemInfo.name;
                priceText.text = itemInfo.price.ToString();
            }
            else
            {
                itemIdText.text = "Empty Slot";
                priceText.text = "";
            }
        }

        internal void OnTriggerEnter(Collider other)
        {
            if (isBundle)
            {
                if (string.IsNullOrEmpty(bundleId))
                {
                    return;
                }

                itemInfo.name = bundleId;
            }

            if (string.IsNullOrEmpty(itemInfo.name) || itemInfo.name == "Empty")
            {
                return;
            }

            if (CheckIfInCart(itemInfo))
            {
                GcsShopSystemManager.instance.RemoveFromCart(itemInfo);
            }
            else
            {
                GcsShopSystemManager.instance.AddToCart(itemInfo);
            }
        }

        private void HandlePurchaseCallback(PurchaseItemCallback result)
        {
            switch (result)
            {
                case PurchaseItemCallback.Success:
                    StartCoroutine(ShowTemporaryMessage("Purchase Successful!", 2f));
                    break;
                case PurchaseItemCallback.InsufficientFunds:
                    StartCoroutine(ShowTemporaryMessage("Not Enough Currency!", 2f));
                    break;
                case PurchaseItemCallback.AlreadyOwn:
                    StartCoroutine(ShowTemporaryMessage("Already Owned!", 2f));
                    break;
                case PurchaseItemCallback.Other:
                    StartCoroutine(ShowTemporaryMessage("Purchase Failed!", 2f));
                    break;
            }
        }

        private IEnumerator ShowTemporaryMessage(string message, float duration)
        {
            string originalText = statusText.text;
            statusText.text = message;
            yield return new WaitForSeconds(duration);
            statusText.text = originalText;
        }

        private void OnEnable()
        {
            GcsShopSystemManager.GcsShopRefreshButton += CheckButton;
        }

        private void OnDisable()
        {
            GcsShopSystemManager.GcsShopRefreshButton -= CheckButton;
        }

        private void CheckButton()
        {
            Renderer renderer = GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material = CheckIfInCart(itemInfo) ?
                    GcsShopSystemManager.instance.selected :
                    GcsShopSystemManager.instance.unselected;

                statusText.text = CheckIfInCart(itemInfo) ? "REMOVE FROM CART" : "ADD TO CART";
            }
        }

        private bool CheckIfInCart(GcsShopSystemSlot item)
        {
            for (int i = 0; i < GcsShopSystemManager.instance.selectorButtons.Length; i++)
            {
                if (GcsShopSystemManager.instance.selectorButtons[i].GcsCurrentSlot == item)
                {
                    return true;
                }
            }
            return false;
        }
    }

#if UNITY_EDITOR
    [CustomEditor(typeof(GcsShopPurchase))]
    public class GcsShopPurchaseEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            GcsShopPurchase manager = (GcsShopPurchase)target;
            GUILayout.Space(15);
            if (GUILayout.Button("Test Button Press"))
            {
                GameObject Hand = GameObject.FindGameObjectWithTag(manager.handTag);
                Collider collider = Hand.GetComponent<Collider>();
                manager.OnTriggerEnter(collider);
            }
        }
    }
#endif
}