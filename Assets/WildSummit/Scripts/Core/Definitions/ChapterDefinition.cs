using System;
using System.Collections.Generic;
using UnityEngine;

namespace WildSummit.Core.Definitions
{
    [CreateAssetMenu(menuName = "Wild Summit/Chapter", fileName = "Chapter")]
    public sealed class ChapterDefinition : ScriptableObject
    {
        public string id = Ids.Chapters.Tutorial;
        public string displayNameKey = "chapter.tutorial";
        public string region = "Beach Camp";
        public int order;              // 0 = tutorial, 1..6 chapters
        public int firstLevel = 1;
        public int lastLevel = 1;
        public bool energyEnabled;     // D-05
        public Color accent = Color.white;
        public Sprite card;            // chapter card art (level select)
        public bool Contains(int levelNumber) => levelNumber >= firstLevel && levelNumber <= lastLevel;
    }
}
