namespace KeePassGpgAgentPreset
{
    /// <summary>
    /// Represents the KeePass fields required to preset the GPG signing passphrase.
    /// </summary>
    internal sealed class PresetEntry
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PresetEntry"/> class.
        /// </summary>
        /// <param name="title">The KeePass entry title.</param>
        /// <param name="userName">The KeePass user name containing the signing key ID.</param>
        /// <param name="keygrip">The GnuPG keygrip stored in the custom field.</param>
        /// <param name="passphrase">The protected password field read from KeePass.</param>
        internal PresetEntry(string title, string userName, string keygrip, string passphrase)
        {
            this.Title = title ?? string.Empty;
            this.UserName = userName ?? string.Empty;
            this.Keygrip = keygrip ?? string.Empty;
            this.Passphrase = passphrase ?? string.Empty;
        }

        /// <summary>
        /// Gets the KeePass entry title.
        /// </summary>
        internal string Title { get; private set; }

        /// <summary>
        /// Gets the KeePass user name containing the signing key ID.
        /// </summary>
        internal string UserName { get; private set; }

        /// <summary>
        /// Gets the GnuPG keygrip stored in the KeePass custom field.
        /// </summary>
        internal string Keygrip { get; private set; }

        /// <summary>
        /// Gets the PGP signing key passphrase read from KeePass.
        /// </summary>
        internal string Passphrase { get; private set; }
    }
}
