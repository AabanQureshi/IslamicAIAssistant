using CommunityToolkit.Mvvm.ComponentModel;

namespace IslamCopilot.MauiNativeApp.ViewModels;

public partial class BaseViewModel : ObservableObject
{
    [ObservableProperty]
    bool isBusy;

    [ObservableProperty]
    string title = string.Empty;
}