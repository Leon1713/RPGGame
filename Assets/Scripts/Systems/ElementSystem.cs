using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Controls element related tags which then a listener will affect
/// </summary>
public class ElementSystem : MonoBehaviour
{
    TagSystem tags;
    public string currentSelectedElement = GameplayTags.Element.none;
    [Tooltip("Elements already unlocked when the level starts (e.g. element.fire carried over from Level 1)")]
    public List<string> startingElements = new List<string>();
    [Tooltip("Press to cycle through unlocked elements")]
    public KeyCode cycleElementKey = KeyCode.Q;
    [Tooltip("1 = none, 2 = fire, 3 = frost, 4 = thunder (only if unlocked)")]
    public bool numberKeysSelectElement = true;

    List<string> unlockedElements = new List<string>();
    public IReadOnlyList<string> UnlockedElements => unlockedElements;

    private string syncedElementTag;

    public event Action<string> onElementChanged;
    public event Action<string> onElementLearned;

    private void Awake()
    {
        tags = GetComponent<TagSystem>();
    }

    private void Start()
    {
        foreach (string e in startingElements)
            if (!string.IsNullOrEmpty(e) && !unlockedElements.Contains(e)) unlockedElements.Add(e);
        if (!unlockedElements.Contains(currentSelectedElement)) unlockedElements.Add(currentSelectedElement);

        SyncElementTags();
        onElementChanged?.Invoke(currentSelectedElement);
    }

    public bool isUnlocked(string element) => unlockedElements.Contains(element);

    public void switchElement(string element)
    {
        if (!isUnlocked(element)) return;
        if (element != currentSelectedElement)
        {
            if (tags != null && !string.IsNullOrEmpty(currentSelectedElement))
            {
                tags.remove(currentSelectedElement);
            }
            currentSelectedElement = element;
        }
        SyncElementTags();
        onElementChanged?.Invoke(currentSelectedElement);
    }

    public void learnElement(string ElementTag)
    {
        if (string.IsNullOrEmpty(ElementTag) || isUnlocked(ElementTag)) return;
        unlockedElements.Add(ElementTag);
        onElementLearned?.Invoke(ElementTag);
    }

    public void cycleElement()
    {
        if (unlockedElements.Count <= 1) return;
        int index = unlockedElements.IndexOf(currentSelectedElement);
        switchElement(unlockedElements[(index + 1) % unlockedElements.Count]);
    }

    private void SyncElementTags()
    {
        if (tags == null) return;

        if (!string.IsNullOrEmpty(syncedElementTag) && syncedElementTag != currentSelectedElement)
        {
            tags.remove(syncedElementTag);
        }

        for (int i = 0; i < unlockedElements.Count; ++i)
        {
            string elem = unlockedElements[i];
            if (!string.IsNullOrEmpty(elem) && elem != currentSelectedElement && tags.has(elem))
            {
                tags.remove(elem);
            }
        }

        if (!string.IsNullOrEmpty(currentSelectedElement) && !tags.has(currentSelectedElement))
        {
            tags.add(currentSelectedElement);
        }

        syncedElementTag = currentSelectedElement;
    }

    private void Update()
    {
        if (tags.has(GameplayTags.State.dead))
            return;

        if (syncedElementTag != currentSelectedElement || (tags != null && !string.IsNullOrEmpty(currentSelectedElement) && !tags.has(currentSelectedElement)))
        {
            SyncElementTags();
        }

        // NOTE: the old debug key (E -> thunder) was removed because E also switches camera in InputBroker.
        if (Input.GetKeyDown(cycleElementKey)) cycleElement();

        if (numberKeysSelectElement)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) switchElement(GameplayTags.Element.none);
            if (Input.GetKeyDown(KeyCode.Alpha2)) switchElement(GameplayTags.Element.fire);
            if (Input.GetKeyDown(KeyCode.Alpha3)) switchElement(GameplayTags.Element.frost);
            if (Input.GetKeyDown(KeyCode.Alpha4)) switchElement(GameplayTags.Element.thunder);
        }
    }
}
