using System.Collections.Generic;

public static class ListExtensions
{
    public static bool TryGetAtIndex<T>(this IList<T> list, int index, out T result)
    {
        if (list != null && index >= 0 && index < list.Count)
        {
            result = list[index];
            return true;
        }

        result = default;
        return false;
    }
}