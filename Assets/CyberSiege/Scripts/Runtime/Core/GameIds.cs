namespace CyberSiege
{
    /// <summary>Scene names registered in the build profile (MainMenu is the entry point).</summary>
    public static class SceneNames
    {
        public const string MainMenu = "MainMenu";
        public const string LevelSelect = "LevelSelect";
        public const string Settings = "Settings";
        public const string Gameplay = "Gameplay";
        public const string Victory = "Victory";
        public const string GameOver = "GameOver";

        public static readonly string[] All = { MainMenu, LevelSelect, Settings, Gameplay, Victory, GameOver };
    }

    /// <summary>Threat identifiers from the spec table.</summary>
    public static class ThreatIds
    {
        public const string Malware = "malware";
        public const string UnauthorizedAccess = "unauthorized_access";
        public const string Ddos = "ddos";
    }

    /// <summary>Defensive action identifiers from the spec table.</summary>
    public static class ActionIds
    {
        public const string IsolateServer = "isolate_server";
        public const string BlockAccess = "block_access";
        public const string ActivateFirewall = "activate_firewall";
    }

    public enum TargetState
    {
        Stable,
        Active,
        Secured
    }

    public enum RoundOutcome
    {
        None,
        Victory,
        DefeatTime,
        DefeatHealth
    }

    public enum Facing
    {
        Down,
        Up,
        Left,
        Right
    }
}
