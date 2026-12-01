using System;
using System.Collections.Generic;

namespace WildSummit.Core.Data
{
    // Plain serializable data contracts (JsonUtility: lists, no dictionaries; D-16).
    // Storage, versioning and migration live in WildSummit.Persistence.

    [Serializable] public sealed class SlotData { public string itemId; public int count; }
    [Serializable] public sealed class QuestItemData { public string itemId; public int state; } // 0 absent, 1 held, 2 consumed
    [Serializable] public sealed class StringPair { public string key; public string value; }

    [Serializable]
    public sealed class InventoryData
    {
        public List<SlotData> slots = new List<SlotData>();
        public List<string> tools = new List<string>();
        public List<QuestItemData> questItems = new List<QuestItemData>();
    }

    /// <summary>Everything needed to restore a level at a checkpoint (Guide §6.9).</summary>
    [Serializable]
    public sealed class CheckpointSnapshot
    {
        public string levelId;
        public string checkpointId;
        public float health = 100f;
        public float stamina = 100f;
        public float energy = 100f;
        public InventoryData inventory = new InventoryData();
        public List<string> flags = new List<string>();
        public List<string> completedObjectives = new List<string>();
        public List<string> collectedPickups = new List<string>();
        public List<StringPair> interactables = new List<StringPair>();
        public bool tokenFound;
        public float elapsedSeconds;
        public int falls;
        public int hits;             // hazard hits this run (rockfall); counts against the no-setbacks star (D-67)
        public bool assistUsed;
        public bool adAssisted;
    }

    [Serializable]
    public sealed class CampaignData
    {
        public List<string> unlockedLevels = new List<string>();
        public List<string> completedLevels = new List<string>();
        public string currentLevelId;
        public CheckpointSnapshot checkpoint;          // mid-level resume point (null = start of current level)
        public List<string> flags = new List<string>();
        public InventoryData inventory = new InventoryData();
        public float health = 100f;
        public float energy = 100f;
    }

    [Serializable]
    public sealed class LevelRecord
    {
        public string levelId;
        public float bestTimeNormal = -1f;
        public float bestTimeAssist = -1f;
        public int bestFalls = -1;
        public int completions;
        public int bestStars = -1;   // D-67: best earned stars (1-3); -1/0 = saved before stars existed (derived on read)
    }

    [Serializable]
    public sealed class RecordsData
    {
        public List<LevelRecord> levels = new List<LevelRecord>();
        public List<string> tokens = new List<string>();
        public List<string> badges = new List<string>();
        public DailyRecord daily = new DailyRecord();   // D-69 (absent in older saves: defaults to a fresh record)
    }

    /// <summary>Daily Climb streak (D-69). Dates are yyyymmdd in the device's local calendar.</summary>
    [Serializable]
    public sealed class DailyRecord
    {
        public int lastDate;      // last day a daily was completed (0 = never)
        public int streak;        // consecutive days ending at lastDate
        public int bestStreak;
        public int completions;
    }

    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;
        public int schemaVersion = CurrentVersion;
        public CampaignData campaign = new CampaignData();
        public RecordsData records = new RecordsData();
    }

    [Serializable]
    public sealed class SettingsData
    {
        public const int CurrentVersion = 1;
        public int schemaVersion = CurrentVersion;
        public float lookSensitivity = 1f;
        public bool invertY;
        public bool toggleGrab;
        public bool leftHanded;
        public float buttonScale = 1f;
        public bool vibration = true;
        public bool reducedMotion;
        public bool subtitles = true;
        public bool assistMode;
        public bool showSprintButton = true;
        public float masterVolume = 1f;
        public float musicVolume = 0.8f;
        public float sfxVolume = 1f;
        public bool musicOn = true;      // quick mute (owner request 2026-11-30)
        public bool soundOn = true;
        public bool guideMarkers = true; // objective waypoint arrow + map marker
        public bool thirdPerson = true;  // PUBG-style camera behind Rowan (D-57); false = first person
        public int qualityLevel = -1;   // -1 = platform default
        public bool ratePromptShown;    // ENG-6: the one-time "rate us" ask has been shown
        public List<string> coachSeen = new List<string>();   // D-76: levels whose "how to play" cards were shown
    }
}
