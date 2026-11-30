using System;
using System.Collections.Generic;
using WildSummit.Core.Data;
using WildSummit.Core.Definitions;

namespace WildSummit.Inventory
{
    public interface IItemCatalog
    {
        bool Exists(string itemId);
        ItemCategory Category(string itemId);
        int MaxStack(string itemId);
    }

    public enum QuestItemState { Absent = 0, Held = 1, Consumed = 2 }

    /// <summary>
    /// Inventory (master §6, Guide §6.4): 4 supply slots × stack ≤ 3; tools (receiver, headlamp) and quest items
    /// are separate and never discardable. Quest items move Absent → Held → Consumed exactly once.
    /// </summary>
    public sealed class InventoryModel
    {
        public const int SlotCount = 4;

        private readonly IItemCatalog _catalog;
        private readonly string[] _ids = new string[SlotCount];
        private readonly int[] _counts = new int[SlotCount];
        private readonly HashSet<string> _tools = new HashSet<string>();
        private readonly Dictionary<string, QuestItemState> _quest = new Dictionary<string, QuestItemState>();

        public event Action Changed;

        public InventoryModel(IItemCatalog catalog) { _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog)); }

        public (string itemId, int count) GetSlot(int index) =>
            index >= 0 && index < SlotCount && _counts[index] > 0 ? (_ids[index], _counts[index]) : (null, 0);

        public int Count(string itemId)
        {
            int n = 0;
            for (int i = 0; i < SlotCount; i++) if (_counts[i] > 0 && _ids[i] == itemId) n += _counts[i];
            return n;
        }

        /// <summary>Adds supplies (fills existing stacks, then empty slots). Tools/quest items are routed to their containers. Returns how many were taken.</summary>
        public int TryAdd(string itemId, int count = 1)
        {
            if (count <= 0 || !_catalog.Exists(itemId)) return 0;
            switch (_catalog.Category(itemId))
            {
                case ItemCategory.Tool:
                    if (_tools.Add(itemId)) Changed?.Invoke();
                    return 1;
                case ItemCategory.Quest:
                    if (GetQuestState(itemId) != QuestItemState.Absent) return 0; // never collect twice
                    _quest[itemId] = QuestItemState.Held;
                    Changed?.Invoke();
                    return 1;
            }

            int max = Math.Max(1, _catalog.MaxStack(itemId));
            int remaining = count;
            for (int i = 0; i < SlotCount && remaining > 0; i++)
            {
                if (_counts[i] > 0 && _ids[i] == itemId && _counts[i] < max)
                {
                    int take = Math.Min(max - _counts[i], remaining);
                    _counts[i] += take; remaining -= take;
                }
            }
            for (int i = 0; i < SlotCount && remaining > 0; i++)
            {
                if (_counts[i] == 0)
                {
                    int take = Math.Min(max, remaining);
                    _ids[i] = itemId; _counts[i] = take; remaining -= take;
                }
            }
            int added = count - remaining;
            if (added > 0) Changed?.Invoke();
            return added;
        }

        public bool CanAdd(string itemId)
        {
            if (!_catalog.Exists(itemId)) return false;
            var cat = _catalog.Category(itemId);
            if (cat == ItemCategory.Tool) return !_tools.Contains(itemId);
            if (cat == ItemCategory.Quest) return GetQuestState(itemId) == QuestItemState.Absent;
            int max = _catalog.MaxStack(itemId);
            for (int i = 0; i < SlotCount; i++)
                if (_counts[i] == 0 || (_ids[i] == itemId && _counts[i] < max)) return true;
            return false;
        }

        public bool RemoveFromSlot(int index, int count = 1)
        {
            if (index < 0 || index >= SlotCount || _counts[index] < count || count <= 0) return false;
            _counts[index] -= count;
            if (_counts[index] == 0) _ids[index] = null;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Removes supplies by id across slots (later slots first).</summary>
        public bool Remove(string itemId, int count = 1)
        {
            if (Count(itemId) < count || count <= 0) return false;
            for (int i = SlotCount - 1; i >= 0 && count > 0; i--)
            {
                if (_counts[i] > 0 && _ids[i] == itemId)
                {
                    int take = Math.Min(_counts[i], count);
                    _counts[i] -= take; count -= take;
                    if (_counts[i] == 0) _ids[i] = null;
                }
            }
            Changed?.Invoke();
            return true;
        }

        /// <summary>Discard a whole supply stack (D-31). Only slots hold supplies, so tools and quest items can never be discarded.</summary>
        public bool Discard(int index) => index >= 0 && index < SlotCount && _counts[index] > 0 && RemoveFromSlot(index, _counts[index]);

        public bool HasTool(string toolId) => _tools.Contains(toolId);
        public void GrantTool(string toolId) { if (_tools.Add(toolId)) Changed?.Invoke(); }

        public QuestItemState GetQuestState(string itemId) => _quest.TryGetValue(itemId, out var s) ? s : QuestItemState.Absent;
        public bool HasQuestItem(string itemId) => GetQuestState(itemId) == QuestItemState.Held;

        public void SetQuestState(string itemId, QuestItemState state)
        {
            if (GetQuestState(itemId) == state) return;
            _quest[itemId] = state;
            Changed?.Invoke();
        }

        /// <summary>Held → Consumed, once. Returns false if the item isn't held (prevents double consumption, §21).</summary>
        public bool TryConsumeQuestItem(string itemId)
        {
            if (GetQuestState(itemId) != QuestItemState.Held) return false;
            _quest[itemId] = QuestItemState.Consumed;
            Changed?.Invoke();
            return true;
        }

        public void Clear()
        {
            Array.Clear(_ids, 0, SlotCount); Array.Clear(_counts, 0, SlotCount);
            _tools.Clear(); _quest.Clear();
            Changed?.Invoke();
        }

        public InventoryData Export()
        {
            var d = new InventoryData();
            for (int i = 0; i < SlotCount; i++) d.slots.Add(new SlotData { itemId = _counts[i] > 0 ? _ids[i] : null, count = _counts[i] });
            d.tools.AddRange(_tools);
            foreach (var kv in _quest) d.questItems.Add(new QuestItemData { itemId = kv.Key, state = (int)kv.Value });
            return d;
        }

        public void Import(InventoryData d)
        {
            Array.Clear(_ids, 0, SlotCount); Array.Clear(_counts, 0, SlotCount);
            _tools.Clear(); _quest.Clear();
            if (d != null)
            {
                for (int i = 0; i < SlotCount && i < d.slots.Count; i++)
                {
                    var s = d.slots[i];
                    if (s != null && s.count > 0 && _catalog.Exists(s.itemId) && _catalog.Category(s.itemId) == ItemCategory.Supply)
                    { _ids[i] = s.itemId; _counts[i] = Math.Min(s.count, Math.Max(1, _catalog.MaxStack(s.itemId))); }
                }
                foreach (var t in d.tools) if (!string.IsNullOrEmpty(t)) _tools.Add(t);
                foreach (var q in d.questItems) if (q != null && !string.IsNullOrEmpty(q.itemId)) _quest[q.itemId] = (QuestItemState)q.state;
            }
            Changed?.Invoke();
        }
    }

    /// <summary>Catalog backed by the GameDatabase item definitions.</summary>
    public sealed class DatabaseItemCatalog : IItemCatalog
    {
        private readonly GameDatabase _db;
        public DatabaseItemCatalog(GameDatabase db) { _db = db; }
        public bool Exists(string itemId) => _db != null && _db.Item(itemId) != null;
        public ItemCategory Category(string itemId) => _db.Item(itemId)?.category ?? ItemCategory.Supply;
        public int MaxStack(string itemId) => _db.Item(itemId)?.maxStack ?? 1;
    }
}
