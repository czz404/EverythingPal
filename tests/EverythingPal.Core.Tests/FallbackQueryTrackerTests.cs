// EverythingPal - Everything search for PowerToys Command Palette.
// SPDX-License-Identifier: MIT

using EverythingPal.Core;
using Xunit;

namespace EverythingPal.Core.Tests;

public class FallbackQueryTrackerTests
{
    [Fact]
    public void First_query_starts_a_new_generation()
    {
        var tracker = new FallbackQueryTracker();

        var decision = tracker.Accept("sample", 1000, out var normalized, out var generation);

        Assert.Equal(FallbackQueryDecision.Start, decision);
        Assert.Equal("sample", normalized);
        Assert.Equal(1, generation);
        Assert.True(tracker.IsInFlight);
        Assert.True(tracker.IsCurrent(generation));
    }

    [Fact]
    public void Duplicate_callbacks_from_one_batch_share_the_first_generation()
    {
        var tracker = new FallbackQueryTracker();
        var first = tracker.Accept("sample", 1000, out _, out var generation);

        var duplicate = tracker.Accept("  sample  ", 1030, out _, out var duplicateGeneration);

        Assert.Equal(FallbackQueryDecision.Start, first);
        Assert.Equal(FallbackQueryDecision.None, duplicate);
        Assert.Equal(generation, duplicateGeneration);
    }

    [Fact]
    public void Duplicate_after_a_fast_completion_still_stays_inside_the_batch_window()
    {
        var tracker = new FallbackQueryTracker();
        tracker.Accept("sample", 1000, out _, out var generation);
        Assert.True(tracker.Complete(generation));

        var duplicate = tracker.Accept("sample", 1050, out _, out _);

        Assert.Equal(FallbackQueryDecision.None, duplicate);
    }

    [Fact]
    public void Repasting_the_same_query_after_clearing_searches_again()
    {
        var tracker = new FallbackQueryTracker();
        tracker.Accept("sample", 1000, out _, out var firstGeneration);
        Assert.True(tracker.Complete(firstGeneration));

        // The host skips an empty query, so no Clear callback reaches the plugin.
        var repaste = tracker.Accept("sample", 2200, out _, out var secondGeneration);

        Assert.Equal(FallbackQueryDecision.Start, repaste);
        Assert.True(secondGeneration > firstGeneration);
        Assert.True(tracker.IsInFlight);
        Assert.False(tracker.IsCurrent(firstGeneration));
    }

    [Fact]
    public void Same_query_while_previous_search_is_in_flight_is_ignored()
    {
        var tracker = new FallbackQueryTracker();
        tracker.Accept("sample", 1000, out _, out _);

        var duplicate = tracker.Accept("sample", 5000, out _, out _);

        Assert.Equal(FallbackQueryDecision.None, duplicate);
    }

    [Fact]
    public void Same_query_after_provider_reload_is_suppressed_then_allowed_later()
    {
        var tracker = new FallbackQueryTracker();
        tracker.Accept("sample", 1000, out _, out var generation);
        tracker.Complete(generation);

        Assert.True(tracker.SuppressSameQuery(generation, 2000));
        Assert.Equal(FallbackQueryDecision.None, tracker.Accept("sample", 2100, out _, out _));
        Assert.Equal(FallbackQueryDecision.None, tracker.Accept("sample", 2749, out _, out _));
        Assert.Equal(FallbackQueryDecision.Start, tracker.Accept("sample", 2751, out _, out _));
    }

    [Fact]
    public void A_different_query_starts_even_inside_the_batch_window()
    {
        var tracker = new FallbackQueryTracker();
        tracker.Accept("sample", 1000, out _, out var firstGeneration);

        var decision = tracker.Accept("sample2", 1010, out var normalized, out var secondGeneration);

        Assert.Equal(FallbackQueryDecision.Start, decision);
        Assert.Equal("sample2", normalized);
        Assert.True(secondGeneration > firstGeneration);
    }

    [Fact]
    public void Empty_query_clears_followed_by_a_repeated_empty_query_being_ignored()
    {
        var tracker = new FallbackQueryTracker();
        tracker.Accept("sample", 1000, out _, out _);

        var clear = tracker.Accept("   ", 1100, out var normalized, out _);
        var repeated = tracker.Accept(string.Empty, 1200, out _, out _);

        Assert.Equal(FallbackQueryDecision.Clear, clear);
        Assert.Equal(string.Empty, normalized);
        Assert.Equal(FallbackQueryDecision.None, repeated);
        Assert.False(tracker.IsInFlight);
    }

    [Fact]
    public void Clearing_then_pasting_the_previous_query_starts_again()
    {
        var tracker = new FallbackQueryTracker();
        tracker.Accept("sample", 1000, out _, out var firstGeneration);
        tracker.Complete(firstGeneration);
        tracker.Accept(string.Empty, 1200, out _, out _);

        var decision = tracker.Accept("sample", 1250, out _, out var secondGeneration);

        Assert.Equal(FallbackQueryDecision.Start, decision);
        Assert.True(secondGeneration > firstGeneration);
    }

    [Fact]
    public void A_stale_generation_cannot_complete_suppress_or_invalidate_the_current_one()
    {
        var tracker = new FallbackQueryTracker();
        tracker.Accept("old", 1000, out _, out var oldGeneration);
        tracker.Accept("new", 1010, out _, out var newGeneration);

        Assert.False(tracker.IsCurrent(oldGeneration));
        Assert.False(tracker.Complete(oldGeneration));
        Assert.False(tracker.SuppressSameQuery(oldGeneration, 2000));
        Assert.True(tracker.Complete(newGeneration));

        tracker.Invalidate();
        Assert.False(tracker.IsCurrent(newGeneration));
        Assert.Equal(2, newGeneration);
    }
}
