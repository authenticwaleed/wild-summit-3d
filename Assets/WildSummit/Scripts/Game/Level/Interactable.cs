using System;
using UnityEngine;
using WildSummit.Player;

namespace WildSummit.Game.Level
{
    /// <summary>Something the player can use with the Use button when close and looking at it.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public float range = 2.2f;
        public abstract string PromptKey { get; }
        public bool Available => isActiveAndEnabled;
        public Vector3 FocusPoint => transform.position + Vector3.up * 0.4f;
    }
}
