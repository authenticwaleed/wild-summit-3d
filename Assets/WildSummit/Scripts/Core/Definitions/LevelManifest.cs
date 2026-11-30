using System;
using System.Collections.Generic;
using UnityEngine;

namespace WildSummit.Core.Definitions
{
    /// <summary>Authored per-level manifest (Guide §7). Created once by the importer, then edited; never overwritten.</summary>
    [CreateAssetMenu(menuName = "Wild Summit/Level Manifest", fileName = "WS000_Manifest")]
    public sealed class LevelManifest : ScriptableObject
    {
        public string levelId;
        public LevelDefinition definition;
        public string sceneName;                       // WS001_WreckedShore
        public TextAsset layout;                       // greybox layout JSON
        public List<ObjectiveStepDef> objectiveSteps = new List<ObjectiveStepDef>();
        public List<string> requiredFlags = new List<string>();
        public List<string> setsFlags = new List<string>();
        public List<string> consumesItems = new List<string>();
        public List<ItemGrant> guaranteedPickups = new List<ItemGrant>();
        public string optionalTokenId;
        public string optionalTargetStableId;
        public List<string> checkpointIds = new List<string> { "CP0", "CP1", "CP2" };
        public List<string> assistCheckpointIds = new List<string>();
        public bool safeLevel;                         // no damage (WS001)
        public EnergyOverride energy = EnergyOverride.Inherit;
        [Range(1, 10)] public int difficulty = 1;
        public int targetMinutesMin = 5;
        public int targetMinutesMax = 8;
        public QaStatus qaStatus = QaStatus.NotStarted;
        public LevelStage stage = LevelStage.None;
        [TextArea] public string mappingNotes;         // importer notes for unmapped/derived data
    }
}
