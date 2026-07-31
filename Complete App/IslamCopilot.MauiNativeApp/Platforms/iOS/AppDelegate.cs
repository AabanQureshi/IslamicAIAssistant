using Foundation;
using IslamCopilot.MauiNativeApp;
namespace IslamCopilot.HybridApp
{
    [Register("AppDelegate")]
    public class AppDelegate : MauiUIApplicationDelegate
    {
        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
    }
}
