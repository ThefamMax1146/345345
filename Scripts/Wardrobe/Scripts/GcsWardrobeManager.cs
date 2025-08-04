using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using PlayFab.ClientModels;
using PlayFab;

using Oculus.Platform.Models;
using System;
using System.Runtime.Serialization;

#if PHOTONVR_004
using Photon.VR.Cosmetics;
#elif PHOTONVR_005
#endif

namespace GlitchedCatStudios.Wardrobe
{
    public class GcsWardrobeManager : MonoBehaviour
    {
        public static List<GcsWardrobeManager> instances = new List<GcsWardrobeManager>();
        public static GcsWardrobeManager GetInstance(int index = 0)
        {
            if (instances.Count > index && index >= 0)
                return instances[index];
            return instances.Count > 0 ? instances[0] : null;
        }

        [Header("This package was made by Glitched Cat Studios!")]
        [Header("Please give credits in your game if you use this!\nFor more info, check the readme file in the Assets/Glitched Cat Studios/Wardrobe folder.")]
        [Space]

        [Header("Wardrobe Identifier")]
        [SerializeField] public int wardrobeId = 0;

        [SerializeField] internal List<GcsHeadCosmetic> headCosmetics = new List<GcsHeadCosmetic>();
        [Space]
        [SerializeField] internal List<GcsFaceCosmetic> faceCosmetics = new List<GcsFaceCosmetic>();
        [Space]
        [SerializeField] internal List<GcsBodyCosmetic> bodyCosmetics = new List<GcsBodyCosmetic>();
        [Space]
        [SerializeField] internal List<GcsHoldableCosmetic> holdableCosmetics = new List<GcsHoldableCosmetic>();

        public GcsHeadCosmetic[] headCosmeticsArray => headCosmetics.ToArray();
        public GcsFaceCosmetic[] faceCosmeticsArray => faceCosmetics.ToArray();
        public GcsBodyCosmetic[] bodyCosmeticsArray => bodyCosmetics.ToArray();
        public GcsHoldableCosmetic[] holdableCosmeticsArray => holdableCosmetics.ToArray();
        [Space]

        [Header("Make a seperate catalog in the Economy Tab of PlayFab,\nAnd name it 'Cosmetics'.\nThat's where all your items will be kept!")]
        [Space]
        [SerializeField] internal string catalogName = "Cosmetics";

        [Header("The materials for the buttons")]
        [Space]
        [SerializeField] internal Material unselectedButton;
        [SerializeField] internal Material selectedButton;

        [Header("Slots")]
        [SerializeField] internal List<GcsWardrobeSlot> slots = new List<GcsWardrobeSlot>(3);

        public Transform slot1 => slots.Count > 0 ? slots[0].transform : null;
        public Transform slot2 => slots.Count > 1 ? slots[1].transform : null;
        public Transform slot3 => slots.Count > 2 ? slots[2].transform : null;

        internal GcsWardrobeSelectedTab selectedTab = 0;
        private int tabIndex = 1;

#if PHOTONVR_004
        internal PhotonVRCosmeticsData cosData = new PhotonVRCosmeticsData();
#elif PHOTONVR_005
        internal Dictionary<string, string> cosData = new Dictionary<string, string>();
#endif

        public Dictionary<string, string> cosDataPublic
        {
            get
            {
#if PHOTONVR_004
        var dict = new Dictionary<string, string>();
        if (cosData != null)
        {
            dict["Head"] = cosData.Head ?? "";
            dict["Face"] = cosData.Face ?? "";
            dict["Body"] = cosData.Body ?? "";
            dict["LeftHand"] = cosData.LeftHand ?? "";
            dict["RightHand"] = cosData.RightHand ?? "";
        }
        return dict;
#elif PHOTONVR_005
                return cosData ?? new Dictionary<string, string>();
#else
                return new Dictionary<string, string>();
#endif
            }
        }
        private List<GameObject> CosmeticsInSlots = new List<GameObject>();

        private float HeadAbsTabCount = 0;
        private float FaceAbsTabCount = 0;
        private float BodyAbsTabCount = 0;
        private float HoldAbsTabCount = 0;

        private List<GcsHeadCosmetic> OwnedHeadCosmetics = new List<GcsHeadCosmetic>();
        private List<GcsFaceCosmetic> OwnedFaceCosmetics = new List<GcsFaceCosmetic>();
        private List<GcsBodyCosmetic> OwnedBodyCosmetics = new List<GcsBodyCosmetic>();
        private List<GcsHoldableCosmetic> OwnedHoldableCosmetics = new List<GcsHoldableCosmetic>();

#if PHOTONVR_005
        private string Head = "Head";
        private string Face = "Face";
        private string Body = "Body";
        private string LeftHand = "LeftHand";
        private string RightHand = "RightHand";
#endif

        private void Awake()
        {
            if (!instances.Contains(this))
            {
                instances.Add(this);
            }

#if UNITY_EDITOR && !PHOTONVR_004 && !PHOTONVR_005
            throw new SymbolNotSetException("You have not set a scripting define symbol for GCS Wardrobe. Please make sure you set either PHOTONVR_004 or PHOTONVR_005 in Player Settings.");
#else
            StartCoroutine(Login());
#endif
        }

        private void OnDestroy()
        {
            if (instances.Contains(this))
            {
                instances.Remove(this);
            }
        }

        public void ReloadWardrobe()
        {
            OwnedHeadCosmetics.Clear();
            OwnedFaceCosmetics.Clear();
            OwnedBodyCosmetics.Clear();
            OwnedHoldableCosmetics.Clear();

            HeadAbsTabCount = 0;
            FaceAbsTabCount = 0;
            BodyAbsTabCount = 0;
            HoldAbsTabCount = 0;

            DestroySlotCosmetics();

            tabIndex = 1;

            StartCoroutine(Login());
        }

        private void DestroySlotCosmetics()
        {
            foreach (var cosmetic in CosmeticsInSlots)
            {
                if (cosmetic != null)
                    Destroy(cosmetic);
            }
            CosmeticsInSlots.Clear();
        }

        private IEnumerator Login()
        {
            yield return new WaitUntil(() => PlayFabClientAPI.IsClientLoggedIn());

            PlayFabClientAPI.GetUserInventory(new GetUserInventoryRequest(),
            (result) =>
            {
                HashSet<string> addedHeadCosmetics = new HashSet<string>();
                HashSet<string> addedFaceCosmetics = new HashSet<string>();
                HashSet<string> addedBodyCosmetics = new HashSet<string>();
                HashSet<string> addedHoldableCosmetics = new HashSet<string>();

                foreach (var item in result.Inventory)
                {
                    foreach (GcsHeadCosmetic list in headCosmetics)
                    {
                        if (item.ItemId == list.name && !addedHeadCosmetics.Contains(list.name))
                        {
                            OwnedHeadCosmetics.Add(list);
                            addedHeadCosmetics.Add(list.name);
                        }
                    }

                    foreach (GcsFaceCosmetic list in faceCosmetics)
                    {
                        if (item.ItemId == list.name && !addedFaceCosmetics.Contains(list.name))
                        {
                            OwnedFaceCosmetics.Add(list);
                            addedFaceCosmetics.Add(list.name);
                        }
                    }

                    foreach (GcsBodyCosmetic list in bodyCosmetics)
                    {
                        if (item.ItemId == list.name && !addedBodyCosmetics.Contains(list.name))
                        {
                            OwnedBodyCosmetics.Add(list);
                            addedBodyCosmetics.Add(list.name);
                        }
                    }

                    foreach (GcsHoldableCosmetic list in holdableCosmetics)
                    {
                        if (item.ItemId == list.name && !addedHoldableCosmetics.Contains(list.name))
                        {
                            OwnedHoldableCosmetics.Add(list);
                            addedHoldableCosmetics.Add(list.name);
                        }
                    }
                }

#if PHOTONVR_004
                if (!string.IsNullOrEmpty(PlayerPrefs.GetString("Cosmetics")))
                    cosData = JsonUtility.FromJson<PhotonVRCosmeticsData>(PlayerPrefs.GetString("Cosmetics"));
#elif PHOTONVR_005
                cosData = new Dictionary<string, string>();

                if (!string.IsNullOrEmpty(PlayerPrefs.GetString("Cosmetics")))
                {
                    var loadedData = VRNetworkValueSaver.GetDictionary("Cosmetics");
                    if (loadedData != null)
                    {
                        cosData = loadedData;
                        foreach (var kvp in cosData)
                        {
                        }
                    }
                    else
                    {
                    }
                }
                else
                {
                }

                foreach (string key in new[] { Head, Face, Body, LeftHand, RightHand })
                {
                    if (!cosData.ContainsKey(key))
                        cosData[key] = string.Empty;
                }

                SaveCosmeticData();
#endif

                CalculateTabCounts();
                HandleWardrobeSwitching(0);
            },
            (error) =>
            {
                Debug.LogError(error.GenerateErrorReport());
            });
        }

        private void CalculateTabCounts()
        {
            float HeadCosCount = OwnedHeadCosmetics.Count;
            float HeadTabCount = HeadCosCount / slots.Count;
            HeadAbsTabCount = Mathf.Max(1f, Mathf.Ceil(HeadTabCount));

            float FaceCosCount = OwnedFaceCosmetics.Count;
            float FaceTabCount = FaceCosCount / slots.Count;
            FaceAbsTabCount = Mathf.Max(1f, Mathf.Ceil(FaceTabCount));

            float BodyCosCount = OwnedBodyCosmetics.Count;
            float BodyTabCount = BodyCosCount / slots.Count;
            BodyAbsTabCount = Mathf.Max(1f, Mathf.Ceil(BodyTabCount));

            float HoldCosCount = OwnedHoldableCosmetics.Count;
            float HoldTabCount = HoldCosCount / slots.Count;
            HoldAbsTabCount = Mathf.Max(1f, Mathf.Ceil(HoldTabCount));
        }

        internal void HandleTabSwitching(GcsWardrobeTabSwitchType switchType, GcsWardrobeSelectedTab tab)
        {
            GcsWardrobeInfo[] allInfos = FindObjectsByType<GcsWardrobeInfo>(FindObjectsSortMode.None);
            List<GcsWardrobeInfo> myInfos = new List<GcsWardrobeInfo>();

            foreach (var info in allInfos)
            {
                if (IsMyChild(info.transform))
                {
                    myInfos.Add(info);
                }
            }

            foreach (var info1 in myInfos)
            {
                info1.type = GcsWardrobeCosmeticType.Head;
                info1.headCosmetic = null;
                info1.faceCosmetic = null;
                info1.bodyCosmetic = null;
                info1.holdableCosmetic = null;
            }

            ResetButtonMaterials();
            DestroySlotCosmetics();

            List<GameObject> currentCosmetics = new List<GameObject>();
            int cosmeticCount = 0;
            float absTabCount = 0;

            switch (tab)
            {
                case GcsWardrobeSelectedTab.Head:
                    currentCosmetics = OwnedHeadCosmetics.ConvertAll(cosmetic => cosmetic.prefab);
                    cosmeticCount = OwnedHeadCosmetics.Count;
                    absTabCount = HeadAbsTabCount;
                    break;

                case GcsWardrobeSelectedTab.Face:
                    currentCosmetics = OwnedFaceCosmetics.ConvertAll(cosmetic => cosmetic.prefab);
                    cosmeticCount = OwnedFaceCosmetics.Count;
                    absTabCount = FaceAbsTabCount;
                    break;

                case GcsWardrobeSelectedTab.Body:
                    currentCosmetics = OwnedBodyCosmetics.ConvertAll(cosmetic => cosmetic.prefab);
                    cosmeticCount = OwnedBodyCosmetics.Count;
                    absTabCount = BodyAbsTabCount;
                    break;

                case GcsWardrobeSelectedTab.Holdable:
                    currentCosmetics = OwnedHoldableCosmetics.ConvertAll(cosmetic => cosmetic.prefab);
                    cosmeticCount = OwnedHoldableCosmetics.Count;
                    absTabCount = HoldAbsTabCount;
                    break;
            }

            switch (switchType)
            {
                case GcsWardrobeTabSwitchType.LeftArrow:
                    if (tabIndex > 1)
                        tabIndex -= 1;
                    break;

                case GcsWardrobeTabSwitchType.RightArrow:
                    if (tabIndex < absTabCount)
                        tabIndex += 1;
                    break;

                case GcsWardrobeTabSwitchType.AnotherTab:
                    tabIndex = 1;
                    break;
            }

            for (int i = 0; i < slots.Count; i++)
            {
                int cosmeticIndex = ((tabIndex - 1) * slots.Count) + i;

                if (cosmeticIndex >= 0 && cosmeticIndex < currentCosmetics.Count)
                {
                    GameObject cos = Instantiate(currentCosmetics[cosmeticIndex], slots[i].transform);
                    CosmeticsInSlots.Add(cos);
                }
                else
                {
                    CosmeticsInSlots.Add(null);
                }
            }

            for (int i = 0; i < Mathf.Min(slots.Count, CosmeticsInSlots.Count); i++)
            {
                if (CosmeticsInSlots[i] == null) continue;

                int cosmeticIndex = ((tabIndex - 1) * slots.Count) + i;

                var wardrobeInfo = CosmeticsInSlots[i].GetComponentInParent<GcsWardrobeInfo>();
                if (wardrobeInfo == null)
                {
                    continue;
                }

                switch (tab)
                {
                    case GcsWardrobeSelectedTab.Head:
                        if (cosmeticIndex < OwnedHeadCosmetics.Count)
                        {
                            wardrobeInfo.type = GcsWardrobeCosmeticType.Head;
                            wardrobeInfo.headCosmetic = OwnedHeadCosmetics[cosmeticIndex];
                        }
                        break;

                    case GcsWardrobeSelectedTab.Face:
                        if (cosmeticIndex < OwnedFaceCosmetics.Count)
                        {
                            wardrobeInfo.type = GcsWardrobeCosmeticType.Face;
                            wardrobeInfo.faceCosmetic = OwnedFaceCosmetics[cosmeticIndex];
                        }
                        break;

                    case GcsWardrobeSelectedTab.Body:
                        if (cosmeticIndex < OwnedBodyCosmetics.Count)
                        {
                            wardrobeInfo.type = GcsWardrobeCosmeticType.Body;
                            wardrobeInfo.bodyCosmetic = OwnedBodyCosmetics[cosmeticIndex];
                        }
                        break;

                    case GcsWardrobeSelectedTab.Holdable:
                        if (cosmeticIndex < OwnedHoldableCosmetics.Count)
                        {
                            wardrobeInfo.type = GcsWardrobeCosmeticType.Holdable;
                            wardrobeInfo.holdableCosmetic = OwnedHoldableCosmetics[cosmeticIndex];
                        }
                        break;
                }
            }

            UpdateButtonColor();
        }

        private bool IsMyChild(Transform child)
        {
            Transform current = child;
            while (current != null)
            {
                if (current == this.transform)
                    return true;
                current = current.parent;
            }
            return false;
        }

        internal void HandleWardrobeSwitching(int tab)
        {
            switch (tab)
            {
                case 0:
                    HandleTabSwitching(GcsWardrobeTabSwitchType.AnotherTab, GcsWardrobeSelectedTab.Head);
                    selectedTab = GcsWardrobeSelectedTab.Head;
                    UpdateButtonColor();
                    break;

                case 1:
                    HandleTabSwitching(GcsWardrobeTabSwitchType.AnotherTab, GcsWardrobeSelectedTab.Face);
                    selectedTab = GcsWardrobeSelectedTab.Face;
                    UpdateButtonColor();
                    break;

                case 2:
                    HandleTabSwitching(GcsWardrobeTabSwitchType.AnotherTab, GcsWardrobeSelectedTab.Holdable);
                    selectedTab = GcsWardrobeSelectedTab.Holdable;
                    UpdateButtonColor();
                    break;

                case 3:
                    HandleTabSwitching(GcsWardrobeTabSwitchType.AnotherTab, GcsWardrobeSelectedTab.Body);
                    selectedTab = GcsWardrobeSelectedTab.Body;
                    UpdateButtonColor();
                    break;
            }
        }

        internal void ToggleHeadCosmetic(GcsHeadCosmetic cosmetic)
        {
            if (cosmetic == null) return;

#if PHOTONVR_005
            RefreshCosmeticDataInternal();
#endif

#if PHOTONVR_004
            if (cosData.Head == cosmetic.name)
            {
                PhotonVRManager.SetCosmetic(CosmeticType.Head, string.Empty);
                cosData.Head = string.Empty;
            }
            else
            {
                PhotonVRManager.SetCosmetic(CosmeticType.Head, cosmetic.name);
                cosData.Head = cosmetic.name;
            }
#elif PHOTONVR_005
            if (cosData[Head] == cosmetic.name)
            {
                NetworkManager.Instance.SetCosmetic(Head, string.Empty);
                cosData[Head] = string.Empty;
            }
            else
            {
                NetworkManager.Instance.SetCosmetic(Head, cosmetic.name);
                cosData[Head] = cosmetic.name;
            }

            SaveCosmeticData();
#endif
            UpdateButtonColor();
            UpdateAllWardrobes();
        }

        internal void ToggleFaceCosmetic(GcsFaceCosmetic cosmetic)
        {
            if (cosmetic == null) return;

#if PHOTONVR_005
            RefreshCosmeticDataInternal();
#endif

#if PHOTONVR_004
            if (cosData.Face == cosmetic.name)
            {
                PhotonVRManager.SetCosmetic(CosmeticType.Face, string.Empty);
                cosData.Face = string.Empty;
            }
            else
            {
                PhotonVRManager.SetCosmetic(CosmeticType.Face, cosmetic.name);
                cosData.Face = cosmetic.name;
            }
#elif PHOTONVR_005
            if (cosData[Face] == cosmetic.name)
            {
                NetworkManager.Instance.SetCosmetic(Face, string.Empty);
                cosData[Face] = string.Empty;
            }
            else
            {
                NetworkManager.Instance.SetCosmetic(Face, cosmetic.name);
                cosData[Face] = cosmetic.name;
            }

            SaveCosmeticData();
#endif

            UpdateButtonColor();
            UpdateAllWardrobes();
        }

        internal void ToggleBodyCosmetic(GcsBodyCosmetic cosmetic)
        {
            if (cosmetic == null) return;

#if PHOTONVR_005
            RefreshCosmeticDataInternal();
#endif

#if PHOTONVR_004
            if (cosData.Body == cosmetic.name)
            {
                PhotonVRManager.SetCosmetic(CosmeticType.Body, string.Empty);
                cosData.Body = string.Empty;
            }
            else
            {
                PhotonVRManager.SetCosmetic(CosmeticType.Body, cosmetic.name);
                cosData.Body = cosmetic.name;
            }
#elif PHOTONVR_005
            if (cosData[Body] == cosmetic.name)
            {
                NetworkManager.Instance.SetCosmetic(Body, string.Empty);
                cosData[Body] = string.Empty;
            }
            else
            {
                NetworkManager.Instance.SetCosmetic(Body, cosmetic.name);
                cosData[Body] = cosmetic.name;
            }

            SaveCosmeticData();
#endif

            UpdateButtonColor();
            UpdateAllWardrobes();
        }

        internal void ToggleHoldableCosmetic(GcsHoldableCosmetic cosmetic)
        {
            if (cosmetic == null) return;

#if PHOTONVR_005
            RefreshCosmeticDataInternal();
#endif

#if PHOTONVR_004
            switch (cosmetic.holdableType)
            {
                case GcsWardrobeHoldableType.Left:
                    if (cosData.LeftHand == cosmetic.name)
                    {
                        PhotonVRManager.SetCosmetic(CosmeticType.LeftHand, string.Empty);
                        cosData.LeftHand = string.Empty;
                    }
                    else
                    {
                        PhotonVRManager.SetCosmetic(CosmeticType.LeftHand, cosmetic.name);
                        cosData.LeftHand = cosmetic.name;
                    }
                    break;

                case GcsWardrobeHoldableType.Right:
                    if (cosData.RightHand == cosmetic.name)
                    {
                        PhotonVRManager.SetCosmetic(CosmeticType.RightHand, string.Empty);
                        cosData.RightHand = string.Empty;
                    }
                    else
                    {
                        PhotonVRManager.SetCosmetic(CosmeticType.RightHand, cosmetic.name);
                        cosData.RightHand = cosmetic.name;
                    }
                    break;

                case GcsWardrobeHoldableType.Both:
                    if (cosData.LeftHand == cosmetic.name && cosData.RightHand == cosmetic.name)
                    {
                        PhotonVRManager.SetCosmetic(CosmeticType.LeftHand, string.Empty);
                        PhotonVRManager.SetCosmetic(CosmeticType.RightHand, string.Empty);
                        cosData.LeftHand = string.Empty;
                        cosData.RightHand = string.Empty;
                    }
                    else
                    {
                        PhotonVRManager.SetCosmetic(CosmeticType.LeftHand, cosmetic.name);
                        PhotonVRManager.SetCosmetic(CosmeticType.RightHand, cosmetic.name);
                        cosData.LeftHand = cosmetic.name;
                        cosData.RightHand = cosmetic.name;
                    }
                    break;
            }
#elif PHOTONVR_005
            switch (cosmetic.holdableType)
            {
                case GcsWardrobeHoldableType.Left:
                    if (cosData[LeftHand] == cosmetic.name)
                    {
                        NetworkManager.Instance.SetCosmetic(LeftHand, string.Empty);
                        cosData[LeftHand] = string.Empty;
                    }
                    else
                    {
                        NetworkManager.Instance.SetCosmetic(LeftHand, cosmetic.name);
                        cosData[LeftHand] = cosmetic.name;
                    }
                    break;

                case GcsWardrobeHoldableType.Right:
                    if (cosData[RightHand] == cosmetic.name)
                    {
                        NetworkManager.Instance.SetCosmetic(RightHand, string.Empty);
                        cosData[RightHand] = string.Empty;
                    }
                    else
                    {
                        NetworkManager.Instance.SetCosmetic(RightHand, cosmetic.name);
                        cosData[RightHand] = cosmetic.name;
                    }
                    break;

                case GcsWardrobeHoldableType.Both:
                    bool isCurrentlyEquipped = cosData[LeftHand] == cosmetic.name && cosData[RightHand] == cosmetic.name;

                    if (isCurrentlyEquipped)
                    {
                        NetworkManager.Instance.SetCosmetic(LeftHand, string.Empty);
                        NetworkManager.Instance.SetCosmetic(RightHand, string.Empty);
                        cosData[LeftHand] = string.Empty;
                        cosData[RightHand] = string.Empty;
                    }
                    else
                    {
                        NetworkManager.Instance.SetCosmetic(LeftHand, cosmetic.name);
                        NetworkManager.Instance.SetCosmetic(RightHand, cosmetic.name);
                        cosData[LeftHand] = cosmetic.name;
                        cosData[RightHand] = cosmetic.name;
                    }
                    break;
            }

            SaveCosmeticData();
#endif

            UpdateButtonColor();
            UpdateAllWardrobes();
        }

        private void UpdateAllWardrobes()
        {
            foreach (var wardrobe in instances)
            {
                if (wardrobe != this)
                {
                    wardrobe.UpdateButtonColor();
                }
            }
        }

#if PHOTONVR_005
        public void RefreshCosmeticData()
        {
            if (cosData == null)
                cosData = new Dictionary<string, string>();

            if (!string.IsNullOrEmpty(PlayerPrefs.GetString("Cosmetics")))
            {
                var freshData = VRNetworkValueSaver.GetDictionary("Cosmetics");
                if (freshData != null)
                {
                    cosData = freshData;
                }
            }

            foreach (string key in new[] { Head, Face, Body, LeftHand, RightHand })
            {
                if (!cosData.ContainsKey(key))
                    cosData[key] = string.Empty;
            }
        }

        private void SaveCosmeticData()
        {
            VRNetworkValueSaver.SaveDictionary("Cosmetics", cosData);
        }
#endif

        private void UpdateButtonColor()
        {
#if PHOTONVR_005
            RefreshCosmeticDataInternal();
#endif

            GcsWardrobeButtonManager[] allButtonManagers = FindObjectsByType<GcsWardrobeButtonManager>(FindObjectsSortMode.None);
            List<GcsWardrobeButtonManager> myButtonManagers = new List<GcsWardrobeButtonManager>();

            foreach (var buttonManager in allButtonManagers)
            {
                if (IsMyChild(buttonManager.transform))
                {
                    myButtonManagers.Add(buttonManager);
                }
            }

            foreach (var buttonManager in myButtonManagers)
            {
                buttonManager.UpdateButtonColor();
            }

            GcsWardrobeInfo[] allPreviewInfos = FindObjectsByType<GcsWardrobeInfo>(FindObjectsSortMode.None);
            foreach (var info in allPreviewInfos)
            {
                if (IsMyChild(info.transform))
                {
                    try
                    {
                        info.RefreshPreview();
                    }
                    catch
                    {
                    }
                }
            }
        }

        public void ResetButtonMaterials()
        {
            GcsWardrobeButtonManager[] allButtons = FindObjectsByType<GcsWardrobeButtonManager>(FindObjectsSortMode.None);
            foreach (var button in allButtons)
            {
                if (IsMyChild(button.transform))
                {
                    button.ResetMaterial();
                }
            }
        }

#if PHOTONVR_005
        private void RefreshCosmeticDataInternal()
        {
            if (cosData == null)
                cosData = new Dictionary<string, string>();

            if (!string.IsNullOrEmpty(PlayerPrefs.GetString("Cosmetics")))
            {
                var freshData = VRNetworkValueSaver.GetDictionary("Cosmetics");
                if (freshData != null)
                {
                    cosData = freshData;
                }
            }

            foreach (string key in new[] { Head, Face, Body, LeftHand, RightHand })
            {
                if (!cosData.ContainsKey(key))
                    cosData[key] = string.Empty;
            }
        }
#endif
    }

    [System.Serializable]
    public class GcsHeadCosmetic
    {
        [Header("Name of the Photon/PlayFab Cosmetic")]
        public string name = string.Empty;

        [Header("Just a prefab variant on the cosmetic\nMake sure you set the Position to 0, 0, 0!")]
        public GameObject prefab;
    }

    [System.Serializable]
    public class GcsFaceCosmetic
    {
        [Header("Name of the Photon/PlayFab Cosmetic")]
        public string name = string.Empty;

        [Header("Just a prefab variant on the cosmetic\nMake sure you set the Position to 0, 0, 0!")]
        public GameObject prefab;
    }

    [System.Serializable]
    public class GcsBodyCosmetic
    {
        [Header("Name of the Photon/PlayFab Cosmetic")]
        public string name = string.Empty;

        [Header("Just a prefab variant on the cosmetic\nMake sure you set the Position to 0, 0, 0!")]
        public GameObject prefab;
    }

    [System.Serializable]
    public class GcsHoldableCosmetic
    {
        [Header("Name of the Photon/PlayFab Cosmetic")]
        public string name = string.Empty;

        [Header("Just a prefab variant on the cosmetic\nMake sure you set the Position to 0, 0, 0!")]
        public GameObject prefab;

        [Header("What type of cosmetic it is.")]
        public GcsWardrobeHoldableType holdableType;
    }

    [System.Serializable]
    public class GcsWardrobeSlot
    {
        [Header("The transform of the slot")]
        public Transform transform;

        [Header("For storing internal data\nShould be on the slot object")]
        public GcsWardrobeInfo info;
    }

    public enum GcsWardrobeHoldableType : byte
    {
        Right = 0,
        Left = 1,
        Both = 3
    }

    public enum GcsWardrobeTabSwitchType
    {
        RightArrow,
        LeftArrow,
        AnotherTab
    }

    public enum GcsWardrobeSelectedTab
    {
        Head,
        Face,
        Body,
        Holdable
    }

    public class SymbolNotSetException : Exception
    {
        public SymbolNotSetException() : base() { }
        public SymbolNotSetException(string message) : base(message) { }
        public SymbolNotSetException(string message, Exception innerException) : base(message, innerException) { }
        protected SymbolNotSetException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }
}