using Microsoft.EntityFrameworkCore;
using IslamCopilot.Framework;

namespace IslamCopilot.Server.Data
{
    public abstract class ListingServerDataService<TListingModel, TFilterBusinessObject> : IListingDataService<TListingModel, TFilterBusinessObject>
       where TListingModel : class
       where TFilterBusinessObject : BaseFilterBusinessObject
    {
        public Task<PagedDataList<TListingModel>> GetPaginatedItemsAsync(TFilterBusinessObject filterBusinessObject)
        {
            return MaterializeQueryAsync(filterBusinessObject, GetQuery(filterBusinessObject), GetTotalRows(), CancellationToken.None);
        }

        public Task<PagedDataList<TListingModel>> GetPaginatedItemsAsync(TFilterBusinessObject filterBusinessObject, CancellationToken ct)
        {
            return MaterializeQueryAsync(filterBusinessObject, GetQuery(filterBusinessObject), GetTotalRows(), ct);
        }

        public async Task<PagedDataList<TListingModel>> MaterializeQueryAsync(
            TFilterBusinessObject filterBusinessObject,
            IQueryable<TListingModel> query,
            int totalRows,
            CancellationToken ct = default)
        {
            var resultBusinessObject = new PagedDataList<TListingModel>();

            if (filterBusinessObject.UsePagination)
            {
                // GetTotalRows() default is -1 = "not precomputed"; count asynchronously in that case.
                resultBusinessObject.TotalRows = totalRows >= 0
                    ? totalRows
                    : await query.AsNoTracking().CountAsync(ct);

                resultBusinessObject.TotalPages = Convert.ToInt32(Math.Ceiling(resultBusinessObject.TotalRows / (double)filterBusinessObject.RowsPerPage));

                query = query.Skip((filterBusinessObject.CurrentIndex - 1) * filterBusinessObject.RowsPerPage).Take(filterBusinessObject.RowsPerPage);
            }

            resultBusinessObject.Items = await query.AsNoTracking().ToListAsync(ct);

            return resultBusinessObject;
        }

        public abstract IQueryable<TListingModel> GetQuery(TFilterBusinessObject filterBusinessObject);

        public virtual int GetTotalRows()
        {
            return -1;
        }
    }
}
