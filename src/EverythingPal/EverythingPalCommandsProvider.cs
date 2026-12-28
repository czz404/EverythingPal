// EverythingPal - Everything search for PowerToys Command Palette.
// SPDX-License-Identifier: MIT

using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using EverythingPal.Core;
using EverythingPal.Localization;
using EverythingPal.Services;
using Windows.Foundation;

namespace EverythingPal;

public partial class EverythingPalCommandsProvider : CommandProvider, ICommandProvider2
{
    private readonly ICommandItem[] _commands;
    private IFallbackCommandItem[] _fallbacks = [];
    private readonly EverythingPalPage _page = new();
    private EverythingFallbackGroup? _fallbackGroup;
    private int _fallbackRows = -1;

    public EverythingPalCommandsProvider()
    {
        DisplayName = Strings.AppDisplayName;
        Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png");
        Settings = EverythingPalSettings.Instance.Settings;

        _commands =
        [
            new CommandItem(_page)
            {
                Title = DisplayName,
                Subtitle = Strings.AppCommandSubtitle,
                MoreCommands = [new CommandContextItem(Settings.SettingsPage)],
            },
        ];

        RebuildFallbackGroup(EverythingPalSettings.Instance.FallbackRows);

        // Warm the shell icon cache in the background so the first searches (especially the
        // home-screen fallback rows, which publish their title before resolving the icon) get
        // cache hits.
        ShellIconProvider.WarmUpInBackground();

        // Row count is a user setting. FallbackCommands() below rebuilds the group when the count
        // differs, so the returned list is always current; CmdPal is expected to cache that list and
        // re-read it only on its own reload / fallback-settings message, so a changed row count may
        // not take effect on the home screen until the extension is reloaded (defensive rebuild,
        // harmless either way).
        EverythingPalSettings.Instance.Settings.SettingsChanged +=
            (_, _) => RebuildFallbackGroup(EverythingPalSettings.Instance.FallbackRows);
    }

    // CmdPal discovers cross-process interfaces from the objects returned by
    // GetApiExtensionStubs(). The 0.12 toolkit's list has no IFallbackCommandItem2 stub, so a
    // trimmed COM server never exposes the per-row Id of our FallbackCommandItem instances and
    // the host falls back to the shared command Id (or a generated value) for settings and
    // ranking. IFallbackCommandItem2 already exists in SDK 0.12; this only teaches the host
    // about it. Remove the workaround once the referenced toolkit ships its own stub.
    object[] ICommandProvider2.GetApiExtensionStubs() =>
        [.. base.GetApiExtensionStubs(), new FallbackIdStub()];

    public override ICommandItem[] TopLevelCommands() => _commands;

    public override IFallbackCommandItem[] FallbackCommands()
    {
        // Defensive: rebuild if the row-count setting changed since the host last queried us. The
        // host may keep using its cached list until its own reload, but whenever it asks again it
        // gets the current count.
        RebuildFallbackGroup(EverythingPalSettings.Instance.FallbackRows);
        return _fallbacks;
    }

    private void RebuildFallbackGroup(int rows)
    {
        rows = Math.Clamp(rows, 0, 5);
        if (rows == _fallbackRows)
        {
            return;
        }

        _fallbackRows = rows;
        _fallbackGroup = rows > 0 ? new EverythingFallbackGroup(rows, () => RaiseItemsChanged()) : null;
        _fallbacks = _fallbackGroup?.Items ?? [];

        // The previous group is intentionally left undisposed: Command Palette keeps using the
        // fallback items it already fetched, and disposing their group would break later
        // UpdateQuery calls (blank rows) until the extension is reloaded.
    }

    // Discovery-only object; it is never returned as a command or shown in results.
    private sealed partial class FallbackIdStub : IFallbackCommandItem2
    {
        public string Id => string.Empty;
        public string DisplayTitle => string.Empty;
        public string Title => string.Empty;
        public string Subtitle => string.Empty;
        public IContextItem[] MoreCommands => [];
        public IIconInfo Icon => null!;
        public ICommand Command => null!;
        public IFallbackHandler FallbackHandler => null!;

        public event TypedEventHandler<object, IPropChangedEventArgs> PropChanged
        {
            add { }
            remove { }
        }
    }
}
