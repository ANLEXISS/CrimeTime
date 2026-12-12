using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrimeTime.Simulation;

public sealed record WorldTraceLine(
    string Kind,
    int TotalMinute,
    string ClockLabel,
    long? GlobalSequence,
    WorldEvent? Event,
    WorldRunSnapshot? Snapshot);

public sealed record WorldTraceHeader(
    string Kind,
    int Seed,
    int StartMinute,
    int DurationMinutes,
    int TickSnapshotIntervalMinutes,
    int ReportIntervalMinutes);

public sealed record WorldTraceResult(string Path, int Lines, int Events, int Snapshots, int FinalMinute);

public static class WorldSimulationTrace
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        Converters = { new JsonStringEnumConverter() }
    };

    public static WorldTraceResult RunAndWrite(WorldAutonomousRunner runner, int minutes, string path, int reportEveryMinutes = 60)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Le chemin du journal est vide.", nameof(path));
        if (minutes < 0) throw new ArgumentOutOfRangeException(nameof(minutes));
        if (reportEveryMinutes <= 0) throw new ArgumentOutOfRangeException(nameof(reportEveryMinutes));

        string fullPath = Path.GetFullPath(path);
        string? directory = Path.GetDirectoryName(fullPath);
        if (directory is not null) Directory.CreateDirectory(directory);

        int lines = 0;
        int snapshots = 0;
        int events = 0;
        long cursor = runner.Runtime.Events.Events.Select(item => item.GlobalSequence).DefaultIfEmpty().Max();
        using StreamWriter writer = new(fullPath, false);
        Write(writer, new WorldTraceHeader("header", runner.Runtime.Variability.Seed, runner.Runtime.Clock.TotalMinutes, minutes, 1, reportEveryMinutes));
        lines++;

        for (int minute = 1; minute <= minutes; minute++)
        {
            runner.Runtime.Tick();
            IReadOnlyList<string> errors = runner.ValidateState();
            if (errors.Count > 0) throw new InvalidOperationException($"Invariant(s) du monde violé(s) : {string.Join(" | ", errors.Take(5))}");
            foreach (StoredWorldEvent stored in runner.Runtime.Events.Since(cursor))
            {
                Write(writer, new WorldTraceLine("event", runner.Runtime.Clock.TotalMinutes, runner.Runtime.Clock.FormatTime(), stored.GlobalSequence, stored.Event, null));
                cursor = stored.GlobalSequence;
                lines++;
                events++;
            }

            WorldRunSnapshot snapshot = runner.Capture();
            Write(writer, new WorldTraceLine("tick", snapshot.TotalMinute, snapshot.ClockLabel, null, null, snapshot));
            lines++;
            snapshots++;
        }

        writer.Flush();
        return new WorldTraceResult(fullPath, lines, events, snapshots, runner.Runtime.Clock.TotalMinutes);
    }

    private static void Write<T>(StreamWriter writer, T value)
        => writer.WriteLine(JsonSerializer.Serialize(value, JsonOptions));
}
