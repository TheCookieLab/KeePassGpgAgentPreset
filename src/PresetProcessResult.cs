namespace KeePassGpgAgentPreset
{
    /// <summary>
    /// Captures the result of a gpg-preset-passphrase process invocation.
    /// </summary>
    internal sealed class PresetProcessResult
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PresetProcessResult"/> class.
        /// </summary>
        /// <param name="exitCode">The native process exit code.</param>
        /// <param name="standardOutput">Text captured from standard output.</param>
        /// <param name="standardError">Text captured from standard error.</param>
        internal PresetProcessResult(int exitCode, string standardOutput, string standardError)
        {
            this.ExitCode = exitCode;
            this.StandardOutput = standardOutput ?? string.Empty;
            this.StandardError = standardError ?? string.Empty;
        }

        /// <summary>
        /// Gets the native process exit code.
        /// </summary>
        internal int ExitCode { get; private set; }

        /// <summary>
        /// Gets text captured from standard output.
        /// </summary>
        internal string StandardOutput { get; private set; }

        /// <summary>
        /// Gets text captured from standard error.
        /// </summary>
        internal string StandardError { get; private set; }
    }
}
