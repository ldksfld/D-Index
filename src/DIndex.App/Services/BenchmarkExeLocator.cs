using System.IO;

namespace DIndex.App.Services;

public static class BenchmarkExeLocator
{
    public static string? Find()
    {
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string? exeDir = TryGetExeDirectory();
        var candidates = BuildCandidates(baseDir, exeDir);

        foreach (var c in candidates)
        {
            try
            {
                string full = Path.GetFullPath(c);
                if (File.Exists(full))
                    return full;
            }
            catch (ArgumentException) { }
            catch (PathTooLongException) { }
            catch (NotSupportedException) { }
        }

        return null;
    }

    private static string? TryGetExeDirectory()
    {
        try
        {
            string? exePath = Environment.ProcessPath;
            return string.IsNullOrEmpty(exePath) ? null : Path.GetDirectoryName(exePath);
        }
        catch (PlatformNotSupportedException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static List<string> BuildCandidates(string baseDir, string? exeDir)
    {
        var list = new List<string>();

        if (exeDir != null)
        {
            list.Add(Path.Combine(exeDir, "DIndex.Benchmarks.exe"));
            list.Add(Path.Combine(exeDir, "..", "src", "DIndex.Benchmarks", "bin", "Release", "net9.0", "DIndex.Benchmarks.exe"));
            list.Add(Path.Combine(exeDir, "..", "src", "DIndex.Benchmarks", "bin", "Debug", "net9.0", "DIndex.Benchmarks.exe"));
        }

        list.Add(Path.Combine(baseDir, "DIndex.Benchmarks.exe"));
        list.Add(Path.Combine(baseDir, "..", "..", "..", "..", "DIndex.Benchmarks", "bin", "Release", "net9.0", "DIndex.Benchmarks.exe"));
        list.Add(Path.Combine(baseDir, "..", "..", "..", "..", "DIndex.Benchmarks", "bin", "Debug", "net9.0", "DIndex.Benchmarks.exe"));
        list.Add(Path.Combine(baseDir, "..", "..", "..", "..", "..", "DIndex.Benchmarks", "bin", "Release", "net9.0", "DIndex.Benchmarks.exe"));
        list.Add(Path.Combine(baseDir, "..", "..", "..", "..", "..", "DIndex.Benchmarks", "bin", "Debug", "net9.0", "DIndex.Benchmarks.exe"));
        list.Add(Path.Combine(baseDir, "..", "..", "..", "DIndex.Benchmarks", "bin", "Release", "net9.0", "DIndex.Benchmarks.exe"));
        list.Add(Path.Combine(baseDir, "..", "..", "..", "DIndex.Benchmarks", "bin", "Debug", "net9.0", "DIndex.Benchmarks.exe"));
        list.Add(Path.Combine(baseDir, "..", "src", "DIndex.Benchmarks", "bin", "Release", "net9.0", "DIndex.Benchmarks.exe"));

        return list;
    }
}
