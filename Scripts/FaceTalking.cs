using UnityEngine;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Voice.Unity;

public class FaceTalking : MonoBehaviourPun, IPunObservable
{
    [Header("made by gopofybrian\ngimme credits >:/")]
    public Recorder VoiceRecorder;
    public SkinnedMeshRenderer FaceRenderer;
    public int FaceMaterialIndex = 0;
    public Material DefaultFaceMaterial;
    public List<Face> FaceMaterials = new List<Face>();
    [Space]
    public float Loudness = 0f;
    public float SmoothSpeed = 3f;
    [Space]
    public bool IsOffline = false;
    private int CurrentMaterialIndex = -1;
    private Material[] CachedMaterials;

    public void Start()
    {
        if (FaceRenderer != null)
        {
            CachedMaterials = FaceRenderer.materials;
            if (FaceMaterialIndex < 0 || FaceMaterialIndex >= CachedMaterials.Length)
            {
                FaceMaterialIndex = 0;
            }
            CachedMaterials[FaceMaterialIndex] = DefaultFaceMaterial;
            FaceRenderer.materials = CachedMaterials;
            CurrentMaterialIndex = -1;
        }
    }

    public void Update()
    {
        bool shouldProcess = IsOffline || (photonView != null && photonView.IsMine);

        if (shouldProcess && VoiceRecorder != null)
        {
            if (VoiceRecorder.IsCurrentlyTransmitting)
            {
                float Loudny = VoiceRecorder.LevelMeter.CurrentAvgAmp * 100f;
                Loudness = Mathf.Lerp(Loudness, Loudny, Time.deltaTime * SmoothSpeed);
            }
            else
            {
                Loudness = Mathf.Lerp(Loudness, 0f, Time.deltaTime * SmoothSpeed);
            }
        }

        UpdateFaceMaterial();
    }

    public void UpdateFaceMaterial()
    {
        if (FaceRenderer == null || CachedMaterials == null) return;

        int Matching = -1;
        float High = -1f;

        for (int i = 0; i < FaceMaterials.Count; i++)
        {
            if (Loudness >= FaceMaterials[i].VoiceThresholdNeeded && FaceMaterials[i].VoiceThresholdNeeded > High)
            {
                High = FaceMaterials[i].VoiceThresholdNeeded;
                Matching = i;
            }
        }

        if (Matching != CurrentMaterialIndex)
        {
            if (FaceMaterialIndex < CachedMaterials.Length)
            {
                Material NewMat = Matching != -1 ? FaceMaterials[Matching].FaceMaterial : DefaultFaceMaterial;
                if (CachedMaterials[FaceMaterialIndex] != NewMat)
                {
                    CachedMaterials[FaceMaterialIndex] = NewMat;
                    FaceRenderer.materials = CachedMaterials;
                }
            }
            CurrentMaterialIndex = Matching;
        }
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (IsOffline) return;

        if (stream.IsWriting)
        {
            stream.SendNext(Loudness);
        }
        else
        {
            Loudness = (float)stream.ReceiveNext();
        }
    }

    [System.Serializable]
    public class Face
    {
        public string Name;
        public float VoiceThresholdNeeded;
        public Material FaceMaterial;
    }
}
