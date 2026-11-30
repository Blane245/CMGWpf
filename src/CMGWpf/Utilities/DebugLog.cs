using CMGWpf.Properties;
using System.Diagnostics;

namespace CMGWpf.Utilities
{
    public static class DebugLog
    {
        // Set to true to enable debug output from PlayEngine, false to disable
        private static readonly bool EnableDebugOutput = Settings.Default.EnableDebugOutput;

        /// <summary>
        /// Conditional debug output - only writes when EnableDebugOutput is true
        /// </summary>
        public static void Write(string message)
        {
            if (EnableDebugOutput)
            {
                Debug.WriteLine(message);
            }
        }

    }
}
