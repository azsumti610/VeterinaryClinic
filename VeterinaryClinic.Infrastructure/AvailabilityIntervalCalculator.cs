using System;
using System.Collections.Generic;
using System.Linq;

namespace VeterinaryClinic.Infrastructure;

internal static class AvailabilityIntervalCalculator
{
    public static IReadOnlyList<AvailabilityInterval> Merge(
        IEnumerable<AvailabilityInterval> intervals)
    {
        ArgumentNullException.ThrowIfNull(intervals);

        var sorted = intervals
            .OrderBy(interval => interval.StartUtc)
            .ThenBy(interval => interval.EndUtc)
            .ToList();

        var result = new List<AvailabilityInterval>();

        foreach (var interval in sorted)
        {
            if (result.Count == 0)
            {
                result.Add(interval);
                continue;
            }

            var last = result[^1];

            if (interval.StartUtc > last.EndUtc)
            {
                result.Add(interval);
                continue;
            }

            if (interval.EndUtc > last.EndUtc)
            {
                result[^1] = new AvailabilityInterval(
                    last.StartUtc,
                    interval.EndUtc);
            }
        }

        return result;
    }

    public static IReadOnlyList<AvailabilityInterval> Intersect(
        IEnumerable<AvailabilityInterval> first,
        IEnumerable<AvailabilityInterval> second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        var left = Merge(first);
        var right = Merge(second);

        var result = new List<AvailabilityInterval>();

        var leftIndex = 0;
        var rightIndex = 0;

        while (leftIndex < left.Count
               && rightIndex < right.Count)
        {
            var leftInterval = left[leftIndex];
            var rightInterval = right[rightIndex];

            var start = leftInterval.StartUtc > rightInterval.StartUtc
                ? leftInterval.StartUtc
                : rightInterval.StartUtc;

            var end = leftInterval.EndUtc < rightInterval.EndUtc
                ? leftInterval.EndUtc
                : rightInterval.EndUtc;

            if (start < end)
            {
                result.Add(new AvailabilityInterval(start, end));
            }

            if (leftInterval.EndUtc <= rightInterval.EndUtc)
            {
                leftIndex++;
            }
            else
            {
                rightIndex++;
            }
        }

        return Merge(result);
    }

    public static IReadOnlyList<AvailabilityInterval> Subtract(
        IEnumerable<AvailabilityInterval> available,
        IEnumerable<AvailabilityInterval> unavailable)
    {
        ArgumentNullException.ThrowIfNull(available);
        ArgumentNullException.ThrowIfNull(unavailable);

        var availableIntervals = Merge(available);
        var blockedIntervals = Merge(unavailable);

        var result = new List<AvailabilityInterval>();

        foreach (var interval in availableIntervals)
        {
            var cursor = interval.StartUtc;

            foreach (var blocked in blockedIntervals)
            {
                if (blocked.EndUtc <= cursor)
                {
                    continue;
                }

                if (blocked.StartUtc >= interval.EndUtc)
                {
                    break;
                }

                if (blocked.StartUtc > cursor)
                {
                    result.Add(new AvailabilityInterval(
                        cursor,
                        blocked.StartUtc));
                }

                if (blocked.EndUtc > cursor)
                {
                    cursor = blocked.EndUtc;
                }

                if (cursor >= interval.EndUtc)
                {
                    break;
                }
            }

            if (cursor < interval.EndUtc)
            {
                result.Add(new AvailabilityInterval(
                    cursor,
                    interval.EndUtc));
            }
        }

        return result;
    }
}