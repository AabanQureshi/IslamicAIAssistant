namespace IslamCopilot.Razor.Services;

public enum AppPlatform { Web, Mobile }

public class PlatformDetector
{
    public AppPlatform Platform { get; }

    /// <summary>
    /// Default constructor: Web platform (Blazor WASM)
    /// </summary>
    public PlatformDetector()
    {
        Platform = AppPlatform.Web;
    }

    /// <summary>
    /// MAUI Hybrid constructor: Mobile platform
    /// IServiceProvider is used as a marker — MAUI has it in DI, WASM doesn't use this overload.
    /// </summary>
    public PlatformDetector(IServiceProvider _)
    {
        Platform = AppPlatform.Mobile;
    }
}
