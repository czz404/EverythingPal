// EverythingPal - Everything search for PowerToys Command Palette.
// SPDX-License-Identifier: MIT

using EverythingPal.Commands;
using EverythingPal.Core;
using EverythingPal.Localization;
using EverythingPal.Services;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace EverythingPal;

/// <summary>
/// Coordinates the home-search fallback rows.
///
/// CmdPal's fallback model is one row per fallback command, so we register one
/// <see cref="EverythingFallbackItem"/> per row and distribute the top N results across them.
/// That also means the CmdPal "回退命令" settings list shows N entries; each item therefore has a
/// distinct <see cref="FallbackCommandItem.DisplayTitle"/> ("第 1/2/3 行") while the persisted IDs
/// stay stable, so existing fallback settings keep working. One host query batch calls
/// UpdateQuery once per row; those callbacks share one generation, while a later identical query
/// starts a fresh search so cleared-and-retyped queries do not reuse stale rows.
/// </summary>
internal sealed partial class EverythingFallbackGroup : IDisposable
{
    // Keep the home path short: 50 ms debounce (still coalesces keystrokes) + one es.exe call
    // (~40 ms warm). CmdPal's 200 ms FallbackItemSlowTimeout only decides when to spawn additional
    // workers for a slow synchronous UpdateQuery call; it is not a validity window for async
    // results. The main search page keeps its own, longer, 150 ms debounce.
    private const int DebounceMilliseconds = 50;
    private readonly EverythingFallbackItem[] _items;
    private readonly EverythingPalPage _resultsPage = new();
    private readonly Action? _notifyItemsChanged;
    private readonly object _stateGate = new();
    private readonly object _rowGate = new();
    private readonly FallbackQueryTracker _tracker = new();
    private CancellationTokenSource? _cts;
    private bool _disposed;

    public EverythingFallbackGroup(int rowCount, Action? notifyItemsChanged = null)
    {
        rowCount = Math.Clamp(rowCount, 1, 5);
        _items = Enumerable.Range(0, rowCount).Select(index => new EverythingFallbackItem(this, index, rowCount)).ToArray();
        _notifyItemsChanged = notifyItemsChanged;
    }

    public IFallbackCommandItem[] Items => _items;

    /// <summary>The full result page a home row opens when it represents more than one match.</summary>
    internal EverythingPalPage ResultsPage => _resultsPage;

    internal void OnUpdateQuery(string? query)
    {
        var now = Environment.TickCount64;
        FallbackQueryDecision decision;
        string normalized;
        long generation;
        CancellationTokenSource? oldCts;
        CancellationTokenSource? newCts = null;
        CancellationToken token = default;

        lock (_stateGate)
        {
            if (_disposed)
            {
                return;
            }

            decision = _tracker.Accept(query, now, out normalized, out generation);
            if (decision == FallbackQueryDecision.None)
            {
                return;
            }

            oldCts = _cts;
            _cts = null;
            if (decision == FallbackQueryDecision.Start)
            {
                newCts = new CancellationTokenSource();
                _cts = newCts;
                token = newCts.Token;
            }
        }

        oldCts?.Cancel();
        oldCts?.Dispose();

        if (decision == FallbackQueryDecision.Clear)
        {
            lock (_rowGate)
            {
                if (!IsCurrent(generation))
                {
                    return;
                }

                foreach (var item in _items)
                {
                    item.Clear();
                }

                _resultsPage.ClearPendingSearch();
            }

            return;
        }

        // CmdPal refreshes the home list only when it sees a fallback Title change during the
        // synchronous UpdateQuery call. Our ES query completes later, so publish a pending title
        // now: this guarantees the host refresh and makes every row renderable before the first
        // result arrives. All row writes are serialized by _rowGate and the generation check keeps
        // a query that is already superseded from touching the rows.
        var pendingTitle = $"{normalized}\u2026";
        lock (_rowGate)
        {
            if (!IsCurrent(generation))
            {
                return;
            }

            foreach (var item in _items)
            {
                item.ShowPending(pendingTitle);
            }
        }

        _ = Task.Run(
            () => SearchAndDistributeAsync(normalized, generation, token),
            token);
    }

    private async Task SearchAndDistributeAsync(string query, long generation, CancellationToken token)
    {
        try
        {
            await Task.Delay(DebounceMilliseconds, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();

            var outcome = await EverythingSearch.SearchAsync(
                query,
                EverythingPalSettings.Instance.ToSearchOptions(maxResultsOverride: _items.Length + 1),
                token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            await DistributeAsync(outcome, query, generation, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer keystroke/query or disposed.
        }
        catch (Exception ex)
        {
            AppLog.Write($"EverythingFallbackGroup failed: {ex}");
            lock (_rowGate)
            {
                lock (_stateGate)
                {
                    if (!_disposed)
                    {
                        _tracker.Complete(generation);
                    }
                }
            }
        }
    }

    private async Task DistributeAsync(SearchOutcome outcome, string query, long generation, CancellationToken token)
    {
        AppLog.Write($"fallback result: {outcome.Status}, {outcome.Results.Count} item(s)");

        token.ThrowIfCancellationRequested();

        // A successful search with zero hits (or Core's NoResults) keeps one informative row instead
        // of blank rows: the query stays the title so CmdPal's live re-scoring keeps it, with the
        // localized "no results" status in the subtitle. (Older Core versions return Ok/0.)
        var status = outcome.Status == SearchStatus.Ok && outcome.Results.Count == 0
            ? SearchStatus.NoResults
            : outcome.Status;

        // The home query fetched one extra row: the extra row is only used to decide whether Enter
        // should open this item or the complete result page. Without it a 1-row home setting asked
        // ES for exactly one result and could never tell that a second match existed.
        var plan = status == SearchStatus.Ok
            ? FallbackResultPlan.Create(_items.Length, outcome.Results.Count)
            : default;

        var notify = false;
        List<(int Index, EverythingResult Result)>? iconJobs = null;

        // Publish every synchronous row/property change for this generation in one serialized
        // critical section. An older query that finishes late cannot pass IsCurrent(generation)
        // after a newer query has been accepted, so it cannot overwrite the new title, command,
        // context menu, icons, shared page, or row clearing. External callbacks (property change
        // notifications) are raised by these setters; no asynchronous wait happens while holding
        // _rowGate. The host's property-change handlers only read properties and return.
        lock (_rowGate)
        {
            token.ThrowIfCancellationRequested();
            if (!IsCurrent(generation))
            {
                return;
            }

            // The shared page may still hold the deferred initial query of the previous home search;
            // never let the next navigation open it with stale text.
            _resultsPage.ClearPendingSearch();

            if (status == SearchStatus.NoResults)
            {
                _items[0].ShowNoResults(query);
                ClearRowsFrom(1);
                notify = 1 < _items.Length;
            }
            else if (status != SearchStatus.Ok)
            {
                _items[0].ShowStatus(status, outcome.Error, query);
                ClearRowsFrom(1);
                notify = 1 < _items.Length;
            }
            else
            {
                // The shared full-result page is pre-filled once (not once per row) so pressing
                // Enter on an inline row that represents multiple matches opens the complete
                // list. The page only runs the full search when the host first requests its items.
                _resultsPage.SetSearchQuery(query);

                // Only clear rows the new result set will immediately overwrite, so a visible row
                // never flashes blank between the pending placeholder and the resolved result.
                ClearRowsFrom(plan.VisibleCount);

                iconJobs = new List<(int Index, EverythingResult Result)>(plan.VisibleCount);
                for (var i = 0; i < plan.VisibleCount; i++)
                {
                    var result = outcome.Results[i];
                    _items[i].ShowResultState(
                        result,
                        plan.HasMultipleMatches,
                        plan.HitFetchLimit,
                        outcome.Results.Count);
                    iconJobs.Add((i, result));
                }

                notify = plan.VisibleCount < _items.Length;
            }

            // Mark the generation settled only after every synchronous row write succeeded. A
            // duplicate callback within the same batch window is still ignored by the tracker; a
            // later identical query is allowed to search again (clear/re-paste stale-row fix).
            lock (_stateGate)
            {
                if (!_disposed)
                {
                    _tracker.Complete(generation);
                }
            }
        }

        // All rows were given a pending title synchronously (so the host rendered them), but this
        // query has fewer results: ask the host to re-read the fallback list so the cleared rows
        // disappear instead of lingering as blank rows. The host reload calls UpdateQuery again
        // with the same query; suppress those same-query callbacks briefly so that does not start
        // an endless search/reload loop. Default one-row setups never take this path.
        if (notify)
        {
            lock (_stateGate)
            {
                if (_disposed || !_tracker.SuppressSameQuery(generation, Environment.TickCount64))
                {
                    return;
                }
            }

            if (IsCurrent(generation))
            {
                _notifyItemsChanged?.Invoke();
            }
        }

        if (iconJobs is null || iconJobs.Count == 0)
        {
            return;
        }

        var tasks = new Task[iconJobs.Count];
        for (var i = 0; i < iconJobs.Count; i++)
        {
            tasks[i] = ResolveIconAsync(iconJobs[i].Index, iconJobs[i].Result, generation);
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    private async Task ResolveIconAsync(int index, EverythingResult result, long generation)
    {
        var icon = await ShellIconProvider.GetIconAsync(result.FullPath, result.IsFolder).ConfigureAwait(false);

        lock (_rowGate)
        {
            if (!IsCurrent(generation))
            {
                // A newer query owns the row; never overwrite its icon from this stale result.
                return;
            }

            _items[index].Icon = icon ?? (result.IsFolder ? Icons.Folder : Icons.File);
        }
    }

    private bool IsCurrent(long generation)
    {
        lock (_stateGate)
        {
            return !_disposed && _tracker.IsCurrent(generation);
        }
    }

    private void ClearRowsFrom(int startIndex)
    {
        for (var i = startIndex; i < _items.Length; i++)
        {
            _items[i].Clear();
        }
    }

    public void Dispose()
    {
        CancellationTokenSource? cts;
        lock (_stateGate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _tracker.Invalidate();
            cts = _cts;
            _cts = null;
        }

        cts?.Cancel();
        cts?.Dispose();

        // Wait for any synchronous row update that was already in progress before disposing the
        // shared page. Future stale tasks fail IsCurrent and never touch rows or the page.
        lock (_rowGate)
        {
        }

        _resultsPage.Dispose();
        GC.SuppressFinalize(this);
    }
}

/// <summary>One home-search row, showing the N-th Everything result.</summary>
internal sealed partial class EverythingFallbackItem(EverythingFallbackGroup group, int index, int totalRows)
    : FallbackCommandItem(
        new NoOpCommand { Id = "czz404.everythingpal.fallback" },
        Strings.FormatFallbackRowTitle(index + 1, totalRows),
        $"czz404.everythingpal.fallback.{index}")
{
    private static readonly IconInfo AppIcon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png");

    public override void UpdateQuery(string query) => group.OnUpdateQuery(query);

    private static NoOpCommand IdleCommand() => new() { Id = "czz404.everythingpal.fallback" };

    /// <summary>
    /// Synchronous placeholder shown while the debounced ES query runs. It keeps Title non-empty
    /// so CmdPal's home list refresh includes this row and can update it once results arrive.
    /// The old primary command is invalidated before the title changes.
    /// </summary>
    internal void ShowPending(string title)
    {
        Command = IdleCommand();
        MoreCommands = [];
        Title = title;
        Subtitle = string.Empty;
        Icon = AppIcon;
    }

    /// <summary>
    /// Publishes the synchronous part of one resolved result: title, subtitle, placeholder icon,
    /// primary command and context menu. The caller holds the group's row gate and has verified
    /// that this row still belongs to the current query generation. Icon extraction finishes
    /// later and is applied by the group only if the generation is still current.
    /// </summary>
    internal void ShowResultState(
        EverythingResult result,
        bool hasMultipleMatches,
        bool hitFetchLimit,
        int returnedCount)
    {
        // The first row announces what Enter will do. When ES returned exactly the extra row, the
        // real total is unknown (>= returnedCount), so only "more results" is truthful; otherwise
        // the exact count is safe.
        var note = index == 0 && hasMultipleMatches
            ? hitFetchLimit ? Strings.FallbackShowMoreResults : Strings.FormatResultCount(returnedCount)
            : string.Empty;

        // Invalidate the previous primary action before switching the row's identity. An observer
        // can never pair the new file's title with the old file's open command.
        Command = IdleCommand();
        MoreCommands = [];
        Title = result.Name;
        Subtitle = note.Length == 0
            ? result.Directory
            : result.Directory.Length == 0 ? note : $"{result.Directory} · {note}";
        Icon = result.IsFolder ? Icons.Folder : Icons.File;

        // A row that represents several matches opens the complete result page (the same query);
        // a single match keeps the convenient "open the file" primary action and offers the full
        // page in the context menu. Every row's "Open" always opens THAT row's file.
        var openItem = new OpenItemCommand(result.FullPath, result.IsFolder);
        if (hasMultipleMatches)
        {
            Command = group.ResultsPage;
            MoreCommands =
            [
                new CommandContextItem(openItem) { Title = Strings.OpenAction },
                new CommandContextItem(new RevealInExplorerCommand(result.FullPath, result.IsFolder)) { Title = Strings.RevealInExplorerAction },
                new CommandContextItem(new CopyItemPathCommand(result.FullPath)) { Title = Strings.CopyPathAction },
                new CommandContextItem(new OpenInEverythingCommand(result.FullPath)) { Title = Strings.LocateInEverythingAction },
            ];
        }
        else
        {
            Command = openItem;
            MoreCommands =
            [
                new CommandContextItem(group.ResultsPage) { Title = Strings.ShowAllResultsAction },
                new CommandContextItem(new RevealInExplorerCommand(result.FullPath, result.IsFolder)) { Title = Strings.RevealInExplorerAction },
                new CommandContextItem(new CopyItemPathCommand(result.FullPath)) { Title = Strings.CopyPathAction },
                new CommandContextItem(new OpenInEverythingCommand(result.FullPath)) { Title = Strings.LocateInEverythingAction },
            ];
        }
    }

    internal void ShowStatus(SearchStatus status, string? error, string query)
    {
        var statusTitle = status switch
        {
            SearchStatus.EverythingNotRunning => Strings.EverythingNotRunningTitle,
            SearchStatus.EsExeNotFound => Strings.EsExeNotFoundTitle,
            SearchStatus.Timeout => Strings.FallbackTimeoutTitle,
            _ => Strings.FallbackQueryFailedTitle,
        };

        var detail = status switch
        {
            SearchStatus.EverythingNotRunning => Strings.FallbackEverythingNotRunningSubtitle,
            SearchStatus.EsExeNotFound => Strings.FallbackEsExeNotFoundSubtitle,
            _ => error ?? Strings.FallbackRetryHint,
        };

        // CmdPal re-scores global fallback rows against the typed query, so a status-only title is
        // filtered out of the home results. The query therefore becomes the title (the row keeps
        // matching what the user typed) and the localized status + detail go in the subtitle.
        Command = IdleCommand();
        MoreCommands = [];
        Title = query.Length == 0 ? statusTitle : query;
        Subtitle = query.Length == 0 ? detail : $"{statusTitle} · {detail}";
        Icon = AppIcon;
        Command = status == SearchStatus.EverythingNotRunning
            ? new StartEverythingCommand()
            : new OpenEverythingDownloadPageCommand();
        MoreCommands =
        [
            new CommandContextItem(new StartEverythingCommand()) { Title = Strings.StartEverythingAction },
            new CommandContextItem(new OpenEverythingDownloadPageCommand()) { Title = Strings.DownloadEverythingAction },
        ];
    }

    /// <summary>
    /// Zero-hit row. There is no action to offer, but leaving the rows fully blank made CmdPal render
    /// empty rows that still carried the previous result's icon under 回退. Keep the query as the
    /// title (scoreable against what the user typed) and the localized "no results" status in the
    /// subtitle; rows 2..N stay fully cleared.
    /// </summary>
    internal void ShowNoResults(string query)
    {
        var statusTitle = Strings.NoResultsTitle;
        Command = IdleCommand();
        MoreCommands = [];
        Title = query.Length == 0 ? statusTitle : query;
        Subtitle = $"{statusTitle} · {Strings.NoResultsSubtitle}";
        Icon = AppIcon;
    }

    internal void Clear()
    {
        Command = IdleCommand();
        MoreCommands = [];
        Title = string.Empty;
        Subtitle = string.Empty;

        // Also drop the previous result's icon, otherwise a cleared fallback row renders as a blank
        // row with a stale file icon.
        Icon = null;
    }
}

/// <summary>Icons shared by the list page and the fallback rows (fallback glyphs when no shell icon).</summary>
internal static class Icons
{
    internal static readonly IconInfo Folder = new("\uE8B7");
    internal static readonly IconInfo File = new("\uE8A5");
}
