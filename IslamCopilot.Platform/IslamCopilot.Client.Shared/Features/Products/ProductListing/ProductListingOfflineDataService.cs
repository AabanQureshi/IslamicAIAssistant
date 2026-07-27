using IslamCopilot.Framework;
using IslamCopilot.ServiceContracts.Features.Products;

namespace IslamCopilot.ClientShared.Features.Products;

public class ProductListingOfflineDataService : IProductListingDataService
{
    public Task<PagedDataList<ProductListingBusinessModel>> GetPaginatedItemsAsync(ProductFilterBusinessModel filterViewModel)
    {
        throw new NotImplementedException();
    }
}