using IslamCopilot.Common.Enums;
using IslamCopilot.Framework;

namespace IslamCopilot.ServiceContracts.Features.Products
{
    public class ProductFilterBusinessModel : BaseFilterBusinessObject
    {
        public string? Name { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public ProductStatus? ProductStatus { get; set; }
    }
}
