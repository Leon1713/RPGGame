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
        if (string.IsNullOrEmpty(tag)) return false;

        return tagCounts.ContainsKey(tag);
    }

    public bool hasAny(List<string> tags)
    {
        if (tags == null) return false;

        foreach (var tag in tags)
        {
            if (string.IsNullOrEmpty(tag)) continue;

            if (has(tag))
            {
                return true;
            }
        }
        return false;
    }

    public bool hasAll(List<string> tags)
    {
        if (tags == null) return true;

        foreach (var tag in tags)
        {
            if (string.IsNullOrEmpty(tag)) continue;

            if (!has(tag))
            {
                return false;
            }
        }
        return true;
    }

    public void removeStack(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return;

        if (tagCounts.ContainsKey(tag))
        {
            tagCounts.Remove(tag);
            onTagRemoved?.Invoke(tag);
        }
    }
    public void add(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return;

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
        if (tags == null) return;

        foreach (var tag in tags)
        {
            if (string.IsNullOrEmpty(tag)) continue;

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
    }
    public int getCount(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return 0;

        return tagCounts.ContainsKey(tag) ? tagCounts[tag] : 0;
    } 
    public void remove(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return;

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
        if (tags == null) return;

        foreach (var tag in tags)
        {
            if (string.IsNullOrEmpty(tag)) continue;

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

    /// <summary>
    /// Hierarchical tag check: returns true if an exact match exists OR any active child tag
    /// starts with "<paramref name="tagOrPrefix"/>." using ordinal comparison.
    /// Does not alter exact-match <see cref="has(string)"/> semantics.
    /// </summary>
    public bool hasHierarchical(string tagOrPrefix)
    {
        if (string.IsNullOrEmpty(tagOrPrefix)) return false;

        if (tagCounts.ContainsKey(tagOrPrefix)) return true;

        string prefixWithDot = tagOrPrefix.EndsWith(".", StringComparison.Ordinal)
            ? tagOrPrefix
            : tagOrPrefix + ".";

        foreach (var kvp in tagCounts)
        {
            if (kvp.Value > 0 && kvp.Key != null && kvp.Key.StartsWith(prefixWithDot, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Deterministically returns the lexicographically smallest (Ordinal) active tag matching the given hierarchy prefix,
    /// or <see cref="string.Empty"/> if no matching tag is active.
    /// </summary>
    public string getActiveTagWithPrefix(string prefix)
    {
        if (string.IsNullOrEmpty(prefix)) return string.Empty;

        string prefixWithDot = prefix.EndsWith(".", StringComparison.Ordinal)
            ? prefix
            : prefix + ".";

        string bestMatch = null;
        foreach (var kvp in tagCounts)
        {
            if (kvp.Value <= 0 || string.IsNullOrEmpty(kvp.Key)) continue;

            if (kvp.Key.StartsWith(prefixWithDot, StringComparison.Ordinal))
            {
                if (bestMatch == null || string.CompareOrdinal(kvp.Key, bestMatch) < 0)
                {
                    bestMatch = kvp.Key;
                }
            }
        }

        return bestMatch ?? string.Empty;
    }
}

/// <summary>
/// Reusable, serializable tag condition rules for gameplay components.
/// Separates activation eligibility (<see cref="requiredTags"/>, <see cref="blockingTags"/>)
/// from active interruption (<see cref="interruptTags"/>) and reference-counted active state tags (<see cref="tagsAddedWhileActive"/>).
/// </summary>
[Serializable]
public struct TagRequirements
{
    [Tooltip("All of these tags must be present on the TagSystem to activate.")]
    public List<string> requiredTags;

    [Tooltip("If any of these tags are present on the TagSystem, activation is blocked.")]
    public List<string> blockingTags;

    [Tooltip("If any of these tags are present or added while active, the active behaviour is interrupted.")]
    public List<string> interruptTags;

    [Tooltip("Tags added to the TagSystem when activated and reference-count removed when deactivated/interrupted.")]
    public List<string> tagsAddedWhileActive;

    /// <summary>
    /// Evaluates activation eligibility. Returns false if TagSystem is null.
    /// Evaluates ONLY requiredTags and blockingTags (interruptTags are evaluated while active).
    /// </summary>
    public bool CanActivate(TagSystem tags)
    {
        if (tags == null) return false;

        if (requiredTags != null && requiredTags.Count > 0 && !tags.hasAll(requiredTags))
        {
            return false;
        }

        if (blockingTags != null && blockingTags.Count > 0 && tags.hasAny(blockingTags))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Evaluates whether an active behaviour should be interrupted based on interruptTags.
    /// </summary>
    public bool ShouldInterrupt(TagSystem tags)
    {
        if (tags == null || interruptTags == null || interruptTags.Count == 0)
        {
            return false;
        }

        return tags.hasAny(interruptTags);
    }

    /// <summary>
    /// Checks if a newly added tag triggers an interruption.
    /// </summary>
    public bool IsInterruptTag(string tag)
    {
        if (string.IsNullOrEmpty(tag) || interruptTags == null || interruptTags.Count == 0)
        {
            return false;
        }

        return interruptTags.Contains(tag);
    }

    /// <summary>
    /// Applies tagsAddedWhileActive using reference-counted addAll.
    /// </summary>
    public void ApplyActiveTags(TagSystem tags)
    {
        if (tags == null || tagsAddedWhileActive == null || tagsAddedWhileActive.Count == 0)
        {
            return;
        }

        tags.addAll(tagsAddedWhileActive);
    }

    /// <summary>
    /// Removes tagsAddedWhileActive using reference-counted removeAll (never removeStack).
    /// </summary>
    public void RemoveActiveTags(TagSystem tags)
    {
        if (tags == null || tagsAddedWhileActive == null || tagsAddedWhileActive.Count == 0)
        {
            return;
        }

        tags.removeAll(tagsAddedWhileActive);
    }
}
