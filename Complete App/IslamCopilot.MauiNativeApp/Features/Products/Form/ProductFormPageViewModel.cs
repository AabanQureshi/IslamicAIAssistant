using IslamCopilot.ClientShared.Features.Products;
using IslamCopilot.Common.Enums;
using IslamCopilot.ServiceContracts.Features.Products;
using IslamCopilot.MauiShared; 

namespace IslamCopilot.MauiNativeApp.Features.Products;
public partial class ProductFormPageViewModel : FormBaseMaui<ProductFormBusinessModel, ProductFormViewModel, string, IProductFormDataService>
{
    public ProductFormPageViewModel(IServiceScopeFactory scopeFactory, string id) : base(scopeFactory, id)
    {
    }
}