using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Controls element related tags which then a listener will affect
/// </summary>
public class ElementSystem : MonoBehaviour
{
    TagSystem tags;
    public string currentSelectedElement = GameplayTags.Element.none;
    List<string> unlockedElements = new List<string>();

    private void Start()
    {
        tags = GetComponent<TagSystem>();
        tags.add(currentSelectedElement);
        unlockedElements.Add(currentSelectedElement);
    }
    public void switchElement(string element)
    {
        foreach (string e in unlockedElements)
        {
            if(e == element)
            {
                currentSelectedElement = element;
            }
        }
    }
    public void learnElement(string ElementTag)
    {
        foreach(string element in  unlockedElements)
        {
            if (ElementTag == element)
                return;
        }
        unlockedElements.Add(ElementTag);
    }

    private void Update()
    {
        for(int i = 0; i < unlockedElements.Count; ++i)
        {
            if(unlockedElements.TryGetAtIndex(i, out string result))
            {
                if(result != currentSelectedElement)
                {
                    tags.removeStack(result);
                }
            }
        }

        if(Input.GetKeyDown(KeyCode.E))
        {
            tags.remove(GameplayTags.Element.frost);
            tags.add(GameplayTags.Element.thunder);
        }
    }
}
