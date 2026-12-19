using System.Reflection;
using System.Text;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace MailbirdTweaks;

// Injects CSS into Mailbird's email viewer.
//
// The viewer is an embedded Chromium page (BlankViewer.html + Default.css, compiled into
// Mailbird.CefMail.Components.dll). On the UI side each viewer is an Avalonia control deriving from
// Mailbird.CefMail.Common.BaseCefBrowser, hosted inside CustomEmbeddableControlRootHost.EmbeddedChild,
// and it exposes ExecuteJavaScript(code, url, line). We use that to keep a <style> element in the page.
//
// Mailbird's placeholders in Default.css resolve to:
//   %MAIN_CONTAINER_ID% = __MailbirdMainContent    %HISTORY_CONTAINER_CLASS% = history_container
//   %DARK_THEME_CLASS%  = dark-mode                %FULL_DARK_EMAILS_CLASS%  = full-dark-emails
// A plain-text email is a main container with no <table> outside quoted history; the composer's main
// container is [contenteditable], so ":not([contenteditable])" keeps this to the read-only viewer.
static class ViewerCss
{
    const string StyleId = "mailbird-tweaks-css";
    // ":not(#mbt)" never matches anything else; it only adds ID-level specificity so these rules beat
    // Mailbird's own dark-mode rules (which carry an extra ":not(blockquote.history_container div)").
    const string Main = "#__MailbirdMainContent:not(#mbt):not([contenteditable]):not(:has(table:not(.history_container table)))";
    // Mailbird's test for an HTML email: the message contains a <table> outside quoted history.
    const string HtmlMain = "#__MailbirdMainContent:not(#mbt):not([contenteditable]):has(table:not(.history_container table))";

    sealed class State { public string? Sent; public DateTime At; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, State> Browsers = new();
    static readonly List<WeakReference> Known = new();
    static MethodInfo? _exec;
    static PropertyInfo? _jsReady;
    static string _script = "";
    static readonly TimeSpan Refresh = TimeSpan.FromSeconds(3);

    // ------------------------------------------------------------------ CSS
    public static void Rebuild(Config cfg)
    {
        var p = cfg.PlainTextEmails;
        var sb = new StringBuilder();
        if (cfg.Enabled && p.Enabled)
        {
            // Side padding for plain-text emails, Light and Dark mode
            if (!string.IsNullOrWhiteSpace(p.Padding))
                sb.Append($"body:not(.full-dark-emails) {Main} {{ padding: {p.Padding} !important; }}\n");
            // The page keeps a scrollbar gap on the right; mirror it on the left so the card sits evenly
            if (!string.IsNullOrWhiteSpace(p.LeftMargin))
                sb.Append($"body:not(.full-dark-emails) {Main} {{ margin-left: {p.LeftMargin} !important; }}\n");

            // Dark mode: show plain text as a light card, like Mailbird does for HTML emails
            if (!string.IsNullOrWhiteSpace(p.DarkModeBackground))
            {
                string d = $"body.dark-mode:not(.full-dark-emails) {Main}";
                sb.Append($"{d} {{ background: {p.DarkModeBackground} !important; border-radius: {p.CornerRadius}px !important;");
                if (!string.IsNullOrWhiteSpace(p.DarkModeText)) sb.Append($" color: {p.DarkModeText} !important;");
                sb.Append(" }\n");
                if (!string.IsNullOrWhiteSpace(p.DarkModeText))
                    sb.Append($"{d} :is(h1, h2, h3, h4, h5, h6) {{ color: {p.DarkModeText} !important; }}\n");
                if (!string.IsNullOrWhiteSpace(p.DarkModeLink))
                    sb.Append($"{d} a {{ color: {p.DarkModeLink} !important; border-bottom-color: {p.DarkModeLink} !important; }}\n");
                if (!string.IsNullOrWhiteSpace(p.DarkModeQuoteText))
                    sb.Append($"{d} .history_container, {d} .history_container :is(div, p, span, font, pre, li, td, b, i, em, strong) {{ color: {p.DarkModeQuoteText} !important; }}\n");
                // nested quotes alternate light grey / white, as in Light mode
                sb.Append($"{d} blockquote, {d} blockquote blockquote blockquote, {d} blockquote blockquote blockquote blockquote blockquote {{ background: #F8F8F8 !important; }}\n");
                sb.Append($"{d} blockquote blockquote, {d} blockquote blockquote blockquote blockquote {{ background: #FFFFFF !important; }}\n");
            }
        }
        // HTML emails: Mailbird's own white box has the same uneven edges
        if (cfg.Enabled && !string.IsNullOrWhiteSpace(cfg.HtmlEmailLeftMargin))
            sb.Append($"{HtmlMain} {{ margin-left: {cfg.HtmlEmailLeftMargin} !important; }}\n");

        if (cfg.Enabled && !string.IsNullOrWhiteSpace(cfg.ExtraViewerCss))
            sb.Append(cfg.ExtraViewerCss).Append('\n');

        var cssJson = JsonSerializer.Serialize(sb.ToString());
        // Idempotent: create/update one <style>, keep it last in <head> so it follows Mailbird's own CSS,
        // remove it when there's nothing to inject.
        _script =
            "(function(){var css=" + cssJson + ";var id='" + StyleId + "';" +
            "var host=document.head||document.documentElement;if(!host)return;" +
            "var s=document.getElementById(id);" +
            "if(!css){if(s)s.remove();return;}" +
            "if(!s){s=document.createElement('style');s.id=id;}" +
            "if(s.textContent!==css)s.textContent=css;" +
            "if(s.parentNode!==host||host.lastElementChild!==s)host.appendChild(s);})();";
    }

    // ------------------------------------------------------------------ discovery
    // Called from Tweaker.Scan for each CustomEmbeddableControlRootHost.
    public static void OnHost(Control host)
    {
        var child = host.GetType().GetProperty("EmbeddedChild", BindingFlags.Public | BindingFlags.Instance)?.GetValue(host) as Visual;
        if (child == null) return;
        foreach (var v in child.GetSelfAndVisualDescendants())
            if (IsCefBrowser(v.GetType())) OnBrowser(v);
    }

    static readonly Dictionary<Type, bool> IsBrowserCache = new();
    static bool IsCefBrowser(Type t)
    {
        if (IsBrowserCache.TryGetValue(t, out var r)) return r;
        for (var b = t; b != null; b = b.BaseType) if (b.Name == "BaseCefBrowser") return IsBrowserCache[t] = true;
        return IsBrowserCache[t] = false;
    }

    static void OnBrowser(object browser)
    {
        if (!Browsers.TryGetValue(browser, out _))
        {
            Browsers.Add(browser, new State());
            Known.RemoveAll(w => !w.IsAlive);
            Known.Add(new WeakReference(browser));
            Subscribe(browser);
        }
        Inject(browser, force: false);
    }

    // Re-inject when the viewer finishes loading a page (events live on the browser's internal adapter).
    static void Subscribe(object browser)
    {
        try
        {
            for (var t = browser.GetType(); t != null; t = t.BaseType)
            {
                foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
                {
                    if (!f.FieldType.GetInterfaces().Concat(new[] { f.FieldType }).Any(i => i.Name == "ICommonBrowserAdapter")) continue;
                    var adapter = f.GetValue(browser);
                    if (adapter == null) continue;
                    foreach (var evName in new[] { "LoadEnd", "DomDocumentReady" })
                    {
                        var ev = adapter.GetType().GetEvent(evName);
                        if (ev?.EventHandlerType == null) continue;
                        var target = new LoadTarget(new WeakReference(browser));
                        var d = Delegate.CreateDelegate(ev.EventHandlerType, target, typeof(LoadTarget).GetMethod(nameof(LoadTarget.Fire))!);
                        ev.AddEventHandler(adapter, d);
                    }
                    Log.Write($"Viewer CSS: hooked load events on {browser.GetType().Name}");
                    return;
                }
            }
            Log.Write($"Viewer CSS: no load events found on {browser.GetType().Name}; using periodic refresh only");
        }
        catch (Exception ex) { Log.Write("Viewer CSS subscribe failed: " + ex.Message); }
    }

    sealed class LoadTarget
    {
        readonly WeakReference _browser;
        public LoadTarget(WeakReference b) => _browser = b;
        public void Fire(object? sender, EventArgs e)
        {
            var b = _browser.Target;
            if (b != null) Dispatcher.UIThread.Post(() => Inject(b, force: true));
        }
    }

    // ------------------------------------------------------------------ injection
    public static void Inject(object browser, bool force)
    {
        try
        {
            var t = browser.GetType();
            _exec ??= FindExec(t);
            _jsReady ??= t.GetProperty("IsJavascriptEngineInitialized", BindingFlags.Public | BindingFlags.Instance);
            if (_exec == null) return;
            if (_jsReady?.GetValue(browser) is false) return;

            // Re-send on load events, when the CSS changes, and every few seconds as a safety net in case
            // the page was replaced without an event. The script is idempotent and tiny.
            var st = Browsers.GetOrCreateValue(browser);
            if (!force && st.Sent == _script && DateTime.UtcNow - st.At < Refresh) return;

            _exec.Invoke(browser, new object[] { _script, "mailbird-tweaks://viewer-css", 0 });
            st.Sent = _script;
            st.At = DateTime.UtcNow;
        }
        catch (Exception ex) { Log.Write("Viewer CSS inject failed: " + (ex.InnerException ?? ex).Message); }
    }

    public static void ForceAll()
    {
        foreach (var w in Known.ToArray()) if (w.Target is { } b) Inject(b, force: true);
    }

    static MethodInfo? FindExec(Type t) =>
        t.GetMethods(BindingFlags.Public | BindingFlags.Instance)
         .FirstOrDefault(m => m.Name == "ExecuteJavaScript" && m.GetParameters() is { Length: 3 } ps
                              && ps[0].ParameterType == typeof(string) && ps[1].ParameterType == typeof(string) && ps[2].ParameterType == typeof(int));
}
