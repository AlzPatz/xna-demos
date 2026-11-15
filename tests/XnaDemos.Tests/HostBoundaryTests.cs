using System.Text.RegularExpressions;

namespace XnaDemos.Tests;

/// <summary>
/// Only src/XnaDemos/Host/ and src/XnaDemos/Program.cs may use the graphics or audio library's
/// namespaces. Matches using directives and qualified names, not the bare word in prose (the About
/// page says it was ported to Yak2D).
/// </summary>
public class HostBoundaryTests
{
    private static readonly Regex UsingDirective = new(@"\busing\s+(static\s+)?(global::)?(Yak2D|MiniAudioEx)\b");
    private static readonly Regex QualifiedName = new(@"\b(global::)?(Yak2D|MiniAudioEx)\.[A-Za-z]");

    internal static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "XnaDemos.slnx")))
            dir = dir.Parent;
        Assert.True(dir != null, $"No XnaDemos.slnx above {AppContext.BaseDirectory}");
        return dir!.FullName;
    }

    private static bool IsUnder(string relative, string folder) =>
        relative.StartsWith(folder + "/", StringComparison.Ordinal);

    private static List<string> SourceFiles(string root)
    {
        var src = Path.Combine(root, "src");
        return Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(root, f).Replace('\\', '/'))
            .Where(r => !r.Split('/').Any(seg => seg is "bin" or "obj"))
            .ToList();
    }

    private static bool Matches(string line) => UsingDirective.IsMatch(line) || QualifiedName.IsMatch(line);

    [Fact]
    public void OnlyHostAndProgramUseYak2DOrMiniAudioEx()
    {
        var root = RepoRoot();
        var offenders = new List<string>();
        foreach (var rel in SourceFiles(root))
        {
            if (IsUnder(rel, "src/XnaDemos/Host") || rel == "src/XnaDemos/Program.cs") continue;
            var lines = File.ReadAllLines(Path.Combine(root, rel));
            for (int i = 0; i < lines.Length; i++)
            {
                if (Matches(lines[i])) offenders.Add($"{rel}:{i + 1}: {lines[i].Trim()}");
            }
        }
        Assert.True(offenders.Count == 0, "Library namespaces outside Host/:\n" + string.Join("\n", offenders));
    }

    [Fact]
    public void ScanSeesFrameworkAndHostFiles()
    {
        // Guards against the scan silently finding nothing (wrong root, wrong glob).
        var files = SourceFiles(RepoRoot());
        Assert.Contains("src/XnaDemos/Framework/DrawRecorder.cs", files);
        Assert.Contains("src/XnaDemos/Demos/About/AboutDemo.cs", files);
        Assert.Contains("src/XnaDemos/Host/YakHost.cs", files);
    }

    [Fact]
    public void PatternCatchesNamespaceUseButNotProse()
    {
        // The rule itself, and the Host files really do use the libraries (so the pattern is live).
        Assert.True(Matches("using Yak2D;"));
        Assert.True(Matches("using static global::MiniAudioEx.Core.StandardAPI.AudioContext;"));
        Assert.True(Matches("    var c = Yak2D.Colour.White;"));
        Assert.True(Matches("x = global::MiniAudioEx.Core.StandardAPI.AudioContext.Update();"));
        Assert.False(Matches("\"Ported from XNA to Yak2D in 2026\","));
        Assert.False(Matches("// the host library (Yak2D) draws this"));

        var root = RepoRoot();
        Assert.Contains(File.ReadAllLines(Path.Combine(root, "src/XnaDemos/Host/YakHost.cs")), l => Matches(l));
        Assert.Contains(File.ReadAllLines(Path.Combine(root, "src/XnaDemos/Host/MiniAudioSoundBackend.cs")), l => Matches(l));
    }
}

public class AddingADemoDocTests
{
    [Fact]
    public void GuideExistsAndCarriesTheSharedFilesRule()
    {
        var path = Path.Combine(HostBoundaryTests.RepoRoot(), "docs", "ADDING_A_DEMO.md");
        Assert.True(File.Exists(path), path);
        var text = File.ReadAllText(path);
        Assert.Contains("never edit shared files", text);
        Assert.Contains("never edit shared files; if you must, say why in the commit", text);
        foreach (var topic in new[] { "src/XnaDemos/Demos/", "tests/XnaDemos.Tests/", "[Demo(", "InputFrame", "Textures.Get", "Sound.Load", "DrawRecorder" })
            Assert.Contains(topic, text);
    }
}
