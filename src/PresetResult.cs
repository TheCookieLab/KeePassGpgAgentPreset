namespace KeePassGpgAgentPreset
{
    /// <summary>
    /// Describes the outcome of a GPG agent preset attempt.
    /// </summary>
    internal sealed class PresetResult
    {
        private PresetResult(bool succeeded, string message)
        {
            this.Succeeded = succeeded;
            this.Message = message ?? string.Empty;
        }

        /// <summary>
        /// Gets a value indicating whether the preset operation succeeded.
        /// </summary>
        internal bool Succeeded { get; private set; }

        /// <summary>
        /// Gets the user-facing result message.
        /// </summary>
        internal string Message { get; private set; }

        /// <summary>
        /// Creates a successful preset result.
        /// </summary>
        /// <param name="message">The user-facing success message.</param>
        /// <returns>A successful result.</returns>
        internal static PresetResult Success(string message)
        {
            return new PresetResult(true, message);
        }

        /// <summary>
        /// Creates a failed preset result.
        /// </summary>
        /// <param name="message">The user-facing failure message.</param>
        /// <returns>A failed result.</returns>
        internal static PresetResult Failure(string message)
        {
            return new PresetResult(false, message);
        }
    }
}
