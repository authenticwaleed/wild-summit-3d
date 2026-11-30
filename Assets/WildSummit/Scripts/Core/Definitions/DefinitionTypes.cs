using System;
using System.Collections.Generic;
using UnityEngine;

namespace WildSummit.Core.Definitions
{
    public enum ItemCategory { Supply, Tool, Quest }

    public enum ItemEffect { None, Heal, Energy, HeadlampCharge, Warmth }

    public enum ObjectiveKind { Reach, Collect, Inspect, FollowSignal, Interact }

    public enum EnergyOverride { Inherit, ForceOn, ForceOff }

    public enum QaStatus { NotStarted, InProgress, ImplementedButUnverified, Verified, Blocked }

    public enum LevelStage { None, Greybox, Playable, ArtPass }

    [Serializable]
    public sealed class ObjectiveStepDef
    {
        public string id;              // WS001.OBJ.recover_receiver
        public ObjectiveKind kind;
        public string targetStableId;  // scene object that completes it
        public string itemId;          // for Collect
        public string textKey;         // HUD text
    }

    [Serializable]
    public sealed class ItemGrant
    {
        public string itemId;
        public int count = 1;
    }
}
