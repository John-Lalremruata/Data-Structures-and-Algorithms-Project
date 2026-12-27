namespace DsaOptimization.Sorting;

/// <summary>
/// Optimized Sorting Implementation: Top-Down Merge Sort with a single reusable auxiliary buffer.
/// Improves sorting from O(n^2) (Bubble Sort / Insertion Sort) to guaranteed O(n log n)
/// across best, average, and worst cases while preserving sort stability.
/// </summary>
public static class OptimizedSorter
{
    public static void MergeSort<T>(T[] items, IComparer<T>? comparer = null)
    {
        if (items is null) throw new ArgumentNullException(nameof(items));
        if (items.Length <= 1) return;

        comparer ??= Comparer<T>.Default;

        // Allocate one auxiliary buffer upfront to avoid repeated O(n) allocations during recursion
        var buffer = new T[items.Length];
        SortRange(items, buffer, 0, items.Length - 1, comparer);
    }

    private static void SortRange<T>(T[] items, T[] buffer, int left, int right, IComparer<T> comparer)
    {
        if (left >= right) return;

        int mid = left + ((right - left) / 2);
        SortRange(items, buffer, left, mid, comparer);
        SortRange(items, buffer, mid + 1, right, comparer);

        // Micro-optimization: skip merge if the two halves are already ordered
        if (comparer.Compare(items[mid], items[mid + 1]) <= 0)
        {
            return;
        }

        Merge(items, buffer, left, mid, right, comparer);
    }

    private static void Merge<T>(T[] items, T[] buffer, int left, int mid, int right, IComparer<T> comparer)
    {
        int i = left;
        int j = mid + 1;
        int k = left;

        while (i <= mid && j <= right)
        {
            if (comparer.Compare(items[i], items[j]) <= 0)
            {
                buffer[k++] = items[i++];
            }
            else
            {
                buffer[k++] = items[j++];
            }
        }

        while (i <= mid) buffer[k++] = items[i++];
        while (j <= right) buffer[k++] = items[j++];

        Array.Copy(buffer, left, items, left, right - left + 1);
    }
}
