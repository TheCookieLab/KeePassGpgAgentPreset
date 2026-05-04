using System;
using System.Collections.Generic;

namespace KeePassGpgAgentPreset
{
    internal static class GpgAgentPresetterTests
    {
        private const string ConfigPath = @"C:\Users\Test\AppData\Roaming\gnupg\gpg-agent.conf";
        private const string ValidConfig = "default-cache-ttl 7200\r\nallow-preset-passphrase\r\n";
        private const string ValidSigningKeyId = "B25C28B57BEDB05C";
        private const string ValidKeygrip = "F9CEDFE18F1C317E3CBAE70B9865ACF6E01BEB6D";
        private static readonly List<string> Failures = new List<string>();
        private static int testCount;

        public static int Main()
        {
            Run("success presets exact keygrip and passphrase", SuccessPresetsExactKeygripAndPassphrase);
            Run("missing allow-preset-passphrase fails before reading entries", MissingAllowPresetFailsBeforeReadingEntries);
            Run("missing entry fails before process execution", MissingEntryFailsBeforeProcessExecution);
            Run("multiple entries fail before process execution", MultipleEntriesFailBeforeProcessExecution);
            Run("missing keygrip fails before process execution", MissingKeygripFailsBeforeProcessExecution);
            Run("missing preset executable fails before reading entries", MissingPresetExecutableFailsBeforeReadingEntries);
            Run("nonzero preset exit fails with process error", NonzeroPresetExitFailsWithProcessError);
            Run("wrong title fails before process execution", WrongTitleFailsBeforeProcessExecution);
            Run("missing username fails before process execution", MissingUserNameFailsBeforeProcessExecution);
            Run("invalid username fails before process execution", InvalidUserNameFailsBeforeProcessExecution);
            Run("custom keygrip is passed to process execution", CustomKeygripIsPassedToProcessExecution);
            Run("invalid keygrip fails before process execution", InvalidKeygripFailsBeforeProcessExecution);

            if (Failures.Count != 0)
            {
                foreach (string failure in Failures)
                {
                    Console.Error.WriteLine(failure);
                }
            }

            Console.WriteLine(
                "GpgAgentPresetterTests: " + (testCount - Failures.Count) + " passed, " + Failures.Count + " failed.");
            return Failures.Count == 0 ? 0 : 1;
        }

        private static void SuccessPresetsExactKeygripAndPassphrase()
        {
            string capturedExecutable = null;
            string capturedKeygrip = null;
            string capturedPassphrase = null;

            GpgAgentPresetter presetter = CreatePresetter(
                delegate { return ValidEntries("test-passphrase"); },
                true,
                ValidConfig,
                delegate(string executablePath, string keygrip, string passphrase)
                {
                    capturedExecutable = executablePath;
                    capturedKeygrip = keygrip;
                    capturedPassphrase = passphrase;
                    return new PresetProcessResult(0, string.Empty, string.Empty);
                });

            PresetResult result = presetter.Preset();

            AssertTrue(result.Succeeded, "Expected preset success.");
            AssertEqual(GpgAgentPresetter.DefaultPresetExecutablePath, capturedExecutable, "Executable path mismatch.");
            AssertEqual(ValidKeygrip, capturedKeygrip, "Keygrip mismatch.");
            AssertEqual("test-passphrase", capturedPassphrase, "Passphrase mismatch.");
        }

        private static void MissingAllowPresetFailsBeforeReadingEntries()
        {
            bool entriesRead = false;
            bool processRun = false;
            GpgAgentPresetter presetter = CreatePresetter(
                delegate
                {
                    entriesRead = true;
                    return ValidEntries("test-passphrase");
                },
                true,
                "# allow-preset-passphrase is commented out\r\n",
                delegate(string executablePath, string keygrip, string passphrase)
                {
                    processRun = true;
                    return new PresetProcessResult(0, string.Empty, string.Empty);
                });

            PresetResult result = presetter.Preset();

            AssertFalse(result.Succeeded, "Expected missing allow-preset-passphrase to fail.");
            AssertContains(result.Message, "allow-preset-passphrase", "Failure should name the missing option.");
            AssertFalse(entriesRead, "Entries should not be read when gpg-agent.conf is invalid.");
            AssertFalse(processRun, "Process should not run when gpg-agent.conf is invalid.");
        }

        private static void MissingEntryFailsBeforeProcessExecution()
        {
            bool processRun = false;
            GpgAgentPresetter presetter = CreatePresetter(
                delegate { return new List<PresetEntry>(); },
                true,
                ValidConfig,
                delegate(string executablePath, string keygrip, string passphrase)
                {
                    processRun = true;
                    return new PresetProcessResult(0, string.Empty, string.Empty);
                });

            PresetResult result = presetter.Preset();

            AssertFalse(result.Succeeded, "Expected missing entry to fail.");
            AssertContains(result.Message, "No KeePass entry", "Failure should explain that no tagged entry exists.");
            AssertFalse(processRun, "Process should not run without a tagged entry.");
        }

        private static void MultipleEntriesFailBeforeProcessExecution()
        {
            bool processRun = false;
            GpgAgentPresetter presetter = CreatePresetter(
                delegate
                {
                    return new List<PresetEntry>
                    {
                        ValidEntry("test-passphrase"),
                        ValidEntry("test-passphrase")
                    };
                },
                true,
                ValidConfig,
                delegate(string executablePath, string keygrip, string passphrase)
                {
                    processRun = true;
                    return new PresetProcessResult(0, string.Empty, string.Empty);
                });

            PresetResult result = presetter.Preset();

            AssertFalse(result.Succeeded, "Expected duplicate entries to fail.");
            AssertContains(result.Message, "Multiple KeePass entries", "Failure should explain duplicate tagged entries.");
            AssertFalse(processRun, "Process should not run with duplicate tagged entries.");
        }

        private static void MissingKeygripFailsBeforeProcessExecution()
        {
            bool processRun = false;
            GpgAgentPresetter presetter = CreatePresetter(
                delegate
                {
                    return new List<PresetEntry>
                    {
                        new PresetEntry(GpgAgentPresetter.TargetTitle, ValidSigningKeyId, " ", "test-passphrase")
                    };
                },
                true,
                ValidConfig,
                delegate(string executablePath, string keygrip, string passphrase)
                {
                    processRun = true;
                    return new PresetProcessResult(0, string.Empty, string.Empty);
                });

            PresetResult result = presetter.Preset();

            AssertFalse(result.Succeeded, "Expected missing keygrip to fail.");
            AssertContains(result.Message, GpgAgentPresetter.KeygripFieldName, "Failure should name the keygrip field.");
            AssertFalse(processRun, "Process should not run without a keygrip.");
        }

        private static void MissingPresetExecutableFailsBeforeReadingEntries()
        {
            bool entriesRead = false;
            GpgAgentPresetter presetter = CreatePresetter(
                delegate
                {
                    entriesRead = true;
                    return ValidEntries("test-passphrase");
                },
                false,
                ValidConfig,
                delegate(string executablePath, string keygrip, string passphrase)
                {
                    return new PresetProcessResult(0, string.Empty, string.Empty);
                });

            PresetResult result = presetter.Preset();

            AssertFalse(result.Succeeded, "Expected missing executable to fail.");
            AssertContains(result.Message, "gpg-preset-passphrase.exe", "Failure should name the missing executable.");
            AssertFalse(entriesRead, "Entries should not be read before the executable check passes.");
        }

        private static void NonzeroPresetExitFailsWithProcessError()
        {
            GpgAgentPresetter presetter = CreatePresetter(
                delegate { return ValidEntries("test-passphrase"); },
                true,
                ValidConfig,
                delegate(string executablePath, string keygrip, string passphrase)
                {
                    return new PresetProcessResult(2, string.Empty, "agent denied preset\r\nsecond line");
                });

            PresetResult result = presetter.Preset();

            AssertFalse(result.Succeeded, "Expected nonzero process exit to fail.");
            AssertContains(result.Message, "exit code 2", "Failure should include the process exit code.");
            AssertContains(result.Message, "agent denied preset", "Failure should include the first process error line.");
        }

        private static void WrongTitleFailsBeforeProcessExecution()
        {
            bool processRun = false;
            GpgAgentPresetter presetter = CreatePresetter(
                delegate
                {
                    return new List<PresetEntry>
                    {
                        new PresetEntry("Other signing key", ValidSigningKeyId, ValidKeygrip, "test-passphrase")
                    };
                },
                true,
                ValidConfig,
                delegate(string executablePath, string keygrip, string passphrase)
                {
                    processRun = true;
                    return new PresetProcessResult(0, string.Empty, string.Empty);
                });

            PresetResult result = presetter.Preset();

            AssertFalse(result.Succeeded, "Expected wrong title to fail.");
            AssertContains(result.Message, GpgAgentPresetter.TargetTitle, "Failure should name the expected title.");
            AssertFalse(processRun, "Process should not run for the wrong entry title.");
        }

        private static void MissingUserNameFailsBeforeProcessExecution()
        {
            bool processRun = false;
            GpgAgentPresetter presetter = CreatePresetter(
                delegate
                {
                    return new List<PresetEntry>
                    {
                        new PresetEntry(GpgAgentPresetter.TargetTitle, string.Empty, ValidKeygrip, "test-passphrase")
                    };
                },
                true,
                ValidConfig,
                delegate(string executablePath, string keygrip, string passphrase)
                {
                    processRun = true;
                    return new PresetProcessResult(0, string.Empty, string.Empty);
                });

            PresetResult result = presetter.Preset();

            AssertFalse(result.Succeeded, "Expected missing username to fail.");
            AssertContains(result.Message, "GPG key ID", "Failure should explain the User name field format.");
            AssertFalse(processRun, "Process should not run without a signing key ID.");
        }

        private static void InvalidUserNameFailsBeforeProcessExecution()
        {
            bool processRun = false;
            GpgAgentPresetter presetter = CreatePresetter(
                delegate
                {
                    return new List<PresetEntry>
                    {
                        new PresetEntry(GpgAgentPresetter.TargetTitle, "not-a-key", ValidKeygrip, "test-passphrase")
                    };
                },
                true,
                ValidConfig,
                delegate(string executablePath, string keygrip, string passphrase)
                {
                    processRun = true;
                    return new PresetProcessResult(0, string.Empty, string.Empty);
                });

            PresetResult result = presetter.Preset();

            AssertFalse(result.Succeeded, "Expected invalid username to fail.");
            AssertContains(result.Message, "16-character GPG key ID", "Failure should explain the User name field format.");
            AssertFalse(processRun, "Process should not run for an invalid signing key ID.");
        }

        private static void CustomKeygripIsPassedToProcessExecution()
        {
            string capturedKeygrip = null;
            const string customKeygrip = "0000000000000000000000000000000000000001";
            GpgAgentPresetter presetter = CreatePresetter(
                delegate
                {
                    return new List<PresetEntry>
                    {
                        new PresetEntry(GpgAgentPresetter.TargetTitle, ValidSigningKeyId, customKeygrip, "test-passphrase")
                    };
                },
                true,
                ValidConfig,
                delegate(string executablePath, string keygrip, string passphrase)
                {
                    capturedKeygrip = keygrip;
                    return new PresetProcessResult(0, string.Empty, string.Empty);
                });

            PresetResult result = presetter.Preset();

            AssertTrue(result.Succeeded, "Expected custom keygrip to be accepted.");
            AssertEqual(customKeygrip, capturedKeygrip, "Custom keygrip should be passed to gpg-preset-passphrase.");
        }

        private static void InvalidKeygripFailsBeforeProcessExecution()
        {
            bool processRun = false;
            GpgAgentPresetter presetter = CreatePresetter(
                delegate
                {
                    return new List<PresetEntry>
                    {
                        new PresetEntry(GpgAgentPresetter.TargetTitle, ValidSigningKeyId, "not-a-keygrip", "test-passphrase")
                    };
                },
                true,
                ValidConfig,
                delegate(string executablePath, string keygrip, string passphrase)
                {
                    processRun = true;
                    return new PresetProcessResult(0, string.Empty, string.Empty);
                });

            PresetResult result = presetter.Preset();

            AssertFalse(result.Succeeded, "Expected invalid keygrip to fail.");
            AssertContains(result.Message, "40-character hexadecimal GnuPG keygrip", "Failure should explain the keygrip format.");
            AssertFalse(processRun, "Process should not run for an invalid keygrip.");
        }

        private static GpgAgentPresetter CreatePresetter(
            Func<IList<PresetEntry>> entryProvider,
            bool presetExecutableExists,
            string configText,
            PresetProcessRunner processRunner)
        {
            return new GpgAgentPresetter(
                entryProvider,
                GpgAgentPresetter.DefaultPresetExecutablePath,
                ConfigPath,
                delegate(string path)
                {
                    if (path == ConfigPath)
                    {
                        return configText != null;
                    }

                    if (path == GpgAgentPresetter.DefaultPresetExecutablePath)
                    {
                        return presetExecutableExists;
                    }

                    return false;
                },
                delegate(string path)
                {
                    if (path != ConfigPath)
                    {
                        throw new InvalidOperationException("Unexpected read path: " + path);
                    }

                    return configText;
                },
                processRunner);
        }

        private static List<PresetEntry> ValidEntries(string passphrase)
        {
            return new List<PresetEntry> { ValidEntry(passphrase) };
        }

        private static PresetEntry ValidEntry(string passphrase)
        {
            return new PresetEntry(
                GpgAgentPresetter.TargetTitle,
                ValidSigningKeyId,
                ValidKeygrip,
                passphrase);
        }

        private static void Run(string name, Action test)
        {
            ++testCount;
            try
            {
                test();
            }
            catch (Exception ex)
            {
                Failures.Add("FAIL " + name + ": " + ex.Message);
            }
        }

        private static void AssertTrue(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void AssertFalse(bool condition, string message)
        {
            if (condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void AssertEqual(string expected, string actual, string message)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(message + " Expected '" + expected + "', got '" + actual + "'.");
            }
        }

        private static void AssertContains(string actual, string expectedSubstring, string message)
        {
            if (actual == null || actual.IndexOf(expectedSubstring, StringComparison.Ordinal) < 0)
            {
                throw new InvalidOperationException(
                    message + " Expected substring '" + expectedSubstring + "' in '" + actual + "'.");
            }
        }
    }
}
