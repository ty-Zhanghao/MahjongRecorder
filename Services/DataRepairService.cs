using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MahjongRecorder.Models;

namespace MahjongRecorder.Services
{
    public class DataRepairService
    {
        private readonly IDataService _dataService;

        public DataRepairService(IDataService dataService)
        {
            _dataService = dataService;
        }

        /// <summary>
        /// 诊断数据问题
        /// </summary>
        public async Task<string> DiagnoseDataIssuesAsync()
        {
            try
            {
                var allRecords = await _dataService.GetAllRecordsAsync();
                var report = new List<string>();

                report.Add("=== 数据诊断报告 ===");
                report.Add($"总记录数: {allRecords.Count}");

                if (allRecords.Count == 0)
                {
                    report.Add("没有找到任何记录");
                    return string.Join("\n", report);
                }

                // 分析玩家姓名
                var playerGroups = allRecords.GroupBy(r => r.PlayerName).ToList();
                report.Add($"玩家数量: {playerGroups.Count}");
                report.Add("");

                report.Add("玩家详情:");
                foreach (var group in playerGroups.OrderBy(g => g.Key))
                {
                    var playerName = group.Key;
                    var recordCount = group.Count();
                    var hasWhitespace = !string.IsNullOrWhiteSpace(playerName) && playerName != playerName.Trim();
                    var isEmpty = string.IsNullOrWhiteSpace(playerName);
                    
                    report.Add($"  '{playerName}' ({recordCount} 条记录)");
                    if (hasWhitespace)
                        report.Add($"    ⚠️ 包含空格");
                    if (isEmpty)
                        report.Add($"    ❌ 空名称");
                }

                // 检查默认玩家是否都有记录
                var defaultPlayers = new[] { "张昊", "刘心宇", "王琨", "杨坤" };
                report.Add("");
                report.Add("默认玩家记录检查:");
                foreach (var defaultPlayer in defaultPlayers)
                {
                    var hasRecords = playerGroups.Any(g => g.Key == defaultPlayer);
                    var recordCount = hasRecords ? playerGroups.First(g => g.Key == defaultPlayer).Count() : 0;
                    var status = hasRecords ? "✅" : "❌";
                    report.Add($"  {status} {defaultPlayer}: {recordCount} 条记录");
                }

                // 检查数据一致性
                report.Add("");
                report.Add("数据一致性检查:");
                var inconsistentPlayers = playerGroups.Where(g => 
                    string.IsNullOrWhiteSpace(g.Key) || 
                    g.Key != g.Key.Trim() ||
                    g.Key.Length == 0).ToList();

                if (inconsistentPlayers.Any())
                {
                    report.Add("  ⚠️ 发现不一致的玩家姓名:");
                    foreach (var group in inconsistentPlayers)
                    {
                        report.Add($"    '{group.Key}' ({group.Count()} 条记录)");
                    }
                }
                else
                {
                    report.Add("  ✅ 所有玩家姓名都一致");
                }

                return string.Join("\n", report);
            }
            catch (Exception ex)
            {
                return $"诊断数据时出错: {ex.Message}";
            }
        }

        /// <summary>
        /// 修复数据问题
        /// </summary>
        public async Task<string> RepairDataIssuesAsync()
        {
            try
            {
                var allRecords = await _dataService.GetAllRecordsAsync();
                var repairReport = new List<string>();
                var repairedCount = 0;

                repairReport.Add("=== 数据修复报告 ===");

                if (allRecords.Count == 0)
                {
                    repairReport.Add("没有找到需要修复的记录");
                    return string.Join("\n", repairReport);
                }

                // 修复玩家姓名问题
                foreach (var record in allRecords)
                {
                    var originalName = record.PlayerName;
                    var repairedName = record.PlayerName?.Trim();

                    if (string.IsNullOrWhiteSpace(repairedName))
                    {
                        repairedName = "未知玩家";
                        repairReport.Add($"记录 ID {record.Id}: 空名称 -> '{repairedName}'");
                        record.PlayerName = repairedName;
                        repairedCount++;
                    }
                    else if (repairedName != originalName)
                    {
                        repairReport.Add($"记录 ID {record.Id}: '{originalName}' -> '{repairedName}'");
                        record.PlayerName = repairedName;
                        repairedCount++;
                    }
                }

                if (repairedCount > 0)
                {
                    // 保存修复后的数据
                    await _dataService.SaveDataToExcelAsync();
                    repairReport.Add($"");
                    repairReport.Add($"修复完成，共修复 {repairedCount} 条记录");
                    repairReport.Add("数据已自动保存到Excel文件");
                }
                else
                {
                    repairReport.Add("没有发现需要修复的数据");
                }

                return string.Join("\n", repairReport);
            }
            catch (Exception ex)
            {
                return $"修复数据时出错: {ex.Message}";
            }
        }
    }
}
