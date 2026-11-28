// ============================================================
// Title:       GitHooksSetup
// Version:     1.0
// Written by:  Ashar
// Description: Version tracking. When the project opens in Unity,
//              points this repo's git hooks at the shared .githooks
//              folder (git config core.hooksPath .githooks), so the
//              pre-commit hook bumps Assets/Resources/Version.txt on
//              every commit for everyone. Only changes this repo's
//              local git settings. Editor only, nothing to set up.
// ============================================================

using System.Diagnostics;
using System.IO;
using UnityEditor;

[InitializeOnLoad]
static class GitHooksSetup
{
    const string HooksPath = ".githooks";

    static GitHooksSetup()
    {
        if (!Directory.Exists(HooksPath))
            return;

        string current = Git("config --get core.hooksPath");
        if (current == null || current.Trim() == HooksPath)
            return;   // git missing, or already set

        Git("config core.hooksPath " + HooksPath);
        UnityEngine.Debug.Log("Version tracking: git hooks switched on (core.hooksPath = .githooks). Every commit now bumps Assets/Resources/Version.txt.");
    }

    // runs git in the project folder, null if git isn't installed
    static string Git(string args)
    {
        try
        {
            ProcessStartInfo info = new ProcessStartInfo("git", args)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using (Process p = Process.Start(info))
            {
                string output = p.StandardOutput.ReadToEnd();
                p.WaitForExit(5000);
                return output;
            }
        }
        catch (System.Exception)
        {
            return null;
        }
    }
}
