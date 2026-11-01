using Sherbert.Framework.Generic;
using System;
using System.Collections.Generic;
using UnityEngine;

public class TagSystem : MonoBehaviour
{
    [SerializeField]
    private SerializableDictionary<string, int> tagCounts = new SerializableDictionary<string, int>();

    public event Action<String> onTagAdded;
    public event Action<String> onTagRemoved;
    public event Action<String> onTagIncrement;

    public bool has(string tag)
    {
        if(tag == "") return false;

        return tagCounts.ContainsKey(tag);
    }

    public bool hasAny(List<string> tags)
    {
        foreach (var tag in tags)
        {
            if (tag == "") continue;

            if (has(tag))
            {
                return true;
            }
        }
        return false;
    }

    public bool hasAll(List<string> tags)
    {
        foreach (var tag in tags)
        {
            if (tag == "") continue;

            if (!has(tag))
            {
                return false;
            }
        }
        return true;
    }

    public void removeStack(string tag)
    {
        if(tagCounts.ContainsKey(tag))
        {
            tagCounts.Remove(tag);
            onTagRemoved?.Invoke(tag);
        }
    }
    public void add(string tag)
    {
        if (tag == "") return;

        if (tagCounts.ContainsKey(tag))
        {
            tagCounts[tag]++;
            onTagIncrement?.Invoke(tag);
        }
        else
        {
            tagCounts[tag] = 1;
            onTagAdded?.Invoke(tag);
        }
    }

    public void addAll(List<string> tags)
    {
        foreach (var tag in tags)
        {
            if (tag == "") continue;

           if(tagCounts.ContainsKey(tag))
            {
                tagCounts[tag]++;
                onTagIncrement?.Invoke(tag);
            }
            else
            {
                tagCounts[tag] = 1;
                onTagAdded?.Invoke(tag);
            }
        }
    }
    public int getCount(string tag)
    {
        if(tag == "") return 0;

        return tagCounts.ContainsKey(tag) ? tagCounts[tag] : 0;
    } 
    public void remove(string tag)
    {
        if (tagCounts.ContainsKey(tag))
        {
            tagCounts[tag]--;
            if (tagCounts[tag] <= 0)
            {
                tagCounts.Remove(tag);
                onTagRemoved?.Invoke(tag);
            }
        }
    }

    public void removeAll(List<string> tags)
    {
        foreach (var tag in tags)
        {
            if (tag == "") continue;

            if (tagCounts.ContainsKey(tag))
            {
                tagCounts[tag]--;
                if (tagCounts[tag] <= 0)
                {
                    tagCounts.Remove(tag);
                    onTagRemoved?.Invoke(tag);
                }
            }
        }
    }

}
