using UnityEngine;
using TMPro;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class AddToCart : MonoBehaviour
{
    [Header("Cosmetic Settings")]
    public string CosName;
    public string CosType;

    [Header("Color Settings")]
    public Color RemoveColor = Color.red;
    public Color equippedColor = Color.green;

    private static List<AddToCart> equippedCarts = new();
    private static List<CosmeticChanger> slots;
    private TextMeshPro label;
    private MeshRenderer rend;
    private Material originalMaterial;
    private Color originalColor;
    private bool isEquipped = false;
    private int mySlot = -1;

    private void Awake()
    {
        rend = GetComponent<MeshRenderer>();

        if (rend)
        {
            originalMaterial = rend.material;
            originalColor = originalMaterial.color;
        }

        if (slots == null)
        {
            slots = new List<CosmeticChanger>(FindObjectsOfType<CosmeticChanger>());
            slots.Sort((a, b) => a.slotIndex.CompareTo(b.slotIndex));
        }

        if (label) label.text = "Try On";
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("HandTag")) return;
        TestPress();
    }

    private bool IsTypeAlreadyEquipped(string type)
    {
        foreach (var slot in slots)
        {
            if (slot.CosmeticType == type && !slot.IsEmpty())
                return true;
        }
        return false;
    }

    public void ForceReset()
    {
        if (!isEquipped) return;

        if (mySlot >= 0 && mySlot < slots.Count)
        {
            slots[mySlot].Apply("", "", false);
            slots[mySlot].ClearSlot();
        }

        isEquipped = false;
        mySlot = -1;

        if (label) label.text = "Try On";
        equippedCarts.Remove(this);
    }

    public void TestPress()
    {
        if (isEquipped) return;

        int targetSlot = GetAvailableSlot();
        if (targetSlot == -1) return;

        var changer = slots[targetSlot];
        changer.Apply(CosType, CosName, true, equippedColor);

        mySlot = targetSlot;
        isEquipped = true;

        if (label) label.text = "Remove";
        if (rend) rend.material.color = RemoveColor;
    }

    private int GetSlotWithCosType(string type)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].CosmeticType == type && !slots[i].IsEmpty())
                return i;
        }
        return -1;
    }

    private int GetAvailableSlot()
    {
        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            if (slot.IsEmpty() && slot.SupportedTypes.Contains(CosType))
                return i;
        }
        return -1;
    }

#if UNITY_EDITOR
    [CustomEditor(typeof(AddToCart))]
    public class AddToCartEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            AddToCart cart = (AddToCart)target;
            if (GUILayout.Button("TestPress"))
            {
                cart.TestPress();
                EditorUtility.SetDirty(cart);
            }
        }
    }
#endif
}