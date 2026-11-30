using System;
using System.Collections.Generic;
using UnityEngine;

namespace WildSummit.Core
{
    // ---------------------------------------------------------------- Game state
    public enum GameState { Booting, MainMenu, Loading, Playing, Paused, Cutscene, LevelComplete, Failed, ChapterResults, CampaignEnding }

    /// <summary>Explicit game state with a change event (Guide §5.3). Owned by the composition root.</summary>
    public sealed class GameStateMachine
    {
        public GameState Current { get; private set; } = GameState.Booting;
        public event Action<GameState, GameState> Changed;

        public void Set(GameState next)
        {
            if (next == Current) return;
            var prev = Current;
            Current = next;
            Changed?.Invoke(prev, next);
        }

        public bool IsGameplayRunning => Current == GameState.Playing;
    }

    // ---------------------------------------------------------------- Clock
    /// <summary>All gameplay timers read this clock so they pause with gameplay (master §19).</summary>
    public interface IClock
    {
        float DeltaTime { get; }
        float Time { get; }
        bool Paused { get; }
    }

    public sealed class GameClock : IClock
    {
        public float DeltaTime { get; private set; }
        public float Time { get; private set; }
        public bool Paused { get; private set; }

        public void Pause() { Paused = true; DeltaTime = 0f; }
        public void Resume() => Paused = false;

        /// <summary>Advance by a raw frame delta (seconds). Clamped to avoid huge steps after hitches.</summary>
        public void Tick(float rawDelta)
        {
            DeltaTime = Paused ? 0f : Mathf.Clamp(rawDelta, 0f, 0.1f);
            Time += DeltaTime;
        }
    }

    // ---------------------------------------------------------------- Randomness
    public interface IRandomSource
    {
        uint NextUInt();
        float NextFloat();               // [0, 1)
        float Range(float min, float max);
        int Range(int minInclusive, int maxExclusive);
    }

    /// <summary>PCG32 (O'Neill). Deterministic across Mono, IL2CPP and tests for a given seed (Guide §6.5).</summary>
    public sealed class Pcg32 : IRandomSource
    {
        private ulong _state;
        private readonly ulong _inc;

        public Pcg32(ulong seed, ulong stream = 54u)
        {
            _inc = (stream << 1) | 1u;
            _state = 0;
            NextUInt();
            _state += seed;
            NextUInt();
        }

        public static ulong SeedFrom(string a, string b = "", string c = "")
        {
            // FNV-1a 64-bit over the concatenated key: stable, platform independent.
            ulong h = 14695981039346656037UL;
            foreach (char ch in a + "|" + b + "|" + c) { h ^= ch; h *= 1099511628211UL; }
            return h;
        }

        public uint NextUInt()
        {
            ulong old = _state;
            _state = unchecked(old * 6364136223846793005UL + _inc);
            uint xorshifted = (uint)(((old >> 18) ^ old) >> 27);
            int rot = (int)(old >> 59);
            return (xorshifted >> rot) | (xorshifted << ((-rot) & 31));
        }

        public float NextFloat() => (NextUInt() >> 8) * (1f / 16777216f);
        public float Range(float min, float max) => min + (max - min) * NextFloat();
        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            return minInclusive + (int)(NextUInt() % (uint)(maxExclusive - minInclusive));
        }
    }

    // ---------------------------------------------------------------- Save storage
    /// <summary>Named text blob storage. Implemented with atomic writes in WildSummit.Persistence.</summary>
    public interface ISaveStorage
    {
        bool Exists(string name);
        string Read(string name);
        string ReadBackup(string name);
        void Write(string name, string contents);
        void Delete(string name);
    }

    // ---------------------------------------------------------------- Localization
    public interface ILocalizer
    {
        string Get(string key);
        string Format(string key, params object[] args);
    }

    /// <summary>Key → text table loaded from JSON: {"entries":[{"key":"…","value":"…"}]} (Guide §6.16).</summary>
    public sealed class StringTable : ILocalizer
    {
        [Serializable] private class Entry { public string key; public string value; }
        [Serializable] private class Root { public Entry[] entries; }

        private readonly Dictionary<string, string> _map = new Dictionary<string, string>();

        public static StringTable FromJson(string json)
        {
            var t = new StringTable();
            if (string.IsNullOrEmpty(json)) return t;
            var root = JsonUtility.FromJson<Root>(json);
            if (root?.entries != null)
                foreach (var e in root.entries)
                    if (!string.IsNullOrEmpty(e.key)) t._map[e.key] = e.value ?? string.Empty;
            return t;
        }

        public int Count => _map.Count;
        public bool Has(string key) => key != null && _map.ContainsKey(key);
        /// <summary>Missing keys return the key itself so gaps are visible, never blank.</summary>
        public string Get(string key) => key != null && _map.TryGetValue(key, out var v) ? v : key ?? string.Empty;
        public string Format(string key, params object[] args) => string.Format(Get(key), args);
    }

    // ---------------------------------------------------------------- Events
    /// <summary>Cross-module gameplay events. One instance, owned by the composition root (no static hub).</summary>
    public sealed class GameEvents
    {
        public event Action<string> CheckpointReached;            // checkpoint id
        public event Action<string> ObjectiveCompleted;           // objective step id
        public event Action<string> PlayerFailed;                 // cause string key
        public event Action<string, int> ItemCollected;           // item id, count
        public event Action<string> TokenFound;                   // optional token id
        public event Action LevelCompleted;
        public event Action<bool> PauseChanged;
        public event Action<string> PromptChanged;                // interaction/tutorial prompt key ("" = none)

        public void RaiseCheckpoint(string id) => CheckpointReached?.Invoke(id);
        public void RaiseObjective(string id) => ObjectiveCompleted?.Invoke(id);
        public void RaiseFailed(string causeKey) => PlayerFailed?.Invoke(causeKey);
        public void RaiseItem(string id, int count) => ItemCollected?.Invoke(id, count);
        public void RaiseToken(string id) => TokenFound?.Invoke(id);
        public void RaiseLevelCompleted() => LevelCompleted?.Invoke();
        public void RaisePause(bool paused) => PauseChanged?.Invoke(paused);
        public void RaisePrompt(string key) => PromptChanged?.Invoke(key ?? string.Empty);
    }
}
