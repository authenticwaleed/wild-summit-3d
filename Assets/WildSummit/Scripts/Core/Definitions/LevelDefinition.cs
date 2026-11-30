using System;
using System.Collections.Generic;
using UnityEngine;

namespace WildSummit.Core.Definitions
{
    /// <summary>Generated verbatim from Docs/WildSummit/levels.json by the importer. Do not edit by hand.</summary>
    public sealed class LevelDefinition : ScriptableObject
    {
        public string id;
        public int number;
        public string region;
        public string levelName;
        public string start;
        public string finish;
        public string objective;
        public string hazard;
        public string supplyOrPrerequisite;
        public string optionalDiscovery;
        public string predecessor;
        public string successor;
        public string[] checkpointIds;
        public int targetMinutesMin;
        public int targetMinutesMax;
        public int importerVersion;
        public string sourceSha256;
    }
}
