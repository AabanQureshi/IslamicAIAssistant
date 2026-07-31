using IslamCopilot.MauiNativeApp.Views;

namespace IslamCopilot.MauiNativeApp;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

        
        MainPage = new AppShellTabs();
        

        
    }
}