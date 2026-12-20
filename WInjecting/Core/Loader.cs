using UnityEngine;

namespace WInjecting.Core;

internal class Loader
{
    private class Step
    {
        public string Name = "";
        public float Weight;
        public Func<float> Run = null!;
    }

    private readonly List<Step> steps = new();
    private float total;
    private float finished;
    private int index;

    public float Progress;
    public string Current = "";
    public bool Done;
    public float DoneAt;

    public void Add(string name, float weight, Func<float> run)
    {
        steps.Add(new Step { Name = name, Weight = weight, Run = run });
        total += weight;
    }

    public void Tick()
    {
        if (Done) return;

        if (index >= steps.Count)
        {
            Progress = 1f;
            Done = true;
            DoneAt = Time.unscaledTime;
            return;
        }

        Step s = steps[index];
        Current = s.Name;

        float part;
        try
        {
            part = s.Run();
        }
        catch (Exception e)
        {
            Debug.LogError("[w injecting] " + s.Name + " failed: " + e);
            part = 1f;
        }

        if (part >= 1f)
        {
            finished += s.Weight;
            index++;
            Progress = finished / total;
        }
        else
        {
            Progress = (finished + s.Weight * Mathf.Clamp01(part)) / total;
        }
    }
}
