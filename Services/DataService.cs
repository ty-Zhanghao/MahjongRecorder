using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MahjongRecorder.Models;
using OfficeOpenXml;
using System.IO;

namespace MahjongRecorder.Services
{
    public class DataService : IDataService
    {
        private readonly List<MahjongRecord> _records = new();
        private readonly List<HuType> _huTypes = new();
        private int _nextId = 1;
        private readonly string _dataFilePath;

        public DataService()
        {
            // 设置数据文件路径在Debug目录下
            var debugDir = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location) ?? ".";
            _dataFilePath = Path.Combine(debugDir, "MahjongRecords.xlsx");
            
            InitializeDefaultData();
            LoadDataFromExcelAsync().Wait();
        }

        private void InitializeDefaultData()
        {
            // 初始化默认胡牌类型
            _huTypes.AddRange(new[]
            {
                new HuType { Name = "平胡", BaseScore = 1 },
                new HuType { Name = "碰碰胡", BaseScore = 2 },
                new HuType { Name = "清一色", BaseScore = 4 },
                new HuType { Name = "七对", BaseScore = 4 },
                new HuType { Name = "十三幺", BaseScore = 8 },
                new HuType { Name = "大三元", BaseScore = 8 },
                new HuType { Name = "大四喜", BaseScore = 8 },
                new HuType { Name = "九莲宝灯", BaseScore = 10 },
                new HuType { Name = "自摸", BaseScore = 2 }
            });
        }

        public Task<List<MahjongRecord>> GetAllRecordsAsync()
        {
            return Task.FromResult(_records.OrderByDescending(r => r.RecordTime).ToList());
        }

        public Task<List<MahjongRecord>> GetRecordsByPlayerAsync(string playerName)
        {
            if (string.IsNullOrWhiteSpace(playerName))
                return Task.FromResult(new List<MahjongRecord>());

            // 使用精确匹配，去除空格
            var normalizedPlayerName = playerName.Trim();
            
            var filteredRecords = _records.Where(r => 
                !string.IsNullOrWhiteSpace(r.PlayerName) && 
                r.PlayerName.Trim() == normalizedPlayerName)
                .OrderByDescending(r => r.RecordTime)
                .ToList();

            // 调试信息
            System.Diagnostics.Debug.WriteLine($"筛选玩家 '{playerName}':");
            System.Diagnostics.Debug.WriteLine($"  标准化名称: '{normalizedPlayerName}'");
            System.Diagnostics.Debug.WriteLine($"  筛选结果数量: {filteredRecords.Count}");

            return Task.FromResult(filteredRecords);
        }

        public async Task AddRecordAsync(MahjongRecord record)
        {
            record.Id = _nextId++;
            record.RecordTime = DateTime.Now;
            _records.Add(record);
            
            // 自动保存到Excel文件
            await SaveDataToExcelAsync();
        }

        public async Task UpdateRecordAsync(MahjongRecord record)
        {
            var existingRecord = _records.FirstOrDefault(r => r.Id == record.Id);
            if (existingRecord != null)
            {
                var index = _records.IndexOf(existingRecord);
                _records[index] = record;
                
                // 自动保存到Excel文件
                await SaveDataToExcelAsync();
            }
        }

        public async Task DeleteRecordAsync(int id)
        {
            var record = _records.FirstOrDefault(r => r.Id == id);
            if (record != null)
            {
                _records.Remove(record);
                
                // 自动保存到Excel文件
                await SaveDataToExcelAsync();
            }
        }

        public Task<List<Player>> GetPlayerStatisticsAsync()
        {
            var players = _records.GroupBy(r => r.PlayerName)
                .Select(g => new Player
                {
                    Name = g.Key,
                    TotalWins = g.Count(),
                    TotalScore = g.Sum(r => r.Score)
                })
                .OrderByDescending(p => p.TotalWins)
                .ToList();

            return Task.FromResult(players);
        }

        public Task<List<HuType>> GetHuTypesAsync()
        {
            return Task.FromResult(_huTypes.ToList());
        }

        public Task<List<HuTypeStatistics>> GetHuTypeStatisticsAsync()
        {
            var huTypeStats = _records.GroupBy(r => r.HuType)
                .Select(g => new HuTypeStatistics
                {
                    HuType = g.Key,
                    Count = g.Count(),
                    BaseScore = _huTypes.FirstOrDefault(ht => ht.Name == g.Key)?.BaseScore ?? 0
                })
                .OrderByDescending(x => x.Count)
                .ToList();

            return Task.FromResult(huTypeStats);
        }



        private async Task LoadDataFromExcelAsync()
        {
            try
            {
                if (!File.Exists(_dataFilePath))
                {
                    // 如果文件不存在，创建一个空的Excel文件
                    await SaveDataToExcelAsync();
                    return;
                }

                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
                using var package = new ExcelPackage(new FileInfo(_dataFilePath));
                
                var recordsSheet = package.Workbook.Worksheets["胡牌记录"];
                if (recordsSheet == null) return;

                _records.Clear();
                _nextId = 1;

                // 从第二行开始读取数据（第一行是表头）
                for (int row = 2; row <= recordsSheet.Dimension?.End.Row; row++)
                {
                    var idCell = recordsSheet.Cells[row, 1].Value;
                    if (idCell == null) continue;

                    var record = new MahjongRecord
                    {
                        Id = Convert.ToInt32(idCell),
                        PlayerName = recordsSheet.Cells[row, 2].Value?.ToString() ?? "",
                        IsZhuangJia = recordsSheet.Cells[row, 3].Value?.ToString() == "是",
                        HuType = recordsSheet.Cells[row, 4].Value?.ToString() ?? "",
                        TileDetails = recordsSheet.Cells[row, 5].Value?.ToString() ?? "",
                        HuPai = recordsSheet.Cells[row, 6].Value?.ToString() ?? "",
                        RecordTime = DateTime.Parse(recordsSheet.Cells[row, 7].Value?.ToString() ?? DateTime.Now.ToString()),
                        Score = Convert.ToInt32(recordsSheet.Cells[row, 8].Value ?? 0),
                        Notes = recordsSheet.Cells[row, 9].Value?.ToString() ?? ""
                    };

                    _records.Add(record);
                    if (record.Id >= _nextId)
                        _nextId = record.Id + 1;
                }
            }
            catch (Exception ex)
            {
                // 如果读取失败，记录错误但继续运行
                System.Diagnostics.Debug.WriteLine($"加载Excel数据失败: {ex.Message}");
            }
        }

        public async Task SaveDataToExcelAsync()
        {
            try
            {
                await ExportToExcelAsync(_dataFilePath);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存Excel数据失败: {ex.Message}");
            }
        }

        public async Task ExportToExcelAsync(string filePath)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using var package = new ExcelPackage();
            
            // 创建记录工作表
            var recordsSheet = package.Workbook.Worksheets.Add("胡牌记录");
            
            // 设置表头
            recordsSheet.Cells[1, 1].Value = "ID";
            recordsSheet.Cells[1, 2].Value = "玩家姓名";
            recordsSheet.Cells[1, 3].Value = "庄家";
            recordsSheet.Cells[1, 4].Value = "胡牌类型";
            recordsSheet.Cells[1, 5].Value = "牌面详情";
            recordsSheet.Cells[1, 6].Value = "胡牌";
            recordsSheet.Cells[1, 7].Value = "记录时间";
            recordsSheet.Cells[1, 8].Value = "得分";
            recordsSheet.Cells[1, 9].Value = "备注";

            // 填充数据
            for (int i = 0; i < _records.Count; i++)
            {
                var record = _records[i];
                var row = i + 2;
                
                recordsSheet.Cells[row, 1].Value = record.Id;
                recordsSheet.Cells[row, 2].Value = record.PlayerName;
                recordsSheet.Cells[row, 3].Value = record.IsZhuangJia ? "是" : "否";
                recordsSheet.Cells[row, 4].Value = record.HuType;
                recordsSheet.Cells[row, 5].Value = record.TileDetails;
                recordsSheet.Cells[row, 6].Value = record.HuPai;
                recordsSheet.Cells[row, 7].Value = record.RecordTime.ToString("yyyy-MM-dd HH:mm:ss");
                recordsSheet.Cells[row, 8].Value = record.Score;
                recordsSheet.Cells[row, 9].Value = record.Notes;
            }

            // 创建统计工作表
            var statsSheet = package.Workbook.Worksheets.Add("玩家统计");
            
            // 设置统计表头
            statsSheet.Cells[1, 1].Value = "玩家姓名";
            statsSheet.Cells[1, 2].Value = "总胡牌次数";
            statsSheet.Cells[1, 3].Value = "总得分";
            statsSheet.Cells[1, 4].Value = "平均得分";

            var playerStats = await GetPlayerStatisticsAsync();
            for (int i = 0; i < playerStats.Count; i++)
            {
                var player = playerStats[i];
                var row = i + 2;
                
                statsSheet.Cells[row, 1].Value = player.Name;
                statsSheet.Cells[row, 2].Value = player.TotalWins;
                statsSheet.Cells[row, 3].Value = player.TotalScore;
                statsSheet.Cells[row, 4].Value = player.TotalWins > 0 ? (double)player.TotalScore / player.TotalWins : 0;
            }

            // 创建胡牌类型统计工作表
            var huTypeSheet = package.Workbook.Worksheets.Add("胡牌类型统计");
            
            // 设置胡牌类型统计表头
            huTypeSheet.Cells[1, 1].Value = "胡牌类型";
            huTypeSheet.Cells[1, 2].Value = "出现次数";
            huTypeSheet.Cells[1, 3].Value = "基础分值";

            var huTypeStats = _records.GroupBy(r => r.HuType)
                .Select(g => new { HuType = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ToList();

            for (int i = 0; i < huTypeStats.Count; i++)
            {
                var stat = huTypeStats[i];
                var row = i + 2;
                var huType = _huTypes.FirstOrDefault(ht => ht.Name == stat.HuType);
                var baseScore = huType?.BaseScore ?? 0;
                
                huTypeSheet.Cells[row, 1].Value = stat.HuType;
                huTypeSheet.Cells[row, 2].Value = stat.Count;
                huTypeSheet.Cells[row, 3].Value = baseScore;
            }

            // 设置列宽
            recordsSheet.Cells.AutoFitColumns();
            statsSheet.Cells.AutoFitColumns();
            huTypeSheet.Cells.AutoFitColumns();

            // 保存文件
            await package.SaveAsAsync(new FileInfo(filePath));
        }
    }
}
