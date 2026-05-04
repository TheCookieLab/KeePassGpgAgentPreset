using System.Collections.Generic;
using KeePassLib;
using KeePassLib.Security;

namespace KeePassGpgAgentPreset
{
    /// <summary>
    /// Converts tagged KeePass entries into preset candidates.
    /// </summary>
    internal static class KeePassEntryReader
    {
        /// <summary>
        /// Reads entries tagged for GPG agent presetting from an unlocked KeePass database.
        /// </summary>
        /// <param name="database">The KeePass database to scan.</param>
        /// <returns>Entries that carry the GPG agent preset tag.</returns>
        internal static IList<PresetEntry> ReadTaggedEntries(PwDatabase database)
        {
            List<PresetEntry> entries = new List<PresetEntry>();
            if (database == null || !database.IsOpen || database.RootGroup == null)
            {
                return entries;
            }

            database.RootGroup.TraverseTree(
                TraversalMethod.PreOrder,
                delegate(PwGroup group) { return true; },
                delegate(PwEntry entry)
                {
                    if (entry != null && entry.HasTag(GpgAgentPresetter.TargetTag))
                    {
                        entries.Add(ReadEntry(entry));
                    }

                    return true;
                });

            return entries;
        }

        private static PresetEntry ReadEntry(PwEntry entry)
        {
            return new PresetEntry(
                ReadString(entry, PwDefs.TitleField),
                ReadString(entry, PwDefs.UserNameField),
                ReadString(entry, GpgAgentPresetter.KeygripFieldName),
                ReadString(entry, PwDefs.PasswordField));
        }

        private static string ReadString(PwEntry entry, string fieldName)
        {
            ProtectedString value = entry.Strings.GetSafe(fieldName);
            return value == null ? string.Empty : value.ReadString();
        }
    }
}
