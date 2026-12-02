using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lista de misiones del nivel. Cada objetivo tiene una clave (key), por ejemplo:
/// "boxes" (0/3), "burn", "pillars" (0/2), "escape".
/// Cualquier script llama: MissionManager.Instance.Progress("boxes");
/// </summary>
public class MissionManager : MonoBehaviour
{
    public static MissionManager Instance { get; private set; }

    [Serializable]
    public class Objective
    {
        public string key;
        public string description;
        public int target = 1;
        [HideInInspector] public int current;
        public bool Done => current >= target;
    }

    public List<Objective> objectives = new List<Objective>();

    public event Action OnChanged;
    public event Action<Objective> OnObjectiveCompleted;
    public event Action OnAllCompleted;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        foreach (Objective o in objectives) o.current = 0;
    }

    private void Start()
    {
        OnChanged?.Invoke();
    }

    public void Progress(string key, int amount = 1)
    {
        foreach (Objective o in objectives)
        {
            if (o.key != key || o.Done) continue;

            o.current = Mathf.Min(o.current + amount, o.target);
            OnChanged?.Invoke();

            if (o.Done)
            {
                OnObjectiveCompleted?.Invoke(o);
                if (AllDone()) OnAllCompleted?.Invoke();
            }
            return;
        }
    }

    public bool IsDone(string key)
    {
        foreach (Objective o in objectives)
            if (o.key == key) return o.Done;
        return false;
    }

    public bool AllDone()
    {
        foreach (Objective o in objectives)
            if (!o.Done) return false;
        return true;
    }
}
