using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using WildSummit.Core;
using WildSummit.Core.Data;

namespace WildSummit.Persistence
{
    /// <summary>
    /// Atomic file storage (master §11): write *.tmp, flush, then replace main and keep *.bak.
    /// Falls back to move-based replace where File.Replace is unsupported.
    /// </summary>
    public sealed class AtomicFileStorage : ISaveStorage
    {
        private readonly string _root;

        public AtomicFileStorage(string rootDirectory)
        {
            _root = rootDirectory;
            Directory.CreateDirectory(_root);
        }

        public static AtomicFileStorage Default() => new AtomicFileStorage(Path.Combine(Application.persistentDataPath, "save"));

        private string PathOf(string name) => Path.Combine(_root, name);

        public bool Exists(string name) => File.Exists(PathOf(name));
        public string Read(string name) => File.Exists(PathOf(name)) ? File.ReadAllText(PathOf(name), Encoding.UTF8) : null;
        public string ReadBackup(string name) => File.Exists(PathOf(name) + ".bak") ? File.ReadAllText(PathOf(name) + ".bak", Encoding.UTF8) : null;

        public void Write(string name, string contents)
        {
            string path = PathOf(name), tmp = path + ".tmp", bak = path + ".bak";
            var bytes = Encoding.UTF8.GetBytes(contents ?? string.Empty);
            using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                fs.Write(bytes, 0, bytes.Length);
                fs.Flush(true);
            }

            if (!File.Exists(path)) { File.Move(tmp, path); return; }
#if UNITY_ANDROID && !UNITY_EDITOR
            // Android external app storage (FUSE) denies the hard link File.Replace uses (SELinux audit); go straight to
            // the move-based replace. A crash between the two moves leaves the .bak, which SaveService.Load falls back to.
            if (File.Exists(bak)) File.Delete(bak);
            File.Move(path, bak);
            File.Move(tmp, path);
#else
            try
            {
                File.Replace(tmp, path, bak);
            }
            catch (Exception e) when (e is PlatformNotSupportedException || e is IOException || e is UnauthorizedAccessException)
            {
                if (File.Exists(bak)) File.Delete(bak);
                File.Move(path, bak);
                File.Move(tmp, path);
            }
#endif
        }

        public void Delete(string name)
        {
            string path = PathOf(name);
            foreach (var p in new[] { path, path + ".bak", path + ".tmp" }) if (File.Exists(p)) File.Delete(p);
        }

        /// <summary>Copies a corrupt file aside for diagnostics (never shipped anywhere).</summary>
        public void Quarantine(string name)
        {
            string path = PathOf(name);
            if (File.Exists(path)) File.Copy(path, path + ".corrupt-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss"), true);
        }
    }

    /// <summary>In-memory storage for tests.</summary>
    public sealed class MemoryStorage : ISaveStorage
    {
        public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
        public bool Exists(string name) => Files.ContainsKey(name);
        public string Read(string name) => Files.TryGetValue(name, out var v) ? v : null;
        public string ReadBackup(string name) => Files.TryGetValue(name + ".bak", out var v) ? v : null;
        public void Write(string name, string contents)
        {
            if (Files.TryGetValue(name, out var old)) Files[name + ".bak"] = old;
            Files[name] = contents;
        }
        public void Delete(string name) { Files.Remove(name); Files.Remove(name + ".bak"); }
    }

    public enum LoadOutcome { Fresh, Loaded, Migrated, RecoveredFromBackup, ResetAfterCorruption }

    /// <summary>
    /// Versioned JSON save (D-16 JsonUtility). Corrupt main → backup; both corrupt → fresh + quarantine.
    /// Migrations are sequential string transforms keyed by source version.
    /// </summary>
    public sealed class SaveService
    {
        public const string SaveFile = "campaign.json";
        public const string SettingsFile = "settings.json";

        [Serializable] private class VersionProbe { public int schemaVersion = -1; }

        private readonly ISaveStorage _storage;
        private readonly Dictionary<int, Func<string, string>> _migrations = new Dictionary<int, Func<string, string>>();

        public SaveService(ISaveStorage storage) { _storage = storage; }

        /// <summary>Register a migration from <paramref name="fromVersion"/> to fromVersion+1.</summary>
        public void RegisterMigration(int fromVersion, Func<string, string> migrate) => _migrations[fromVersion] = migrate;

        public SaveData Load(out LoadOutcome outcome)
        {
            if (!_storage.Exists(SaveFile)) { outcome = LoadOutcome.Fresh; return NewGame(); }

            if (TryParse(_storage.Read(SaveFile), out var data, out bool migrated))
            {
                outcome = migrated ? LoadOutcome.Migrated : LoadOutcome.Loaded;
                return data;
            }
            if (TryParse(_storage.ReadBackup(SaveFile), out data, out _))
            {
                outcome = LoadOutcome.RecoveredFromBackup;
                return data;
            }
            (_storage as AtomicFileStorage)?.Quarantine(SaveFile);
            outcome = LoadOutcome.ResetAfterCorruption;
            return NewGame();
        }

        public void Save(SaveData data)
        {
            data.schemaVersion = SaveData.CurrentVersion;
            _storage.Write(SaveFile, JsonUtility.ToJson(data, true));
        }

        public void DeleteCampaign() => _storage.Delete(SaveFile);

        public SettingsData LoadSettings()
        {
            try
            {
                var json = _storage.Read(SettingsFile);
                if (string.IsNullOrEmpty(json)) return new SettingsData();
                var s = JsonUtility.FromJson<SettingsData>(json);
                return s ?? new SettingsData();
            }
            catch (ArgumentException) { return new SettingsData(); }
        }

        public void SaveSettings(SettingsData settings) => _storage.Write(SettingsFile, JsonUtility.ToJson(settings, true));

        public static SaveData NewGame()
        {
            var d = new SaveData();
            d.campaign.unlockedLevels.Add(Ids.Level(1));
            d.campaign.currentLevelId = Ids.Level(1);
            return d;
        }

        private bool TryParse(string json, out SaveData data, out bool migrated)
        {
            data = null; migrated = false;
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                var probe = JsonUtility.FromJson<VersionProbe>(json);
                if (probe == null || probe.schemaVersion < 0 || probe.schemaVersion > SaveData.CurrentVersion) return false;
                int v = probe.schemaVersion;
                while (v < SaveData.CurrentVersion)
                {
                    if (!_migrations.TryGetValue(v, out var step)) return false;
                    json = step(json);
                    v++;
                    migrated = true;
                }
                data = JsonUtility.FromJson<SaveData>(json);
                return IsValid(data);
            }
            catch (ArgumentException) { return false; }
        }

        private static bool IsValid(SaveData d) =>
            d != null && d.campaign != null && d.records != null &&
            d.campaign.unlockedLevels != null && d.campaign.unlockedLevels.Count > 0 &&
            d.campaign.completedLevels != null && d.campaign.flags != null && d.campaign.inventory != null;
    }
}
