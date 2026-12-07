using System.Collections.Concurrent;
using UnityEngine;

namespace WInjecting.Core;

internal static class ConsoleBridge
{
    private static readonly ConcurrentQueue<Action> queue = new();

    public static void Post(Action a) => queue.Enqueue(a);

    public static void Pump()
    {
        for (int i = 0; i < 32 && queue.TryDequeue(out Action? a); i++)
        {
            try { a!(); }
            catch (Exception e) { Debug.LogError("[w injecting] console hook: " + e.Message); }
        }
    }
}
