using System;

namespace VeterinaryClinic.Infrastructure;

public sealed class ClinicTimeZone
{
    private readonly TimeZoneInfo _timeZone;

    public ClinicTimeZone()
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(
                "Europe/Sofia",
                out var timeZone)
            && !TimeZoneInfo.TryFindSystemTimeZoneById(
                "FLE Standard Time",
                out timeZone))
        {
            throw new InvalidOperationException(
                "Часовата зона на клиниката не е налична.");
        }

        _timeZone = timeZone!;
    }

    public DateTime ToLocal(DateTimeOffset utcValue)
    {
        return TimeZoneInfo.ConvertTime(
            utcValue,
            _timeZone).DateTime;
    }

    public bool TryToUtc(
        DateTime localValue,
        out DateTimeOffset utcValue,
        out string? error)
    {
        utcValue = default;
        error = null;

        var localTime = DateTime.SpecifyKind(
            localValue,
            DateTimeKind.Unspecified);

        if (_timeZone.IsInvalidTime(localTime))
        {
            error =
                "Този местен час не съществува заради преминаването към лятно часово време. Избери друг час.";

            return false;
        }

        if (_timeZone.IsAmbiguousTime(localTime))
        {
            error =
                "Този местен час се среща два пъти при връщането към зимно часово време. Избери еднозначен начален или краен час.";

            return false;
        }

        var utcDateTime = TimeZoneInfo.ConvertTimeToUtc(
            localTime,
            _timeZone);

        if (utcDateTime == DateTime.MinValue
            || utcDateTime == DateTime.MaxValue)
        {
            error = "Избери дата и час в поддържания диапазон.";

            return false;
        }

        utcValue = new DateTimeOffset(
            utcDateTime,
            TimeSpan.Zero);

        return true;
    }
}