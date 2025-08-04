using UnityEngine;
using TMPro;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class CosmeticChanger : MonoBehaviour
{
    [Header("Color Settings")]
    public Color defaultColor = Color.white;
    public Color equippedColor = Color.red;

    public int slotIndex;
    public List<string> SupportedTypes = new();
    private MeshRenderer rend;
    private TextMeshPro label;
    private Material runtimeMaterial;
    private Color originalColor;
    private bool isEquippedOnPlayer = false;
    public string CosmeticType;
    public string CosmeticName;

    public bool IsEquippedOnPlayer => isEquippedOnPlayer;

    private static Dictionary<string, List<CosmeticChanger>> cosmeticsByType = new();

    private void Awake()
    {
        rend = GetComponent<MeshRenderer>();
        label = GetComponentInChildren<TextMeshPro>(true);

        if (rend)
        {
            runtimeMaterial = Instantiate(rend.sharedMaterial);
            rend.material = runtimeMaterial;
            originalColor = runtimeMaterial.color;
            runtimeMaterial.color = defaultColor;
        }
    }

    private void Start()
    {
        RegisterCosmetic();
    }

    private void OnDisable()
    {
        UnregisterCosmetic();
    }

    private void OnDestroy()
    {
        if (Application.isPlaying && runtimeMaterial != null)
        {
            Destroy(runtimeMaterial);
        }
    }

    public void ReequipTryOn()
    {
        if (!TryOnRoomTrigger.ActiveZone) return;

        if (!string.IsNullOrEmpty(CosmeticType) && !string.IsNullOrEmpty(CosmeticName))
        {
            UnequipOthersOfSameType();
            isEquippedOnPlayer = true;
            NetworkManager.Instance?.SetCosmetic(CosmeticType, CosmeticName);
            if (rend) runtimeMaterial.color = equippedColor;
            if (label) label.text = CosmeticName;
        }
    }

    private void RegisterCosmetic()
    {
        if (!string.IsNullOrEmpty(CosmeticType))
        {
            if (!cosmeticsByType.TryGetValue(CosmeticType, out var list))
            {
                list = new List<CosmeticChanger>();
                cosmeticsByType[CosmeticType] = list;
            }

            if (!list.Contains(this))
            {
                list.Add(this);
            }
        }
    }

    private void UnregisterCosmetic()
    {
        if (!string.IsNullOrEmpty(CosmeticType) &&
            cosmeticsByType.TryGetValue(CosmeticType, out var list))
        {
            list.Remove(this);

            if (list.Count == 0)
            {
                cosmeticsByType.Remove(CosmeticType);
            }
        }
    }

    private void UnequipOthersOfSameType()
    {
        if (string.IsNullOrEmpty(CosmeticType)) return;

        if (cosmeticsByType.TryGetValue(CosmeticType, out var list))
        {
            foreach (var other in list)
            {
                if (other != null && other != this && other.isEquippedOnPlayer)
                {
                    other.isEquippedOnPlayer = false;
                    if (other.rend != null)
                    {
                        other.runtimeMaterial.color = other.defaultColor;
                    }
                    if (other.label) other.label.text = "N/A";
                }
            }
        }
    }

    public void Apply(string type, string name, bool equipped, Color? cosmeticColor = null)
    {
        UnregisterCosmetic();

        CosmeticType = type;
        CosmeticName = name;

        RegisterCosmetic();

        if (equipped)
        {
            if (rend)
            {
                Color colorToUse = cosmeticColor ?? equippedColor;
                runtimeMaterial.color = colorToUse;
            }
            if (label) label.text = name;
        }
        else
        {
            if (rend) runtimeMaterial.color = defaultColor;
            if (label) label.text = "N/A";
        }
    }

    public void ClearSlot()
    {
        Apply("", "", false);
    }

    public bool IsEmpty()
    {
        return string.IsNullOrEmpty(CosmeticName);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("HandTag")) return;
        TestPress();
    }

    public void ForceUnequipVisuals()
    {
        isEquippedOnPlayer = false;
        if (rend) runtimeMaterial.color = defaultColor;
        if (label) label.text = CosmeticName;
    }

    private void Update()
    {
        if (!TryOnRoomTrigger.ActiveZone && isEquippedOnPlayer)
        {
            if (NetworkManager.Instance == null) return;

            if (NetworkManager.Instance.Cosmetics.TryGetValue(CosmeticType, out string regularCosmetic))
            {
                NetworkManager.Instance.SetCosmetic(CosmeticType, regularCosmetic);
                if (rend) runtimeMaterial.color = equippedColor;
                if (label) label.text = regularCosmetic;
            }
            else
            {
                NetworkManager.Instance.SetCosmetic(CosmeticType, "Empty");
                if (rend) runtimeMaterial.color = defaultColor;
                if (label) label.text = "N/A";
            }
            isEquippedOnPlayer = false;
        }
    }

    public void TestPress()
    {
        if (!TryOnRoomTrigger.ActiveZone) return;

        if (!string.IsNullOrEmpty(CosmeticName) && !string.IsNullOrEmpty(CosmeticType))
        {
            if (isEquippedOnPlayer)
            {
                NetworkManager.Instance?.SetCosmetic(CosmeticType, "Empty");
                isEquippedOnPlayer = false;
                if (rend) runtimeMaterial.color = defaultColor;
                if (label) label.text = "N/A";
            }
            else
            {
                UnequipOthersOfSameType();
                NetworkManager.Instance?.SetCosmetic(CosmeticType, CosmeticName);
                isEquippedOnPlayer = true;
                if (rend) runtimeMaterial.color = equippedColor;
                if (label) label.text = CosmeticName;
            }
        }
    }

#if UNITY_EDITOR
    [CustomEditor(typeof(CosmeticChanger))]
    public class CosmeticChangerEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            CosmeticChanger changer = (CosmeticChanger)target;
            if (GUILayout.Button("TestPress"))
            {
                changer.TestPress();
                EditorUtility.SetDirty(changer);
            }
        }
    }
#endif
}
