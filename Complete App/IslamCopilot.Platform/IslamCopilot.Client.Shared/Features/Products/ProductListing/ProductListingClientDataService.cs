using IslamCopilot.Framework;
using IslamCopilot.Framework.Extensions;
using IslamCopilot.ServiceContracts.Features.Products;

namespace IslamCopilot.ClientShared.Features.Products;

internal class ProductListingClientDataService : IProductListingDataService
{
    private readonly BaseHttpClient httpClient;

    public ProductListingClientDataService(BaseHttpClient httpClient)
    {
        this.httpClient = httpClient;
    }

    public async Task<PagedDataList<ProductListingBusinessModel>> GetPaginatedItemsAsync(ProductFilterBusinessModel filterViewModel)
    {
        return await httpClient.GetFromJsonAsync<PagedDataList<ProductListingBusinessModel>>("api/productListing/GetPaginatedItems" + filterViewModel.ToQueryString());
    }
}

