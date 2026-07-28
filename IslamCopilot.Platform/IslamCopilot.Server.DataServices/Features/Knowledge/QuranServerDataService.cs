using Microsoft.EntityFrameworkCore;
using IslamCopilot.Server.Data;
using IslamCopilot.ServiceContracts.Features.Knowledge;

namespace IslamCopilot.Server.DataServices.Features.Knowledge
{
    internal class QuranServerDataService : IQuranService
    {
        private readonly AppDbContext context;

        public QuranServerDataService(AppDbContext context)
        {
            this.context = context;
        }

        public async Task<List<SurahBusinessModel>> GetSurahsAsync()
        {
            // Placeholder: Quran content will be sourced from an external API or dedicated data store.
            await Task.CompletedTask;
            return new List<SurahBusinessModel>();
        }

        public async Task<SurahBusinessModel?> GetSurahAsync(int surahId)
        {
            await Task.CompletedTask;
            return null;
        }

        public async Task<AyahBusinessModel?> GetAyahAsync(int surahId, int ayahNumber, string? language)
        {
            await Task.CompletedTask;
            return null;
        }
    }
}
