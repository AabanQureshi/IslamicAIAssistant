using IslamCopilot.Common.Enums;
using IslamCopilot.Framework;

namespace IslamCopilot.ClientShared.Features.Products;

public class ProductFilterViewModel : BaseFilterViewModel
{
    public string? Name { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public ProductStatus? ProductStatus { get; set; }
}
