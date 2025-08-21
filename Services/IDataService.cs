using System.Collections.Generic;
using System.Threading.Tasks;
using MahjongRecorder.Models;

namespace MahjongRecorder.Services
{
    public interface IDataService
    {
        Task<List<MahjongRecord>> GetAllRecordsAsync();
        Task<List<MahjongRecord>> GetRecordsByPlayerAsync(string playerName);
        Task AddRecordAsync(MahjongRecord record);
        Task UpdateRecordAsync(MahjongRecord record);
        Task DeleteRecordAsync(int id);
        Task ExportToExcelAsync(string filePath);
        Task<List<Player>> GetPlayerStatisticsAsync();
        Task<List<HuType>> GetHuTypesAsync();
        Task<List<HuTypeStatistics>> GetHuTypeStatisticsAsync();
        Task SaveDataToExcelAsync();
    }
}
