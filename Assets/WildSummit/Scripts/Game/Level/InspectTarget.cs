using System;
using UnityEngine;
using WildSummit.Player;

namespace WildSummit.Game.Level
{
    /// <summary>A readable/inspectable object (note, log, crew message). May award the optional token and/or complete a step.</summary>
    public sealed class InspectTarget : Interactable
    {
        public string titleKey;
        public string bodyKey;
        public string tokenId;
        public string objectiveStepId;
        public override string PromptKey => "prompt.read";
    }
}
