using System;
using System.Collections.Generic;
using System.Linq;

public static class EnumerableExtensions
{
    public static IEnumerable<T[]> Chunk<T>(this IEnumerable<T> source, int size)
    {
        if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
        var chunk = new List<T>(size);
        foreach (var item in source)
        {
            chunk.Add(item);
            if (chunk.Count == size)
            {
                yield return chunk.ToArray();
                chunk.Clear();
            }
        }
        if (chunk.Count > 0) yield return chunk.ToArray();
    }

    public static IEnumerable<T[]> Window<T>(this IEnumerable<T> source, int size)
    {
        var queue = new Queue<T>();
        foreach (var item in source)
        {
            queue.Enqueue(item);
            if (queue.Count > size) queue.Dequeue();
            if (queue.Count == size)
                yield return queue.ToArray();
        }
    }

    public static IEnumerable<T> DistinctBy<T, TKey>(this IEnumerable<T> source, Func<T, TKey> keySelector)
    {
        var seen = new HashSet<TKey>();
        foreach (var item in source)
            if (seen.Add(keySelector(item)))
                yield return item;
    }

    public static T MinBy<T, TKey>(this IEnumerable<T> source, Func<T, TKey> selector) where TKey : IComparable<TKey>
        => source.ExtremumBy(selector, (a, b) => a.CompareTo(b) < 0);

    public static T MaxBy<T, TKey>(this IEnumerable<T> source, Func<T, TKey> selector) where TKey : IComparable<TKey>
        => source.ExtremumBy(selector, (a, b) => a.CompareTo(b) > 0);

    private static T ExtremumBy<T, TKey>(this IEnumerable<T> source, Func<T, TKey> selector, Func<TKey, TKey, bool> better)
    {
        using var e = source.GetEnumerator();
        if (!e.MoveNext()) throw new InvalidOperationException("Sequence is empty");
        var best = e.Current;
        var bestKey = selector(best);
        while (e.MoveNext())
        {
            var key = selector(e.Current);
            if (better(key, bestKey))
            {
                best = e.Current;
                bestKey = key;
            }
        }
        return best;
    }

    public static IEnumerable<List<T>> Batch<T>(this IEnumerable<T> source, int size)
    {
        var batch = new List<T>(size);
        foreach (var item in source)
        {
            batch.Add(item);
            if (batch.Count == size)
            {
                yield return batch;
                batch = new List<T>(size);
            }
        }
        if (batch.Count > 0) yield return batch;
    }

    public static IEnumerable<T> Shuffle<T>(this IEnumerable<T> source)
    {
        var list = source.ToList();
        var rnd = new Random();
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rnd.Next(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }

    public static IEnumerable<T> Cycle<T>(this IEnumerable<T> source, int times)
    {
        var buffer = source.ToList();
        if (buffer.Count == 0) yield break;
        for (int i = 0; i < times; i++)
            foreach (var item in buffer)
                yield return item;
    }
}

// Тест всех методов
public class Program
{
    public static void Main()
    {
        var numbers = Enumerable.Range(1, 15);

        Console.WriteLine("Chunk(4): " + string.Join(" | ", numbers.Chunk(4).Select(a => $"[{string.Join(",", a)}]")));
        Console.WriteLine("Window(3): " + string.Join(" | ", numbers.Window(3).Select(a => $"[{string.Join(",", a)}]")));
        Console.WriteLine("DistinctBy x=>x%3: " + string.Join(", ", numbers.DistinctBy(x => x % 3)));
        Console.WriteLine("MinBy x=>x%10: " + numbers.MinBy(x => x % 10));
        Console.WriteLine("MaxBy x=>x%10: " + numbers.MaxBy(x => x % 10));
        Console.WriteLine("Shuffle: " + string.Join(", ", numbers.Shuffle()));
        Console.WriteLine("Cycle 2 раза: " + string.Join(", ", numbers.Take(5).Cycle(2)));
    }
}