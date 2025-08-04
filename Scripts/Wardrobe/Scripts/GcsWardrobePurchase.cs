using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
#if UNITY_EDITOR
using UnityEditor;
#endif
namespace GlitchedCatStudios.ShopSystem
{
    public class GcsWardrobePurchase : MonoBehaviour
    {
        [Header("This package was made by Glitched Cat Studios!\nPlease give credits!   Edited by WTX_Gigo")]
        [Space]
        [HideInInspector] public TextMeshPro statusText;
        [HideInInspector] public TextMeshPro itemIdText;
        [HideInInspector] public TextMeshPro priceText;
        [Space]
        [SerializeField] internal GcsShopSystemSlot itemId = new GcsShopSystemSlot();
        [Space(20)]
        public string handTag = "HandTag";

        [Header("Bundle Support")]
        [Tooltip("Leave empty if this is a regular item, not a bundle")]
        public string bundleId = "";
        [Tooltip("Check this if this object represents a bundle purchase")]
        public bool isBundle = false;

        [Header("Child Object Names")]
        [Tooltip("Name of the child GameObject containing the price TextMeshPro")]
        public string priceChildName = "Price";
        [Tooltip("Name of the child GameObject containing the item name TextMeshPro")]
        public string nameChildName = "Name";
        [Tooltip("Name of the child GameObject containing the item name TextMeshPro")]
        public string StatusTextChildrenName = "StatusText";

        private void Awake()
        {
            FindTextMeshProComponents();
        }

        private void FindTextMeshProComponents()
        {
            Transform priceChild = transform.Find(priceChildName);
            if (priceChild != null)
            {
                priceText = priceChild.GetComponent<TextMeshPro>();
                if (priceText == null)
                {
                }
            }

            Transform nameChild = transform.Find(nameChildName);
            if (nameChild != null)
            {
                itemIdText = nameChild.GetComponent<TextMeshPro>();
            }

            Transform satustext = transform.Find(StatusTextChildrenName);
            if (satustext != null)
            {
                statusText = satustext.GetComponent<TextMeshPro>();
            }
        }

        private void Start()
        {
            if (itemIdText == null || priceText == null)
            {
                FindTextMeshProComponents();
            }

            if (isBundle && !string.IsNullOrEmpty(bundleId))
            {
                itemId.name = bundleId;
                if (itemIdText != null) itemIdText.text = bundleId;
                if (priceText != null) priceText.text = itemId.price.ToString();
            }
            else if (!string.IsNullOrEmpty(itemId.name) && itemId.name != "Empty")
            {
                if (itemIdText != null) itemIdText.text = itemId.name;
                if (priceText != null) priceText.text = itemId.price.ToString();
            }
            else
            {
                if (itemIdText != null) itemIdText.text = "Empty Slot";
                if (priceText != null) priceText.text = "";
            }
        }

        public void OnTriggerEnter(Collider other)
        {
            if(other.CompareTag("HandTag"))
            {
                if (isBundle)
                {
                    if (string.IsNullOrEmpty(bundleId))
                    {
                        return;
                    }

                    itemId.name = bundleId;
                }

                if (string.IsNullOrEmpty(itemId.name) || itemId.name == "Empty")
                {
                    return;
                }

                if (CheckIfInCart(itemId))
                {
                    GcsShopSystemManager.instance.RemoveFromCart(itemId);
                }
                else
                {
                    GcsShopSystemManager.instance.AddToCart(itemId);
                }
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
            if (statusText != null)
            {
                string originalText = statusText.text;
                statusText.text = message;
                yield return new WaitForSeconds(duration);
                statusText.text = originalText;
            }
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
                renderer.material = CheckIfInCart(itemId) ?
                    GcsShopSystemManager.instance.selected :
                    GcsShopSystemManager.instance.unselected;

                if (statusText != null)
                {
                    statusText.text = CheckIfInCart(itemId) ? "REMOVE FROM CART" : "ADD TO CART";
                }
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
    [CustomEditor(typeof(GcsWardrobePurchase))]
    public class GcsWardrobePurchaseEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            GcsWardrobePurchase manager = (GcsWardrobePurchase)target;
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