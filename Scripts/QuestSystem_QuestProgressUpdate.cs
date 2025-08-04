using Photon.Pun;
using UnityEngine;

public class QuestSystem_QuestProgressUpdate : MonoBehaviour
{
    [Header("Script made by Lix ♥")]
    [Space]
    [Header("This script is an ADDON to QuestSystem script")]
    [Space]
    public string questName;
    public int progressUpdateAmount;
    [Space]
    public QuestProgressUpdateType questProgressUpdateType;
    [Space]
    public bool useTag;
    public string tag;

    QuestSystem questSystem;

    private void Start()
    {
        questSystem = FindFirstObjectByType<QuestSystem>();
    }

    private void OnTriggerEnter(Collider other)
    {
        HandleTriggerEvent(other, QuestProgressUpdateType.TriggerEnter);
    }

    private void OnTriggerExit(Collider other)
    {
        HandleTriggerEvent(other, QuestProgressUpdateType.TriggerExit);
    }

    private void OnTriggerStay(Collider other)
    {
        HandleTriggerEvent(other, QuestProgressUpdateType.TriggerStay);
    }

    private void HandleTriggerEvent(Collider other, QuestProgressUpdateType eventType)
    {
        if (questProgressUpdateType == eventType && (!useTag || (useTag && other.CompareTag(tag))))
        {
            questSystem.UpdateQuestProgress(questName, progressUpdateAmount);
        }
    }
}

public enum QuestProgressUpdateType
{
    TriggerEnter,
    TriggerExit,
    TriggerStay
}
