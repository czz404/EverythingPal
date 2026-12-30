// EverythingPal - Everything search for PowerToys Command Palette.
// SPDX-License-Identifier: MIT

namespace EverythingPal.Core;

public enum FallbackQueryDecision
{
    /// <summary>Another row callback already handled this query, or the query is still in flight.</summary>
    None,
    /// <summary>The query became empty and the rows should be cleared.</summary>
    Clear,
    /// <summary>Start a new search generation for this query.</summary>
    Start,
}

/// <summary>
/// Decides which home-fallback UpdateQuery callbacks start a new search.
///
/// CmdPal calls UpdateQuery once per fallback row for one host query batch, and can also call it
/// again after a provider reload with the same query (which our own RaiseItemsChanged can trigger).
/// Those duplicates share one query generation. A later identical query must be allowed to search
/// again, because the host skips empty queries and keeps showing the previous rows while the
/// search box is cleared; a re-pasted query therefore cannot rely on a clear callback to reset
/// the plugin. The caller supplies a monotonic millisecond clock so this stays pure and testable.
/// </summary>
public sealed class FallbackQueryTracker
{
    /// <summary>Row callbacks from one host batch arrive within this window.</summary>
    public const long BatchWindowMs = 250;

    /// <summary>After RaiseItemsChanged, ignore the host's same-query reload callbacks.</summary>
    public const long ReloadSuppressionMs = 750;

    private string _query = string.Empty;
    private long _generation;
    private bool _inFlight;
    private long _lastAcceptedAt;
    private long _suppressSameUntil;

    public FallbackQueryDecision Accept(string? rawQuery, long nowMs, out string normalized, out long generation)
    {
        normalized = QueryNormalizer.Normalize(rawQuery);
        generation = _generation;

        if (string.Equals(normalized, _query, StringComparison.Ordinal))
        {
            if (normalized.Length == 0)
            {
                return FallbackQueryDecision.None;
            }

            if (_inFlight
                || nowMs < _lastAcceptedAt + BatchWindowMs
                || nowMs < _suppressSameUntil)
            {
                return FallbackQueryDecision.None;
            }
        }

        _generation++;
        generation = _generation;
        _query = normalized;
        _lastAcceptedAt = nowMs;
        _suppressSameUntil = 0;

        if (normalized.Length == 0)
        {
            _inFlight = false;
            return FallbackQueryDecision.Clear;
        }

        _inFlight = true;
        return FallbackQueryDecision.Start;
    }

    /// <summary>True when no newer query has been accepted since <paramref name="generation"/>.</summary>
    public bool IsCurrent(long generation) => generation == _generation;

    /// <summary>Marks a current generation as settled so a later identical query can search again.</summary>
    public bool Complete(long generation)
    {
        if (generation != _generation)
        {
            return false;
        }

        _inFlight = false;
        return true;
    }

    /// <summary>Suppresses same-query callbacks caused by the host reloading providers.</summary>
    public bool SuppressSameQuery(long generation, long nowMs)
    {
        if (generation != _generation)
        {
            return false;
        }

        _suppressSameUntil = nowMs + ReloadSuppressionMs;
        return true;
    }

    public bool IsInFlight => _inFlight;

    /// <summary>Prevents every older generation from publishing after disposal.</summary>
    public void Invalidate()
    {
        _generation++;
        _query = string.Empty;
        _inFlight = false;
        _lastAcceptedAt = 0;
        _suppressSameUntil = 0;
    }
}
