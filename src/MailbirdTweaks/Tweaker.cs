// MailbirdTweaks - restyles parts of Mailbird 4's (Avalonia) UI from a startup hook.
// See README.md for how it works and how to configure it.
using System.Collections.Specialized;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace MailbirdTweaks;

// Mailbird defines its styles at window level, which outrank anything added to Application.Styles.
// So values are set directly at Animation priority (above Mailbird's styles and local values),
// and released whenever a row is hovered or selected so Mailbird's own highlight shows.
public static class Tweaker
{
    static Config _cfg = new();
    static string _cfgPath = "";
    static bool _installed;
    static Type? _gridType, _rowPanelType;

    // every value we force, per element, so it can be undone
    static readonly ConditionalWeakTable<AvaloniaObject, Dictionary<AvaloniaProperty, (object Val, IDisposable D)>> Forced = new();
    // elements we've hooked events on
    static readonly ConditionalWeakTable<Control, object> Hooked = new();

    public static void Start()
    {
        try
        {
            var dir = System.IO.Path.GetDirectoryName(typeof(Tweaker).Assembly.Location) ?? Log.Dir;
            _cfgPath = System.IO.Path.Combine(dir, "mailbird-tweaks.json");
            _cfg = Config.Load(_cfgPath);
            Log.Enabled = _cfg.Logging;
            Log.Write($"MailbirdTweaks {typeof(Tweaker).Assembly.GetName().Version?.ToString(3)} loaded into {Environment.ProcessPath}; enabled={_cfg.Enabled}");
            if (!_cfg.Enabled) return;
            ViewerCss.Rebuild(_cfg);
            new Thread(WaitForAvalonia) { IsBackground = true, Name = "MailbirdTweaks.Wait" }.Start();
        }
        catch (Exception ex) { Log.Write("Start failed: " + ex); }
    }

    static void WaitForAvalonia()
    {
        for (int i = 0; i < 1200; i++)
        {
            try { if (Application.Current != null) { Dispatcher.UIThread.Post(Install, DispatcherPriority.Background); return; } }
            catch { }
            Thread.Sleep(250);
        }
    }

    static void Install()
    {
        if (_installed) return;
        _installed = true;
        Safe(() =>
        {
            Application.Current!.ActualThemeVariantChanged += (_, _) => Safe(() => { ReleaseAll(); Scan(); });
            // Style new elements during layout (when they first get their size), before the frame is drawn,
            // so nothing visibly jumps. The periodic scan below remains as a fallback.
            Visual.BoundsProperty.Changed.AddClassHandler<Control>((c, _) => OnBounds(c));
            WatchConfig();
            bool announced = false;
            // Scan picks up new rows / panes as Mailbird creates them; per-element events handle hover/select instantly.
            DispatcherTimer.Run(() =>
            {
                Safe(() =>
                {
                    if (_gridType == null || _rowPanelType == null) ResolveTypes();
                    if (_gridType == null || _rowPanelType == null) return;
                    if (!announced)
                    {
                        announced = true;
                        Log.Write($"Installed. Theme={Application.Current?.ActualThemeVariant} grid={_gridType.Name} rowPanel={_rowPanelType.Name}");
                        if (_cfg.DumpVisualTree) DispatcherTimer.RunOnce(() => Safe(DumpTree), TimeSpan.FromSeconds(12));
                    }
                    Scan();
                });
                return true;
            }, TimeSpan.FromMilliseconds(700));
        });
    }

    static void ResolveTypes()
    {
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (!(asm.GetName().Name ?? "").StartsWith("Mailbird", StringComparison.OrdinalIgnoreCase)) continue;
            Type?[] types;
            try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types; }
            foreach (var t in types)
            {
                if (t == null || !typeof(Control).IsAssignableFrom(t)) continue;
                if (_gridType == null && t.Name == _cfg.ListGridType) _gridType = t;
                if (_rowPanelType == null && t.Name == _cfg.RowPanelType) _rowPanelType = t;
            }
        }
    }

    // ------------------------------------------------------------------ helpers
    static bool IsDark()
    {
        var v = Application.Current?.ActualThemeVariant;
        return v == ThemeVariant.Dark || v?.InheritVariant == ThemeVariant.Dark
               || (v?.Key?.ToString()?.Contains("Dark", StringComparison.OrdinalIgnoreCase) ?? false);
    }

    static Palette P => IsDark() ? _cfg.Dark : _cfg.Light;

    static readonly Dictionary<string, IBrush?> BrushCache = new();
    static IBrush? B(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        if (BrushCache.TryGetValue(s, out var b)) return b;
        try { b = Brush.Parse(s).ToImmutable(); } catch { Log.Write($"Bad colour '{s}'"); b = null; }
        return BrushCache[s] = b;
    }

    static void Force(AvaloniaObject o, AvaloniaProperty prop, object? value)
    {
        var map = Forced.GetOrCreateValue(o);
        if (map.TryGetValue(prop, out var old))
        {
            if (value != null && Equals(old.Val, value)) return;   // unchanged: don't touch (avoids redraws)
            old.D.Dispose(); map.Remove(prop);
        }
        if (value == null) return;
        var d = o.SetValue(prop, value, BindingPriority.Animation);
        if (d != null) map[prop] = (value, d);
    }

    static void Release(AvaloniaObject o, AvaloniaProperty prop)
    {
        if (Forced.TryGetValue(o, out var map) && map.TryGetValue(prop, out var e)) { e.D.Dispose(); map.Remove(prop); }
    }

    static void ReleaseAll()
    {
        foreach (var kv in Forced) { foreach (var e in kv.Value.Values) e.D.Dispose(); kv.Value.Clear(); }
    }

    static IEnumerable<Window> Windows() =>
        Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d ? d.Windows : Enumerable.Empty<Window>();

    // ------------------------------------------------------------------ scan
    static void Scan()
    {
        var p = P;
        foreach (var w in Windows())
        {
            foreach (var v in w.GetVisualDescendants())
            {
                if (v is not Control c) continue;
                var t = c.GetType();

                if (_gridType!.IsInstanceOfType(c))
                {
                    Force(c, TemplatedControl.BackgroundProperty, B(p.ListBackground));
                }
                else if (c is DataGridRow row && row.FindAncestorOfType<DataGrid>() is { } g && _gridType.IsInstanceOfType(g))
                {
                    Force(row, TemplatedControl.BackgroundProperty, B(p.RowSeparator));
                }
                else if (t.Name == _cfg.EmbeddedHostType)
                {
                    ViewerCss.OnHost(c);
                    ScanEmbedded(c);
                }
                else if (_rowPanelType!.IsInstanceOfType(c) && c.Name == _cfg.RowPanelName)
                {
                    HookRowPanel(c);
                    UpdateRowPanel(c);
                }
                else if (c.Name == _cfg.ReadingPaneName && c is Panel pane)
                {
                    Force(pane, Panel.BackgroundProperty, B(p.ReadingPaneBackground));
                    Force(pane, Layoutable.MarginProperty, T(_cfg.ReadingPaneMargin));
                }
                else if (c.Name != null && _cfg.ReadingColumnNames.Contains(c.Name))
                {
                    WidenColumn(c);
                }
                else if (c is GridSplitter gs && gs.Name != null && _cfg.DividerNames.Contains(gs.Name))
                {
                    StyleDivider(gs, p);
                }
            }
        }
    }

    static Thickness? T(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        try { return Thickness.Parse(s); } catch { Log.Write($"Bad thickness '{s}'"); return null; }
    }

    // Follow the column's main content chain (largest child at each level) down to the
    // embedded browser host, lifting any width cap / centring along the way.
    static bool _loggedCols;

    static void WidenColumn(Control column)
    {
        Force(column, Layoutable.MarginProperty, T(_cfg.ReadingColumnMargin));

        // The reading pane is a Grid with a fixed ~1000px middle column between two star columns.
        // Spanning the message column across every grid column lets it use the full pane width.
        if (column.GetVisualParent() is Grid g && g.ColumnDefinitions.Count > 1)
        {
            if (!_loggedCols)
            {
                _loggedCols = true;
                Log.Write($"{g.Name} columns: " + string.Join(" | ", g.ColumnDefinitions.Select(d =>
                    $"{d.Width} min={d.MinWidth} max={d.MaxWidth} actual={d.ActualWidth:0}")) +
                    $"; {column.Name} in col {Grid.GetColumn(column)} span {Grid.GetColumnSpan(column)}");
            }
            if (_cfg.ReadingColumnFullWidth)
            {
                Force(column, Grid.ColumnProperty, 0);
                Force(column, Grid.ColumnSpanProperty, g.ColumnDefinitions.Count);
            }
            else
            {
                Release(column, Grid.ColumnProperty);
                Release(column, Grid.ColumnSpanProperty);
            }
        }
        Visual? v = column;
        for (int depth = 0; v != null && depth < 14; depth++)
        {
            if (v is Layoutable l)
            {
                if (_cfg.ReadingColumnFullWidth)
                {
                    Force(l, Layoutable.MaxWidthProperty, double.PositiveInfinity);
                    Force(l, Layoutable.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
                }
                else
                {
                    Release(l, Layoutable.MaxWidthProperty);
                    Release(l, Layoutable.HorizontalAlignmentProperty);
                }
            }
            if (v.GetType().Name.Contains("EmbeddableControlRootHost")) break;
            v = v.GetVisualChildren().OrderByDescending(ch => ch.Bounds.Width * ch.Bounds.Height).FirstOrDefault();
        }
    }

    static void OnBounds(Control c)
    {
        try
        {
            if (c is DockPanel dock)
            {
                if (IsMessageHeader(dock)) StyleMessageHeader(dock);
            }
            else if (_rowPanelType != null && c.Name == _cfg.RowPanelName && _rowPanelType.IsInstanceOfType(c))
            {
                HookRowPanel(c);
                UpdateRowPanel(c);
            }
        }
        catch (Exception ex) { Log.Write("Layout hook error: " + ex.Message); }
    }

    static readonly ConditionalWeakTable<DockPanel, object> HeaderCheck = new();
    static readonly object Yes = new(), No = new();

    // The header DockPanel sits directly in the ToggleButton #PART_toggle of a message expander.
    static bool IsMessageHeader(DockPanel dock)
    {
        if (HeaderCheck.TryGetValue(dock, out var r)) return r == Yes;
        if (dock.GetVisualParent() == null) return false;          // not attached yet: decide later
        bool result = false;
        Visual? v = dock.GetVisualParent();
        for (int i = 0; v != null && i < 4; i++, v = v.GetVisualParent())
        {
            if (v is DockPanel) break;                             // nested DockPanel: not the header row
            if (v is ToggleButton tb && tb.Name == "PART_toggle")
            {
                result = tb.TemplatedParent?.GetType().Name.Contains("MessageExpander") == true;
                break;
            }
        }
        HeaderCheck.AddOrUpdate(dock, result ? Yes : No);
        return result;
    }

    static void StyleMessageHeader(DockPanel dock)
    {
        var m = _cfg.MessageHeaderLeftMargin;
        Force(dock, Layoutable.MarginProperty, m is double left ? new Thickness(left, 0, 0, 0) : null);
    }

    // The email viewer lives in a separate embedded root (CustomEmbeddableControlRootHost.EmbeddedChild).
    // Each message there has a header: FindableMessageExpander > ToggleButton #PART_toggle > ... > DockPanel
    // holding the avatar, sender name, recipients and Unsubscribe button.
    static void ScanEmbedded(Control host)
    {
        if (host.GetType().GetProperty("EmbeddedChild", BindingFlags.Public | BindingFlags.Instance)?.GetValue(host) is not Visual root) return;
        foreach (var v in root.GetVisualDescendants())
        {
            if (v is not ToggleButton tb || tb.Name != "PART_toggle") continue;
            if (tb.TemplatedParent?.GetType().Name.Contains("MessageExpander") != true) continue;
            var dock = tb.GetVisualDescendants().OfType<DockPanel>().FirstOrDefault();
            if (dock == null) continue;
            HeaderCheck.AddOrUpdate(dock, Yes);
            StyleMessageHeader(dock);
        }
    }

    static void StyleDivider(GridSplitter gs, Palette p)
    {
        var brush = B(p.PaneDivider);
        // the visible line is a thin Rectangle inside the splitter's template
        foreach (var r in gs.GetVisualDescendants().OfType<Rectangle>())
        {
            Force(r, Shape.FillProperty, brush);
            if (brush == null) { Release(r, Layoutable.HeightProperty); Release(r, Layoutable.WidthProperty); Release(r, Visual.OpacityProperty); continue; }
            Force(r, Visual.OpacityProperty, 1.0);   // Mailbird only shows the line on hover
            bool horizontal = gs.Bounds.Width >= gs.Bounds.Height;
            Force(r, horizontal ? Layoutable.HeightProperty : Layoutable.WidthProperty, p.PaneDividerSize);
        }
    }

    // ------------------------------------------------------------------ conversation rows
    static void HookRowPanel(Control panel)
    {
        if (Hooked.TryGetValue(panel, out _)) return;
        Hooked.Add(panel, new object());
        var weak = new WeakReference<Control>(panel);
        void Refresh() { if (weak.TryGetTarget(out var pc)) Safe(() => UpdateRowPanel(pc)); }

        panel.PropertyChanged += (_, e) => { if (e.Property == InputElement.IsPointerOverProperty) Refresh(); };
        ((INotifyCollectionChanged)panel.Classes).CollectionChanged += (_, _) => Refresh();
        panel.AttachedToVisualTree += (_, _) => Refresh();

        var row = panel.FindAncestorOfType<DataGridRow>();
        if (row != null && !Hooked.TryGetValue(row, out _))
        {
            Hooked.Add(row, new object());
            var wrow = new WeakReference<DataGridRow>(row);
            row.PropertyChanged += (_, e) =>
            {
                if (e.Property == DataGridRow.IsSelectedProperty && wrow.TryGetTarget(out var r))
                    foreach (var pc in r.GetVisualDescendants().OfType<Control>().Where(x => x.Name == _cfg.RowPanelName))
                        Safe(() => UpdateRowPanel(pc));
            };
        }
    }

    static void UpdateRowPanel(Control panel)
    {
        var p = P;
        var row = panel.FindAncestorOfType<DataGridRow>();
        bool selected = row?.IsSelected == true;
        bool hover = panel.IsPointerOver;
        bool unread = panel.Classes.Contains("Unread");

        if (selected || hover)
            Release(panel, TemplatedControl.BackgroundProperty);   // let Mailbird's highlight show
        else
            Force(panel, TemplatedControl.BackgroundProperty, unread ? B(p.UnreadRowBackground) ?? B(p.ListBackground) : B(p.ListBackground));

        Force(panel, TemplatedControl.ForegroundProperty, unread && !selected ? B(p.UnreadRowForeground) : null);
        Force(panel, Layoutable.MarginProperty, B(p.RowSeparator) != null ? new Thickness(0, 0, 0, p.RowSeparatorWidth) : null);
    }

    // ------------------------------------------------------------------ config
    static FileSystemWatcher? _watcher;
    static IDisposable? _debounce;

    static void WatchConfig()
    {
        var dir = System.IO.Path.GetDirectoryName(_cfgPath);
        if (dir == null || !Directory.Exists(dir)) return;
        _watcher = new FileSystemWatcher(dir, System.IO.Path.GetFileName(_cfgPath))
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName,
            EnableRaisingEvents = true,
        };
        FileSystemEventHandler h = (_, _) => Dispatcher.UIThread.Post(() =>
        {
            _debounce?.Dispose();
            _debounce = DispatcherTimer.RunOnce(() => Safe(() =>
            {
                var n = Config.Load(_cfgPath);
                Log.Enabled = n.Logging;
                bool dump = n.DumpVisualTree && !_cfg.DumpVisualTree;
                _cfg = n;
                BrushCache.Clear();
                ReleaseAll();
                ViewerCss.Rebuild(_cfg);
                Scan();
                ViewerCss.ForceAll();
                Log.Write("Config reloaded.");
                if (dump) DumpTree();
#if DEVTOOLS
                if (!string.IsNullOrWhiteSpace(n.DevCapture))
                {
                    var shot = n.DevCapture!;
                    // give restyling and the email viewer's CSS a moment to settle
                    DispatcherTimer.RunOnce(() => Safe(() => DevCapture.Capture(shot)), TimeSpan.FromMilliseconds(1500));
                }
#endif
            }), TimeSpan.FromMilliseconds(400));
        });
        _watcher.Changed += h; _watcher.Created += h; _watcher.Renamed += (a, e) => h(a, e);
    }

    // ------------------------------------------------------------------ diagnostics
    static void DumpTree()
    {
        var sb = new StringBuilder();
        int lines = 0;
        foreach (var tl in Windows())
        {
            void Walk(Visual v, int depth)
            {
                if (lines++ > 40000 || depth > 90) return;
                sb.Append(' ', depth * 2).Append(v.GetType().FullName);
                if (v is StyledElement se)
                {
                    if (!string.IsNullOrEmpty(se.Name)) sb.Append(" #").Append(se.Name);
                    if (se.Classes.Count > 0) sb.Append(" .").Append(string.Join(".", se.Classes));
                    if (se.DataContext != null && v.GetVisualParent() is StyledElement par && !ReferenceEquals(par.DataContext, se.DataContext))
                        sb.Append("  dc=").Append(se.DataContext.GetType().Name);
                }
                var bg = v switch { TemplatedControl t => t.Background, Panel p => p.Background, Border b => b.Background, Shape s => s.Fill, _ => null };
                if (bg != null) sb.Append("  bg=").Append(bg);
                if (v is Layoutable l)
                {
                    if (l.Margin != default) sb.Append("  m=").Append(l.Margin);
                    if (!double.IsInfinity(l.MaxWidth)) sb.Append("  maxW=").Append(l.MaxWidth);
                    if (l.HorizontalAlignment != HorizontalAlignment.Stretch) sb.Append("  ha=").Append(l.HorizontalAlignment);
                }
                if (v.Opacity < 1) sb.Append("  op=").Append(v.Opacity.ToString("0.##"));
                if (v is Grid gr && gr.ColumnDefinitions.Count > 1)
                    sb.Append("  cols=").Append(string.Join(",", gr.ColumnDefinitions.Select(d => d.Width.ToString() + (double.IsInfinity(d.MaxWidth) ? "" : $"(max {d.MaxWidth})"))));
                if (v is Control cc && cc.GetVisualParent() is Grid pg && pg.ColumnDefinitions.Count > 1)
                    sb.Append($"  col={Grid.GetColumn(cc)}/{Grid.GetColumnSpan(cc)}");
                if (v is NativeControlHost) sb.Append("  [NATIVE]");
                sb.Append($"  [{v.Bounds.Width:0}x{v.Bounds.Height:0}]").AppendLine();
                foreach (var c in v.GetVisualChildren()) Walk(c, depth + 1);
                if (v.GetType().Name == _cfg.EmbeddedHostType &&
                    v.GetType().GetProperty("EmbeddedChild")?.GetValue(v) is Visual emb)
                {
                    sb.Append(' ', (depth + 1) * 2).AppendLine("[embedded root]");
                    Walk(emb, depth + 2);
                }
            }
            Walk(tl, 0);
        }
        Directory.CreateDirectory(Log.Dir);
        var path = System.IO.Path.Combine(Log.Dir, "tree.txt");
        File.WriteAllText(path, sb.ToString());
        Log.Write($"Visual tree written to {path} ({lines} nodes)");
    }

    static void Safe(Action a)
    {
        try { a(); } catch (Exception ex) { Log.Write("Error: " + ex.Message + " @ " + ex.StackTrace?.Split('\n').FirstOrDefault()?.Trim()); }
    }
}
