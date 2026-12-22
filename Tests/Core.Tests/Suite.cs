using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Aetherdrift.Core;

/// <summary>One group of tests. Groups run beside each other; the tests in one run in order.</summary>
sealed class Suite
{
    readonly List<string> lines = new List<string>();
    public int Failed { get; private set; }
    public int Passed { get; private set; }
    public IEnumerable<string> Lines => lines;

    public void Test(string name, Action body)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        try { body(); Passed++; lines.Add($"ok    {name}{Slow(clock)}"); }
        catch (Exception e) { Failed++; lines.Add("FAIL  " + name + ": " + (e is Wrong ? e.Message : e.ToString())); }
    }
    static string Slow(System.Diagnostics.Stopwatch c) => c.ElapsedMilliseconds < 1000 ? "" : $"  ({c.ElapsedMilliseconds / 1000.0:F1} s)";

    public void Print(string text) => lines.Add(text);

    public sealed class Wrong : Exception { public Wrong(string m) : base(m) { } }
    public static void True(bool ok, string why) { if (!ok) throw new Wrong(why); }
    public static void Eq<T>(T want, T got, string what) { if (!Equals(want, got)) throw new Wrong($"{what}: want {want}, got {got}"); }
}

static class Files
{
    public static string Find(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, relative))) dir = dir.Parent;
        if (dir == null) throw new FileNotFoundException(relative);
        return Path.Combine(dir.FullName, relative);
    }

    /// <summary>voice-lines.csv with its [delivery tags] removed.</summary>
    public static Dictionary<string, (string speaker, string text)> VoiceLines()
    {
        var lines = new Dictionary<string, (string, string)>();
        foreach (var row in File.ReadLines(Find("Story/voice-lines.csv")).Skip(1))
        {
            var f = row.Split(',', 4); string t = f[3];
            if (t.StartsWith("\"")) t = t.Substring(1, t.Length - 2).Replace("\"\"", "\"");
            lines[f[0]] = (f[1], Regex.Replace(Regex.Replace(t, @"\[[^\]]*\]", ""), @"\s+", " ").Trim());
        }
        return lines;
    }
}

static class Json
{
    static readonly JsonSerializerOptions Options = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };
    public static string Of<T>(T value) => JsonSerializer.Serialize(value, Options);
    public static T To<T>(string text) => JsonSerializer.Deserialize<T>(text, Options);
    public static T Copy<T>(T value) => To<T>(Of(value));
}
