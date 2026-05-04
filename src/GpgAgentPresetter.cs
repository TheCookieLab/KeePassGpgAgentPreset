using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace KeePassGpgAgentPreset
{
    /// <summary>
    /// Runs a gpg-preset-passphrase process for a validated keygrip and passphrase.
    /// </summary>
    /// <param name="executablePath">The gpg-preset-passphrase executable path.</param>
    /// <param name="keygrip">The validated GnuPG keygrip.</param>
    /// <param name="passphrase">The passphrase to send through redirected standard input.</param>
    /// <returns>The native process result.</returns>
    internal delegate PresetProcessResult PresetProcessRunner(string executablePath, string keygrip, string passphrase);

    /// <summary>
    /// Validates KeePass and GnuPG state before seeding the gpg-agent passphrase cache.
    /// </summary>
    internal sealed class GpgAgentPresetter
    {
        internal const string TargetTag = "gpg-agent-preset";
        internal const string TargetTitle = "GPG signing key";
        internal const string KeygripFieldName = "GpgKeygrip";
        internal const string AllowPresetOption = "allow-preset-passphrase";
        internal const string DefaultPresetExecutablePath = @"C:\Program Files\GnuPG\bin\gpg-preset-passphrase.exe";

        private static readonly Regex KeygripPattern = new Regex("^[0-9A-F]{40}$", RegexOptions.Compiled);
        private static readonly Regex SigningKeyIdPattern = new Regex("^([0-9A-F]{16}|[0-9A-F]{40})$", RegexOptions.Compiled);

        private readonly Func<IList<PresetEntry>> entryProvider;
        private readonly string presetExecutablePath;
        private readonly string gpgAgentConfigPath;
        private readonly Func<string, bool> fileExists;
        private readonly Func<string, string> readAllText;
        private readonly PresetProcessRunner processRunner;

        /// <summary>
        /// Initializes a new instance of the <see cref="GpgAgentPresetter"/> class.
        /// </summary>
        /// <param name="entryProvider">Supplies KeePass entries tagged for GPG agent presetting.</param>
        /// <param name="presetExecutablePath">The gpg-preset-passphrase executable path.</param>
        /// <param name="gpgAgentConfigPath">The gpg-agent.conf path to validate.</param>
        /// <param name="fileExists">Tests whether a required file exists.</param>
        /// <param name="readAllText">Reads a text file.</param>
        /// <param name="processRunner">Runs gpg-preset-passphrase.</param>
        internal GpgAgentPresetter(
            Func<IList<PresetEntry>> entryProvider,
            string presetExecutablePath,
            string gpgAgentConfigPath,
            Func<string, bool> fileExists,
            Func<string, string> readAllText,
            PresetProcessRunner processRunner)
        {
            if (entryProvider == null) throw new ArgumentNullException("entryProvider");
            if (fileExists == null) throw new ArgumentNullException("fileExists");
            if (readAllText == null) throw new ArgumentNullException("readAllText");
            if (processRunner == null) throw new ArgumentNullException("processRunner");

            this.entryProvider = entryProvider;
            this.presetExecutablePath = presetExecutablePath ?? string.Empty;
            this.gpgAgentConfigPath = gpgAgentConfigPath ?? string.Empty;
            this.fileExists = fileExists;
            this.readAllText = readAllText;
            this.processRunner = processRunner;
        }

        /// <summary>
        /// Resolves the default gpg-agent.conf location for the current Windows user.
        /// </summary>
        /// <returns>The gpg-agent.conf path under GNUPGHOME or the roaming GnuPG profile.</returns>
        internal static string DefaultGpgAgentConfigPath()
        {
            string gnupgHome = Environment.GetEnvironmentVariable("GNUPGHOME");
            if (!string.IsNullOrEmpty(gnupgHome))
            {
                return Path.Combine(gnupgHome, "gpg-agent.conf");
            }

            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "gnupg", "gpg-agent.conf");
        }

        /// <summary>
        /// Validates configuration and seeds gpg-agent with the single expected KeePass entry.
        /// </summary>
        /// <returns>The preset result.</returns>
        internal PresetResult Preset()
        {
            PresetResult configResult = this.ValidateAgentConfig();
            if (!configResult.Succeeded)
            {
                return configResult;
            }

            if (string.IsNullOrEmpty(this.presetExecutablePath) || !this.fileExists(this.presetExecutablePath))
            {
                return PresetResult.Failure(
                    "Cannot preset the GPG passphrase because gpg-preset-passphrase.exe was not found at " +
                    this.presetExecutablePath + ".");
            }

            IList<PresetEntry> entries;
            try
            {
                entries = this.entryProvider();
            }
            catch (Exception ex)
            {
                return PresetResult.Failure("Unable to read KeePass entries: " + ex.Message);
            }

            if (entries == null || entries.Count == 0)
            {
                return PresetResult.Failure(
                    "No KeePass entry is tagged '" + TargetTag + "'. Create exactly one matching entry before presetting gpg-agent.");
            }

            if (entries.Count > 1)
            {
                return PresetResult.Failure(
                    "Multiple KeePass entries are tagged '" + TargetTag + "'. Keep exactly one entry tagged for GPG agent presetting.");
            }

            PresetEntry entry = entries[0];
            if (!string.Equals(TargetTitle, entry.Title, StringComparison.Ordinal))
            {
                return PresetResult.Failure(
                    "The tagged KeePass entry title must be '" + TargetTitle + "'. The current title is '" + entry.Title + "'.");
            }

            string signingKeyId = NormalizeSigningKeyId(entry.UserName);
            if (string.IsNullOrEmpty(signingKeyId))
            {
                return PresetResult.Failure(
                    "The tagged KeePass entry User name field must contain the 16-character GPG key ID or 40-character fingerprint.");
            }

            if (!SigningKeyIdPattern.IsMatch(signingKeyId))
            {
                return PresetResult.Failure(
                    "The tagged KeePass entry User name field must be a 16-character GPG key ID or 40-character fingerprint.");
            }

            string keygrip = NormalizeKeygrip(entry.Keygrip);
            if (string.IsNullOrEmpty(keygrip))
            {
                return PresetResult.Failure(
                    "The tagged KeePass entry is missing the custom field '" + KeygripFieldName + "'.");
            }

            if (!KeygripPattern.IsMatch(keygrip))
            {
                return PresetResult.Failure(
                    "The KeePass custom field '" + KeygripFieldName + "' must be a 40-character hexadecimal GnuPG keygrip.");
            }

            if (string.IsNullOrEmpty(entry.Passphrase))
            {
                return PresetResult.Failure("The tagged KeePass entry password is empty.");
            }

            PresetProcessResult processResult;
            try
            {
                processResult = this.processRunner(this.presetExecutablePath, keygrip, entry.Passphrase);
            }
            catch (Exception ex)
            {
                return PresetResult.Failure("gpg-preset-passphrase.exe could not be started: " + ex.Message);
            }

            if (processResult == null)
            {
                return PresetResult.Failure("gpg-preset-passphrase.exe did not return a process result.");
            }

            if (processResult.ExitCode != 0)
            {
                return PresetResult.Failure(
                    "gpg-preset-passphrase.exe failed with exit code " + processResult.ExitCode + ": " +
                    FirstLine(processResult.StandardError));
            }

            return PresetResult.Success("GPG signing passphrase preset for key " + signingKeyId + ".");
        }

        /// <summary>
        /// Determines whether gpg-agent.conf enables allow-preset-passphrase.
        /// </summary>
        /// <param name="configText">The gpg-agent.conf text.</param>
        /// <returns>True when the option is present on a non-comment line.</returns>
        internal static bool ContainsAllowPresetPassphrase(string configText)
        {
            if (configText == null)
            {
                return false;
            }

            string[] lines = configText.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            foreach (string line in lines)
            {
                string trimmed = line.Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                int commentIndex = trimmed.IndexOf('#');
                if (commentIndex >= 0)
                {
                    trimmed = trimmed.Substring(0, commentIndex).Trim();
                }

                if (string.Equals(trimmed, AllowPresetOption, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private PresetResult ValidateAgentConfig()
        {
            if (string.IsNullOrEmpty(this.gpgAgentConfigPath) || !this.fileExists(this.gpgAgentConfigPath))
            {
                return PresetResult.Failure(
                    "Cannot preset the GPG passphrase because gpg-agent.conf was not found at " +
                    this.gpgAgentConfigPath + ".");
            }

            string configText;
            try
            {
                configText = this.readAllText(this.gpgAgentConfigPath);
            }
            catch (Exception ex)
            {
                return PresetResult.Failure("Unable to read gpg-agent.conf: " + ex.Message);
            }

            if (!ContainsAllowPresetPassphrase(configText))
            {
                return PresetResult.Failure(
                    "gpg-agent.conf must contain '" + AllowPresetOption +
                    "' before KeePass can preset the signing passphrase. Update " +
                    this.gpgAgentConfigPath + " and restart gpg-agent.");
            }

            return PresetResult.Success("gpg-agent.conf allows passphrase presetting.");
        }

        private static string NormalizeKeygrip(string keygrip)
        {
            return (keygrip ?? string.Empty).Trim().ToUpperInvariant();
        }

        private static string NormalizeSigningKeyId(string signingKeyId)
        {
            return (signingKeyId ?? string.Empty).Trim().ToUpperInvariant();
        }

        private static string FirstLine(string value)
        {
            string text = (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Trim();
            if (text.Length == 0)
            {
                return "no error output";
            }

            int lineBreak = text.IndexOf('\n');
            if (lineBreak >= 0)
            {
                text = text.Substring(0, lineBreak).Trim();
            }

            if (text.Length > 400)
            {
                return text.Substring(0, 400) + "...";
            }

            return text;
        }
    }
}
