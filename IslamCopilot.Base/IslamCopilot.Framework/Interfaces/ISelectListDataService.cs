namespace IslamCopilot.Framework.Interfaces
{
    public interface ISelectListDataService<TSelectModel, TFilterModel>
    {
        Task<List<TSelectModel>> GetSelectListAsync(TFilterModel filter);
    }
}
