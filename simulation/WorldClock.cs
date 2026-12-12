namespace CrimeTime.Simulation;

public sealed class WorldClock
{
    private int _totalMinutes;
    private string _period = "Nuit";

    public int Day => _totalMinutes / 1440 + 1;
    public int MinuteOfDay => _totalMinutes % 1440;
    public int Hour => MinuteOfDay / 60;
    public int Minute => MinuteOfDay % 60;
    public int TotalMinutes => _totalMinutes;
    public WeekdayMask Weekday => (WeekdayMask)(1 << ((_totalMinutes / 1440) % 7));
    public string Period => _period;
    public event Action<string>? PeriodChanged;

    public void Advance(int minutes)
    {
        if (minutes < 0) throw new ArgumentOutOfRangeException(nameof(minutes));
        for (int i = 0; i < minutes; i++)
        {
            _totalMinutes++;
            string nextPeriod = GetPeriod(Hour);
            if (nextPeriod != _period)
            {
                _period = nextPeriod;
                PeriodChanged?.Invoke(_period);
            }
        }
    }

    public void RestoreTotalMinutes(int totalMinutes)
    {
        if (totalMinutes < 0) throw new ArgumentOutOfRangeException(nameof(totalMinutes));
        _totalMinutes = totalMinutes;
        _period = GetPeriod(Hour);
    }

    public string FormatTime() => $"J{Day} {Hour:00}h{Minute:00}";

    private static string GetPeriod(int hour) => hour switch
    {
        >= 6 and < 12 => "Matin",
        >= 12 and < 18 => "Après-midi",
        >= 18 and < 23 => "Soir",
        _ => "Nuit"
    };
}
