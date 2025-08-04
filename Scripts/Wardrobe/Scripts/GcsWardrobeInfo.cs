using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

namespace GlitchedCatStudios.Wardrobe
{
    public class GcsWardrobeInfo : MonoBehaviour
    {
        public GcsWardrobeCosmeticType type;
        [Space(15)]
        public GcsHeadCosmetic headCosmetic;
        [Space]
        public GcsFaceCosmetic faceCosmetic;
        [Space]
        public GcsBodyCosmetic bodyCosmetic;
        [Space]
        public GcsHoldableCosmetic holdableCosmetic;

        public bool isPreview = false;

        [Header("Wardrobe Reference")]
        [SerializeField] private GcsWardrobeManager targetWardrobe;

        private List<GameObject> currentPreviewObjects = new List<GameObject>();

        private void Start()
        {
            if (targetWardrobe == null)
            {
                targetWardrobe = GetComponentInParent<GcsWardrobeManager>();
            }

            if (targetWardrobe == null && GcsWardrobeManager.instances.Count > 0)
            {
                targetWardrobe = GcsWardrobeManager.GetInstance();
            }

            if (isPreview)
            {
                ShowCurrentCosmetic();
            }
        }

        private void ShowCurrentCosmetic()
        {
            if (targetWardrobe == null)
            {
                return;
            }

            targetWardrobe.RefreshCosmeticData();
            var cosData = targetWardrobe.cosDataPublic;

            if (cosData == null)
            {
                return;
            }

            ClearPreviewObjects();
            headCosmetic = null;
            faceCosmetic = null;
            bodyCosmetic = null;
            holdableCosmetic = null;

            if (type == GcsWardrobeCosmeticType.Head)
            {
                if (cosData.ContainsKey("Head") && !string.IsNullOrEmpty(cosData["Head"]))
                {
                    var currentHead = targetWardrobe.headCosmetics.FirstOrDefault(x => x.name == cosData["Head"]);
                    if (currentHead != null)
                    {
                        var preview = Instantiate(currentHead.prefab, transform);
                        currentPreviewObjects.Add(preview);
                        headCosmetic = currentHead;
                    }
                }

                if (cosData.ContainsKey("Face") && !string.IsNullOrEmpty(cosData["Face"]))
                {
                    var currentFace = targetWardrobe.faceCosmetics.FirstOrDefault(x => x.name == cosData["Face"]);
                    if (currentFace != null)
                    {
                        var preview = Instantiate(currentFace.prefab, transform);
                        currentPreviewObjects.Add(preview);
                        faceCosmetic = currentFace;
                    }
                }

                if (cosData.ContainsKey("Body") && !string.IsNullOrEmpty(cosData["Body"]))
                {
                    var currentBody = targetWardrobe.bodyCosmetics.FirstOrDefault(x => x.name == cosData["Body"]);
                    if (currentBody != null)
                    {
                        var preview = Instantiate(currentBody.prefab, transform);
                        currentPreviewObjects.Add(preview);
                        bodyCosmetic = currentBody;
                    }
                }

                string leftHand = "";
                string rightHand = "";

                if (cosData.ContainsKey("LeftHand"))
                    leftHand = cosData["LeftHand"];
                if (cosData.ContainsKey("RightHand"))
                    rightHand = cosData["RightHand"];

                if (!string.IsNullOrEmpty(leftHand))
                {
                    var currentHoldable = targetWardrobe.holdableCosmetics.FirstOrDefault(x => x.name == leftHand);
                    if (currentHoldable != null)
                    {
                        var preview = Instantiate(currentHoldable.prefab, transform);
                        currentPreviewObjects.Add(preview);
                        holdableCosmetic = currentHoldable;
                    }
                }

                if (!string.IsNullOrEmpty(rightHand) && rightHand != leftHand)
                {
                    var currentHoldable = targetWardrobe.holdableCosmetics.FirstOrDefault(x => x.name == rightHand);
                    if (currentHoldable != null)
                    {
                        var preview = Instantiate(currentHoldable.prefab, transform);
                        currentPreviewObjects.Add(preview);
                    }
                }
            }
            else if (type == GcsWardrobeCosmeticType.Face)
            {
                if (cosData.ContainsKey("Face") && !string.IsNullOrEmpty(cosData["Face"]))
                {
                    var currentFace = targetWardrobe.faceCosmetics.FirstOrDefault(x => x.name == cosData["Face"]);
                    if (currentFace != null)
                    {
                        var preview = Instantiate(currentFace.prefab, transform);
                        currentPreviewObjects.Add(preview);
                        faceCosmetic = currentFace;
                    }
                }
            }
            else if (type == GcsWardrobeCosmeticType.Body)
            {
                if (cosData.ContainsKey("Body") && !string.IsNullOrEmpty(cosData["Body"]))
                {
                    var currentBody = targetWardrobe.bodyCosmetics.FirstOrDefault(x => x.name == cosData["Body"]);
                    if (currentBody != null)
                    {
                        var preview = Instantiate(currentBody.prefab, transform);
                        currentPreviewObjects.Add(preview);
                        bodyCosmetic = currentBody;
                    }
                }
            }
            else if (type == GcsWardrobeCosmeticType.Holdable)
            {
                string leftHand = "";
                string rightHand = "";

                if (cosData.ContainsKey("LeftHand"))
                    leftHand = cosData["LeftHand"];
                if (cosData.ContainsKey("RightHand"))
                    rightHand = cosData["RightHand"];

                if (!string.IsNullOrEmpty(leftHand))
                {
                    var currentHoldable = targetWardrobe.holdableCosmetics.FirstOrDefault(x => x.name == leftHand);
                    if (currentHoldable != null)
                    {
                        var preview = Instantiate(currentHoldable.prefab, transform);
                        currentPreviewObjects.Add(preview);
                        holdableCosmetic = currentHoldable;
                    }
                }
                else if (!string.IsNullOrEmpty(rightHand))
                {
                    var currentHoldable = targetWardrobe.holdableCosmetics.FirstOrDefault(x => x.name == rightHand);
                    if (currentHoldable != null)
                    {
                        var preview = Instantiate(currentHoldable.prefab, transform);
                        currentPreviewObjects.Add(preview);
                        holdableCosmetic = currentHoldable;
                    }
                }
            }
        }

        private void ClearPreviewObjects()
        {
            // Destroy tracked preview objects
            foreach (var obj in currentPreviewObjects)
            {
                if (obj != null)
                {
#if UNITY_EDITOR
                    if (Application.isPlaying)
                        Destroy(obj);
                    else
                        DestroyImmediate(obj);
#else
                    Destroy(obj);
#endif
                }
            }
            currentPreviewObjects.Clear();
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
#if UNITY_EDITOR
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
#else
                Destroy(child);
#endif
            }
        }

        public void RefreshPreview()
        {
            if (isPreview)
            {
                ShowCurrentCosmetic();
            }
        }

        public void SetTargetWardrobe(GcsWardrobeManager wardrobe)
        {
            targetWardrobe = wardrobe;
        }

        private void OnDestroy()
        {
            ClearPreviewObjects();
        }
    }

    public enum GcsWardrobeCosmeticType
    {
        Head,
        Face,
        Body,
        Holdable
    }
}