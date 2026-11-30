namespace WildSummit.Core
{
    /// <summary>Stable data IDs (Guide §15). Never use scene build indices as identity.</summary>
    public static class Ids
    {
        public const int LevelCount = 100;

        public static string Level(int number) => $"WS{number:000}";
        public static string Checkpoint(string levelId, string cp) => $"{levelId}.{cp}";
        public static string Objective(string levelId, string step) => $"{levelId}.OBJ.{step}";
        public static string OptionalToken(string levelId) => $"{levelId}.OPT";

        /// <summary>Parses "WS012" -> 12. Returns -1 if the ID is malformed.</summary>
        public static int LevelNumber(string levelId)
        {
            if (string.IsNullOrEmpty(levelId) || levelId.Length != 5 || !levelId.StartsWith("WS")) return -1;
            return int.TryParse(levelId.Substring(2), out int n) && n >= 1 && n <= LevelCount ? n : -1;
        }

        public static class Items
        {
            public const string Food = "item.food";
            public const string Bandage = "item.bandage";
            public const string Anchor = "item.anchor";
            public const string Battery = "item.battery";
            public const string ThermalPack = "item.thermal_pack";
        }

        public static class Tools
        {
            public const string Receiver = "tool.receiver";
            public const string Headlamp = "tool.headlamp";
        }

        public static class Quest
        {
            public const string RelayFuse = "quest.relay_fuse";
            public const string RelayBattery = "quest.relay_battery";
            public const string PowerCell = "quest.power_cell";
            public const string AccessModule = "quest.access_module";
        }

        /// <summary>Quest flags. §21 names + developer-added names (Guide §6.8).</summary>
        public static class Flags
        {
            // developer-added (events unnamed in §21)
            public const string ReceiverAcquired = "receiverAcquired";
            public const string FuseCollected = "fuseCollected";
            public const string HeadlampAcquired = "headlampAcquired";
            public const string RelayBatteryCollected = "relayBatteryCollected";
            public const string PowerCellCollected = "powerCellCollected";
            public const string ModuleCollected = "moduleCollected";
            // exact §21 names
            public const string Relay1 = "relay1";
            public const string Relay2 = "relay2";
            public const string Relay3 = "relay3";
            public const string Relay4 = "relay4";
            public const string Relay5 = "relay5";
            public const string RecoveredLogs = "recoveredLogs";
            public const string PowerInstalled = "powerInstalled";
            public const string ModuleInstalled = "moduleInstalled";
            public const string AlignmentComplete = "alignmentComplete";
            public const string BeaconActive = "beaconActive";
            public const string CrewReady = "crewReady";
            public const string CampaignComplete = "campaignComplete";
        }

        public static class Chapters
        {
            public const string Tutorial = "tutorial.beach_camp";
            public const string LostJungle = "ch1.lost_jungle";
            public const string CrystalCaves = "ch2.crystal_caves";
            public const string FrozenHeights = "ch3.frozen_heights";
            public const string AncientRuins = "ch4.ancient_ruins";
            public const string BurningMountain = "ch5.burning_mountain";
            public const string SkyFortress = "ch6.sky_fortress";
        }

        public static class Layers
        {
            public const string Climbable = "Climbable";
            public const string Player = "Player";
        }
    }
}
