using IslamCopilot.MauiNativeApp.Features.Products;

namespace IslamCopilot.MauiNativeApp.Views.Products;

public partial class ProductFormPage : ContentPage
{
    public ProductFormPage(IServiceScopeFactory scopeFactory, string id)
    {
        InitializeComponent();
        BindingContext = new ProductFormPageViewModel(scopeFactory, id);
    }
}