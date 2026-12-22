using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Exiled.API.Features;
using Exiled.Events.EventArgs.Player;
using Exiled.Events.Features;
using MEC;
using TMPro;
using UserSettings.ServerSpecific;

namespace RetoPlayerSettings
{
    public class Plugin : Plugin<Config>
    {
        public override string Name { get { return "RetoPlayerSettings"; } }
        public override string Author { get { return "Reto Virtual (BillyDman)"; } }
        public override Version Version { get { return new Version(1, 4, 0); } }

        private CustomEventHandler<VerifiedEventArgs> _verifiedHandler;
        private CustomEventHandler _roundStartedHandler;
        private Dictionary<string, string> _savedNicks = new Dictionary<string, string>();
        private string _saveFilePath;

        private const string DiscordInvite = "https://discord.gg/MXEe79T7HY";

        private const int NickInputId = 7101;
        private const int ResetButtonId = 7102;
        private const int InfoPageButtonId = 7104;
        private const int BackToSettingsButtonId = 7105;
        private const int InfoTextId = 7106;
        private const int CopyDiscordButtonId = 7107;
        private const int DiscordLinkBoxId = 7108;

        private static readonly string[] BlockedWords = new string[] { "admin", "staff", "owner", "moderator", "mod", "dev", "developer", "reto virtual", "retovirtual", "server" };

        public override void OnEnabled()
        {
            _saveFilePath = Path.Combine(Paths.Configs, "RetoVirtual_Nicknames.txt");
            LoadNicknames();

            List<ServerSpecificSettingBase> allSettings = new List<ServerSpecificSettingBase>();
            allSettings.AddRange(BuildMainPageSettings());
            allSettings.AddRange(BuildInfoPageSettings());
            ServerSpecificSettingsSync.DefinedSettings = allSettings.ToArray();

            ServerSpecificSettingsSync.ServerOnSettingValueReceived += OnSettingReceived;
            ServerSpecificSettingsSync.SendToAll();

            _verifiedHandler = new CustomEventHandler<VerifiedEventArgs>(OnVerified);
            _roundStartedHandler = new CustomEventHandler(OnRoundStarted);

            Exiled.Events.Handlers.Player.Verified += _verifiedHandler;
            Exiled.Events.Handlers.Server.RoundStarted += _roundStartedHandler;

            base.OnEnabled();
        }

        public override void OnDisabled()
        {
            ServerSpecificSettingsSync.ServerOnSettingValueReceived -= OnSettingReceived;
            Exiled.Events.Handlers.Player.Verified -= _verifiedHandler;
            Exiled.Events.Handlers.Server.RoundStarted -= _roundStartedHandler;

            base.OnDisabled();
        }

        private string GetCleanServerName()
        {
            string rawName = Server.Name ?? "SCP:SL Server";
            string cleanName = Regex.Replace(rawName, "<.*?>", string.Empty).Trim();
            return cleanName.Length > 35 ? cleanName.Substring(0, 35) + "..." : cleanName;
        }

        private ServerSpecificSettingBase[] BuildMainPageSettings()
        {
            return new ServerSpecificSettingBase[]
            {
                new SSGroupHeader(GetCleanServerName() + "  |  Player Settings"),
                new SSButton(InfoPageButtonId, "<b><color=#FFFFFF>R</color><color=#E62E2D>V</color></b>  Reto Virtual Info", "Open Info & Discord", 0.5f, "Click to view credits, bug report info, and Discord link."),
                new SSPlaintextSetting(NickInputId, "Custom Server Nickname", "Enter nickname (max 24 chars)...", 24, TMP_InputField.ContentType.Standard, "Changes your display name on the player list and in-game."),
                new SSButton(ResetButtonId, "Reset Nickname", "Reset to Default", 0.5f, "Restores your original Steam/Discord name.")
            };
        }

        private ServerSpecificSettingBase[] BuildInfoPageSettings()
        {
            return new ServerSpecificSettingBase[]
            {
                new SSGroupHeader(GetCleanServerName() + "  |  About Reto Virtual"),
                new SSButton(BackToSettingsButtonId, "⚙  Player Settings", "Back to Settings", 0.5f, "Click the gear button to return to Player Settings."),
                new SSTextArea(InfoTextId, "<b><size=24><color=#FFFFFF>R</color><color=#E62E2D>V</color>  Made by Reto Virtual</size></b>\n\nAny bugs that may appear we want to know about it. Send <b>BillyDman</b> a message on discord!\n\nAlso if you wanna join our discord community, copy the link below or click the Discord button:", SSTextArea.FoldoutMode.NotCollapsable, null, TextAlignmentOptions.Left),
                new SSPlaintextSetting(DiscordLinkBoxId, "Discord Invite Link (Ctrl+C)", DiscordInvite, 64, TMP_InputField.ContentType.Standard, "Select this box and press Ctrl+C to copy our Discord link."),
                new SSButton(CopyDiscordButtonId, "Join Reto Virtual Discord", "Send Link to Console (~)", 0.5f, "Sends the copyable Discord invite link to your client console.")
            };
        }

        private void OnVerified(VerifiedEventArgs ev)
        {
            if (ev.Player == null) return;
            ServerSpecificSettingsSync.SendToPlayer(ev.Player.ReferenceHub, BuildMainPageSettings());

            string savedName;
            if (_savedNicks.TryGetValue(ev.Player.UserId, out savedName) && !string.IsNullOrEmpty(savedName))
                ev.Player.DisplayNickname = savedName;
        }

        private void OnRoundStarted()
        {
            Timing.CallDelayed(2f, delegate
            {
                foreach (Player player in Player.List)
                {
                    if (player != null)
                    {
                        ServerSpecificSettingsSync.SendToPlayer(player.ReferenceHub, BuildMainPageSettings());
                        ShowRetoUiPanel(player);
                    }
                }
            });
        }

        private void OnSettingReceived(ReferenceHub hub, ServerSpecificSettingBase setting)
        {
            Player player = Player.Get(hub);
            if (player == null) return;

            if (setting.SettingId == InfoPageButtonId && setting is SSButton)
            {
                ServerSpecificSettingsSync.SendToPlayer(hub, BuildInfoPageSettings());
                return;
            }
            if (setting.SettingId == BackToSettingsButtonId && setting is SSButton)
            {
                ServerSpecificSettingsSync.SendToPlayer(hub, BuildMainPageSettings());
                return;
            }
            if (setting.SettingId == CopyDiscordButtonId && setting is SSButton)
            {
                player.SendConsoleMessage("\n========================================\n[RETO VIRTUAL] Join our Discord community:\n" + DiscordInvite + "\nNeed help or found a bug? Message BillyDman!\n========================================", "yellow");
                player.ShowHint("\n\n<size=20><color=#5865F2><b>[ RETO VIRTUAL DISCORD ]</b></color>\nDiscord link sent to your console (press <b>~</b> or <b>Ö</b>)!\n<b>" + DiscordInvite + "</b></size>", 8f);
                return;
            }
            if (setting.SettingId == ResetButtonId && setting is SSButton)
            {
                player.DisplayNickname = null;
                if (_savedNicks.ContainsKey(player.UserId)) { _savedNicks.Remove(player.UserId); SaveNicknames(); }
                player.ShowHint("\n\n<size=20><color=#FFFFFF>R</color><color=#E62E2D>V</color> <color=#FFD700>[ RETO VIRTUAL ]</color>\n<color=#00FF7F>Your nickname has been reset to default!</color></size>", 5f);
                return;
            }
            if (setting.SettingId == NickInputId)
            {
                SSPlaintextSetting textSetting = setting as SSPlaintextSetting;
                if (textSetting == null) return;
                string newNick = textSetting.SyncInputText != null ? textSetting.SyncInputText.Trim() : "";
                if (string.IsNullOrEmpty(newNick)) return;
                if (newNick.Length > 24) newNick = newNick.Substring(0, 24);
                string lower = newNick.ToLower();
                for (int i = 0; i < BlockedWords.Length; i++)
                {
                    if (lower.Contains(BlockedWords[i]))
                    {
                        player.ShowHint("\n\n<size=20><color=#FFFFFF>R</color><color=#E62E2D>V</color> <color=#FFD700>[ RETO VIRTUAL ]</color>\n<color=#FF4500>That nickname contains a restricted word!</color></size>", 5f);
                        return;
                    }
                }
                player.DisplayNickname = newNick;
                _savedNicks[player.UserId] = newNick;
                SaveNicknames();
                player.ShowHint("\n\n<size=20><color=#FFFFFF>R</color><color=#E62E2D>V</color> <color=#FFD700>[ RETO VIRTUAL ]</color>\n<color=#00FF7F>Nickname updated to:</color> <b>" + newNick + "</b></size>", 5f);
            }
        }

        private void ShowRetoUiPanel(Player player)
        {
            string currentName = string.IsNullOrEmpty(player.DisplayNickname) ? player.Nickname + " (Default)" : player.DisplayNickname;
            string panel = "<size=18><b><color=#FFFFFF>R</color><color=#E62E2D>V</color> <color=#FFD700>" + GetCleanServerName() + " | PLAYER SETTINGS</color></b>\n" +
                           "<color=#CCCCCC>Current Name:</color> <color=#00FF7F><b>" + currentName + "</b></color>  |  " +
                           "<color=#00BFFF>Edit via:</color> <b>ESC -> Settings -> Server</b></size>";
            player.Broadcast(25, panel);
        }



        private void LoadNicknames()
        {
            _savedNicks.Clear();
            if (!File.Exists(_saveFilePath)) return;
            string[] lines = File.ReadAllLines(_saveFilePath);
            for (int i = 0; i < lines.Length; i++)
            {
                string[] parts = lines[i].Split(new char[] { '=' }, 2);
                if (parts.Length == 2 && !string.IsNullOrEmpty(parts[0]))
                    _savedNicks[parts[0]] = parts[1];
            }
        }

        private void SaveNicknames()
        {
            List<string> lines = new List<string>();
            foreach (KeyValuePair<string, string> pair in _savedNicks)
                lines.Add(pair.Key + "=" + pair.Value);
            File.WriteAllLines(_saveFilePath, lines.ToArray());
        }
    }

    public class Config : Exiled.API.Interfaces.IConfig
    {
        private bool _isEnabled = true;
        private bool _debug = false;
        public bool IsEnabled { get { return _isEnabled; } set { _isEnabled = value; } }
        public bool Debug { get { return _debug; } set { _debug = value; } }
    }
}
