using System.Diagnostics;

namespace KeePassGpgAgentPreset
{
    /// <summary>
    /// Invokes gpg-preset-passphrase with redirected standard input.
    /// </summary>
    internal static class GpgPresetProcess
    {
        /// <summary>
        /// Runs gpg-preset-passphrase --preset for the validated keygrip.
        /// </summary>
        /// <param name="executablePath">The gpg-preset-passphrase executable path.</param>
        /// <param name="keygrip">The validated 40-character GnuPG keygrip.</param>
        /// <param name="passphrase">The passphrase to write to standard input.</param>
        /// <returns>The native process result.</returns>
        internal static PresetProcessResult Run(string executablePath, string keygrip, string passphrase)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.FileName = executablePath;
            startInfo.Arguments = "--preset " + keygrip;
            startInfo.UseShellExecute = false;
            startInfo.CreateNoWindow = true;
            startInfo.RedirectStandardInput = true;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;

            using (Process process = new Process())
            {
                process.StartInfo = startInfo;
                process.Start();
                process.StandardInput.Write(passphrase);
                process.StandardInput.Close();

                string standardOutput = process.StandardOutput.ReadToEnd();
                string standardError = process.StandardError.ReadToEnd();
                process.WaitForExit();

                return new PresetProcessResult(process.ExitCode, standardOutput, standardError);
            }
        }
    }
}
