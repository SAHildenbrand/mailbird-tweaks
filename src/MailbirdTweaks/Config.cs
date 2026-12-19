using System.Text.Json;
using System.Text.Json.Serialization;

namespace MailbirdTweaks;

public sealed class Palette
{
    // Message list
    public string? ListBackground { get; set; }
    public string? RowSeparator { get; set; }
    public double RowSeparatorWidth { get; set; } = 1;
    public string? UnreadRowBackground { get; set; }
    public string? UnreadRowForeground { get; set; }

    // Reading pane
    public string? ReadingPaneBackground { get; set; }
    public string? PaneDivider { get; set; }
    public double PaneDividerSize { get; set; } = 3;
}

public sealed class PlainTextOptions
{
    public bool Enabled { get; set; } = true;
    // CSS padding around plain-text emails ("top/bottom left/right"), Light and Dark mode. null = Mailbird's (12px 0)
    public string? Padding { get; set; } = "16px 24px";
    // Space to the left of the email, to match the scrollbar gap on the right. null = none (Mailbird's)
    public string? LeftMargin { get; set; } = "16px";
    // Dark mode only (Light mode is already a white page). Set DarkModeBackground to null for Mailbird's dark look.
    public string? DarkModeBackground { get; set; } = "#FFFFFF";
    public string? DarkModeText { get; set; } = "#3E3F43";
    public string? DarkModeLink { get; set; } = "#1A5FD6";
    public string? DarkModeQuoteText { get; set; } = "#6B6C73";
    public int CornerRadius { get; set; } = 4;
}

public sealed class Config
{
    public bool Enabled { get; set; } = true;
    public Palette Dark { get; set; } = new();
    public Palette Light { get; set; } = new();

    // ---- Reading pane layout
    public string ReadingPaneName { get; set; } = "MessagesPane";
    // Mailbird caps the message column at ~1000px and centres it; true lets it fill the pane.
    public bool ReadingColumnFullWidth { get; set; } = true;
    public List<string> ReadingColumnNames { get; set; } = new() { "MessageListView", "MultiSelectedConversationView" };
    // "left,top,right,bottom" margin around the message column (null = Mailbird's own)
    public string? ReadingColumnMargin { get; set; } = "12,0,12,0";
    // Mailbird leaves a 60px gap above the reading pane; "0,0,0,0" closes it (null = Mailbird's own)
    public string? ReadingPaneMargin { get; set; } = "0,0,0,0";
    // Indent of the sender line (icon, name, Unsubscribe) above each email, to line up with the email's
    // left margin. null = Mailbird's own (no indent)
    public double? MessageHeaderLeftMargin { get; set; } = 16;

    // ---- Email viewer (CSS injected into Mailbird's embedded browser)
    public PlainTextOptions PlainTextEmails { get; set; } = new();
    // Space to the left of HTML emails' white box, to match the scrollbar gap on the right. null = none
    public string? HtmlEmailLeftMargin { get; set; } = "16px";
    // Any extra CSS to inject into the email viewer page (advanced). null = none.
    public string? ExtraViewerCss { get; set; }

    // ---- Mailbird element names this targets (only change if a Mailbird update renames them)
    public string ListGridType { get; set; } = "ConversationDataGrid";
    public string RowPanelType { get; set; } = "SwipeControl";
    public string RowPanelName { get; set; } = "ConversationTemplateRoot";
    public List<string> DividerNames { get; set; } = new() { "HorizontalSplitter", "VerticalSplitter" };
    public string EmbeddedHostType { get; set; } = "CustomEmbeddableControlRootHost";

    // Write a log to log.txt (for troubleshooting). Off by default.
    public bool Logging { get; set; } = false;

    // Writes Mailbird's window layout to tree.txt ~12s after start, or immediately when switched
    // from false to true while running. Used to re-aim the targets after Mailbird updates.
    public bool DumpVisualTree { get; set; } = false;

#if DEVTOOLS
    // Maintainer builds only: set to a name to capture the window to captures\<name>.bmp (see DevCapture.cs).
    public string? DevCapture { get; set; }
#endif

    static readonly JsonSerializerOptions Opts = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public static Config Load(string path)
    {
        try
        {
            if (File.Exists(path))
                return JsonSerializer.Deserialize<Config>(File.ReadAllText(path), Opts) ?? new Config();
        }
        catch (Exception ex) { Log.Write($"Config error, using defaults: {ex.Message}"); }
        return new Config();
    }
}

static class Log
{
    // Set from the "Logging" setting; nothing is written while it's off.
    public static bool Enabled;
    static readonly object Gate = new();
    public static string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MailbirdTweaks");
    public static void Write(string msg)
    {
        if (!Enabled) return;
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Dir);
                var p = Path.Combine(Dir, "log.txt");
                if (File.Exists(p) && new FileInfo(p).Length > 512_000) File.Delete(p);
                File.AppendAllText(p, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {msg}{Environment.NewLine}");
            }
        }
        catch { /* never let logging break Mailbird */ }
    }
}
