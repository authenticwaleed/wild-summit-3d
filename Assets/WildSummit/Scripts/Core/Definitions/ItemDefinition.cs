using System;
using System.Collections.Generic;
using UnityEngine;

namespace WildSummit.Core.Definitions
{
    [CreateAssetMenu(menuName = "Wild Summit/Item", fileName = "Item")]
    public sealed class ItemDefinition : ScriptableObject
    {
        public string id = "item.food";
        public ItemCategory category = ItemCategory.Supply;
        public string displayNameKey = "item.food.name";
        [Min(1)] public int maxStack = 3;
        public ItemEffect effect = ItemEffect.None;
        public float effectAmount;
        public Sprite icon;
        public Color greyboxColor = Color.white;
    }
}
