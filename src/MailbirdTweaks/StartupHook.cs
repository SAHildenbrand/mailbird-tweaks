// Loaded into Mailbird by .NET via the DOTNET_STARTUP_HOOKS environment variable.
// Must be a type named StartupHook in the global namespace with a static Initialize().
public static class StartupHook
{
    public static void Initialize()
    {
        try
        {
            // Mailbird's helper processes (embedded browser, previews) inherit the variable but
            // don't ship the Avalonia DataGrid. Only the main UI process does - skip the rest quietly.
            var tpa = System.AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
            if (tpa == null || !tpa.Contains("Avalonia.Controls.DataGrid.dll", System.StringComparison.OrdinalIgnoreCase))
                return;
            MailbirdTweaks.Tweaker.Start();
        }
        catch { /* never break Mailbird */ }
    }
}
