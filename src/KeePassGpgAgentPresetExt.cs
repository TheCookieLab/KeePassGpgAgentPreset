using System;
using System.IO;
using System.Windows.Forms;
using KeePass.Forms;
using KeePass.Plugins;
using KeePassLib;
using KeePassLib.Utility;

namespace KeePassGpgAgentPreset
{
    /// <summary>
    /// KeePass plugin entry point that presets gpg-agent after database open and on demand.
    /// </summary>
    public sealed class KeePassGpgAgentPresetExt : Plugin
    {
        private IPluginHost host;

        /// <summary>
        /// Initializes the plugin and subscribes to database-open events.
        /// </summary>
        /// <param name="host">The KeePass plugin host.</param>
        /// <returns>True when the plugin initialized successfully.</returns>
        public override bool Initialize(IPluginHost host)
        {
            if (host == null)
            {
                return false;
            }

            this.host = host;
            if (this.host.MainWindow != null)
            {
                this.host.MainWindow.FileOpened += this.OnFileOpened;
            }

            return true;
        }

        /// <summary>
        /// Unsubscribes plugin event handlers before KeePass unloads the plugin.
        /// </summary>
        public override void Terminate()
        {
            if (this.host != null && this.host.MainWindow != null)
            {
                this.host.MainWindow.FileOpened -= this.OnFileOpened;
            }

            this.host = null;
        }

        /// <summary>
        /// Creates the KeePass Tools menu item used for manual preset attempts.
        /// </summary>
        /// <param name="t">The menu location requested by KeePass.</param>
        /// <returns>A new menu item for the main KeePass menu, or null for other locations.</returns>
        public override ToolStripMenuItem GetMenuItem(PluginMenuType t)
        {
            if (t != PluginMenuType.Main)
            {
                return null;
            }

            ToolStripMenuItem root = new ToolStripMenuItem("KeePassGpgAgentPreset");
            ToolStripMenuItem preset = new ToolStripMenuItem("Preset GPG Signing Passphrase");
            preset.Click += this.OnPresetClicked;
            root.DropDownItems.Add(preset);
            return root;
        }

        private void OnFileOpened(object sender, FileOpenedEventArgs e)
        {
            if (e != null)
            {
                this.PresetForDatabase(e.Database, false);
            }
        }

        private void OnPresetClicked(object sender, EventArgs e)
        {
            PwDatabase database = this.host == null ? null : this.host.Database;
            this.PresetForDatabase(database, true);
        }

        private void PresetForDatabase(PwDatabase database, bool showSuccess)
        {
            if (database == null || !database.IsOpen)
            {
                ShowWarning("No unlocked KeePass database is available.");
                return;
            }

            GpgAgentPresetter presetter = new GpgAgentPresetter(
                delegate { return KeePassEntryReader.ReadTaggedEntries(database); },
                GpgAgentPresetter.DefaultPresetExecutablePath,
                GpgAgentPresetter.DefaultGpgAgentConfigPath(),
                File.Exists,
                File.ReadAllText,
                GpgPresetProcess.Run);

            PresetResult result = presetter.Preset();
            if (result.Succeeded)
            {
                if (showSuccess)
                {
                    MessageService.ShowInfoEx("KeePassGpgAgentPreset", new object[] { result.Message });
                }
            }
            else
            {
                ShowWarning(result.Message);
            }
        }

        private static void ShowWarning(string message)
        {
            MessageService.ShowWarning(new object[] { "KeePassGpgAgentPreset", message });
        }
    }
}
