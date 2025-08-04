using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class Quest 
{
    [Header("Quest Information")]
    [Space]
    [Tooltip("The name of the quest. Ensure it is unique to avoid conflicts.")]
    public string questName;
    [Tooltip("A detailed description of the quest's objective.")]
    [TextArea(3, 10)]
    public string objectiveDescription;
    [HideInInspector]
    public bool isCompleted;
    [HideInInspector]
    public int progress;
    [Tooltip("Required progress to complete the quest.")]
    [Space]
    public int requiredProgress;
    [Space]
    [Tooltip("Triggered when player completes the quest.")]
    public UnityEvent onQuestCompleted;
    [Tooltip("Triggered when the quest's required progress is updated to a higher value after being completed, revoking its completion and requiring further progress.")]
    public UnityEvent onQuestRevoked;
}

[Serializable]
public class QuestBlock
{
    [HideInInspector]
    public string elementName;
    [Tooltip("Text component displaying the quest's name.")]
    public TMP_Text questNameText;
    [Tooltip("Text component displaying the quest's objective description.")]
    public TMP_Text questObjectiveDescriptionText;
    [Tooltip("Text component displaying the quest's progress in the format 'current/required'.")]
    public TMP_Text questProgressText;
}

[Serializable]
public class QuestContainer
{
    public List<Quest> quests = new List<Quest>();
}

public class QuestSystem : MonoBehaviour
{
    [Header("Script made by Lix ♥")]
    [Space]
    [Header("If you want to change quest's progress, call void: \nUpdateQuestProgress(string questName, int updateAmount).")]
    [Space]
    [Header("---Quest Setup---")]
    [Space]
    [Header("Ensure each quest has a unique name to prevent system conflicts!")]
    [Tooltip("Container holding all available quests.")]
    public QuestContainer questContainer; // all quests
    [Space]
    private QuestContainer currentQuests; // selected quests
    [Tooltip("Number of days before quests reset.")]
    [Header("---Settings---")]
    [Space]
    public int daysUntilQuestReset = 7;
    [Space]
    [Tooltip("Maximum number of quests visible at a time.")]
    public int maxVisibleQuests = 6;
    [Space]
    [Tooltip("If true, completed quests will be removed from the current quest list. Not the Quest Container! Quest Container is a library of ALL quests!\n" +
        "Warning that you CANNOT REVOKE a quest THAT WAS REMOVED!")]
    public bool removeCompletedQuest;
    [Space]
    [Header("---Visuals---")]
    [Space]
    [Tooltip("List of GameObjects used to display quests.")]
    public List<QuestBlock> questBlocks = new List<QuestBlock>();


    private void Start()
    {
        if (FindObjectsByType<QuestSystem>(FindObjectsSortMode.None).Length > 1)
        {
            Debug.LogError("Multiple QuestSystem instances detected! Please ensure only one instance is active in the scene.");
            return;
        }

        ResetQuests();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        foreach (QuestBlock block in questBlocks)
        {
            block.elementName = $"Block {questBlocks.IndexOf(block) + 1}";
        }
    }
#endif

    public void UpdateQuestProgress(string questName, int updateAmount)
    {
        foreach (Quest quest in currentQuests.quests)
        {
            if (quest.questName == questName)
            {
                quest.progress += updateAmount;
                if (quest.progress >= quest.requiredProgress)
                {
                    quest.isCompleted = true;
                    Debug.Log("Quest Completed: " + quest.questName);
                    quest.onQuestCompleted.Invoke();

                    if (removeCompletedQuest)
                        currentQuests.quests.Remove(quest);
                }
                else
                {
                    Debug.Log("Quest Progress: " + quest.progress + "/" + quest.requiredProgress);
                }
                break;
            }
        }

        UpdateQuestContainer(currentQuests);
    }

    private void ResetQuests()
    {
        if (maxVisibleQuests > questBlocks.Count)
        {
            Debug.LogError("The value of maxVisibleQuests exceeds the number of available Quest Blocks! Operation canceled.");
            return;
        }

        if ((DateTime.UtcNow.Date - DateTime.Parse(PlayerPrefs.GetString("lastQuestResetDate"))).TotalDays >= daysUntilQuestReset || string.IsNullOrEmpty(PlayerPrefs.GetString("currentQuests")))
        {
            PlayerPrefs.SetString("lastQuestResetDate", DateTime.UtcNow.Date.ToString());

            List<int> usedIndexes = new List<int>();

            for (int i = 0; i < maxVisibleQuests; i++)
            {
                if (i > questBlocks.Count - 1 || usedIndexes.Count == questContainer.quests.Count)
                    break;

                int a = UnityEngine.Random.Range(0, questContainer.quests.Count);

                while (usedIndexes.Contains(a))
                    a = UnityEngine.Random.Range(0, questContainer.quests.Count);

                questBlocks[i].questNameText.text = questContainer.quests[a]?.questName;
                questBlocks[i].questObjectiveDescriptionText.text = questContainer.quests[a]?.objectiveDescription;
                questBlocks[i].questProgressText.text = $"{questContainer.quests[a]?.progress}/{questContainer.quests[a]?.requiredProgress}";

                usedIndexes.Add(a);
            }

            QuestContainer selectedQuests = new QuestContainer();

            for (int i = 0; i < usedIndexes.Count; i++)
            {
                if (questContainer.quests[usedIndexes[i]] == null)
                    continue;

                selectedQuests.quests.Add(questContainer.quests[usedIndexes[i]]);
            }

            UpdateQuestContainer(selectedQuests);
        }

        LoadQuests();
    }

    private void LoadQuests()
    {
        currentQuests = JsonUtility.FromJson<QuestContainer>(PlayerPrefs.GetString("currentQuests"));

        SynchronizeQuestsData();
        UpdateShowing();
    }

    private void UpdateQuestContainer(object obj) => PlayerPrefs.SetString("currentQuests", JsonUtility.ToJson(obj));

    private void UpdateShowing()
    {
        for (int i = 0; i < maxVisibleQuests; i++)
        {
            if (i > questBlocks.Count - 1 || i > currentQuests.quests.Count - 1)
                break;

            questBlocks[i].questNameText.text = currentQuests.quests[i]?.questName;
            questBlocks[i].questObjectiveDescriptionText.text = currentQuests.quests[i]?.objectiveDescription;
            questBlocks[i].questProgressText.text = $"{currentQuests.quests[i]?.progress}/{currentQuests.quests[i]?.requiredProgress}";
        }
    }

    private void SynchronizeQuestsData()
    {
        foreach (Quest quest in currentQuests.quests)
        {
            foreach (Quest quest1 in questContainer.quests)
            {
                if (quest.questName == quest1.questName)
                {
                    quest.objectiveDescription = quest1.objectiveDescription;
                    quest.requiredProgress = quest1.requiredProgress;
                    quest.onQuestCompleted = quest1.onQuestCompleted;

                    if (quest.progress >= quest.requiredProgress)
                    {
                        quest.isCompleted = true;
                        Debug.Log("Quest Completed: " + quest.questName);
                        quest.onQuestCompleted.Invoke();

                        if (removeCompletedQuest)
                            currentQuests.quests.Remove(quest);
                    }
                    else
                    {
                        Debug.Log("Quest Progress: " + quest.progress + "/" + quest.requiredProgress);
                    }

                    if (quest.progress < quest.requiredProgress && quest.isCompleted)
                    {
                        quest.isCompleted = false;
                        quest.onQuestRevoked.Invoke();
                    }

                    break;
                }
            }
        }

        UpdateQuestContainer(currentQuests);
    }
}