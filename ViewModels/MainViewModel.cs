using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using MahjongRecorder.Models;
using MahjongRecorder.Services;
using Microsoft.Win32;

namespace MahjongRecorder.ViewModels
{
    public class MainViewModel : BaseViewModel
    {
        private readonly IDataService _dataService;
        private string _selectedPlayer = string.Empty;
        private bool _isZhuangJia = false; // 是否为庄家
        private HuType? _selectedHuType;
        private string _tileDetails = string.Empty;
        private string _notes = string.Empty;
        private int _score = 1;
        private bool _isLoading = false;
        private MahjongRecord? _selectedRecord;

        public MainViewModel(IDataService dataService)
        {
            _dataService = dataService;
            
            // 初始化默认玩家
            DefaultPlayers = new ObservableCollection<string>
            {
                "张昊", "刘心宇", "王琨", "杨坤"
            };

            // 初始化麻将牌
            InitializeMahjongTiles();

            // 初始化命令
            AddRecordCommand = new RelayCommand(async _ => await AddRecordAsync());
            ExportToExcelCommand = new RelayCommand(async _ => await ExportToExcelAsync());
            RefreshDataCommand = new RelayCommand(async _ => await RefreshDataAsync());
            DeleteRecordCommand = new RelayCommand(async record => await DeleteRecordAsync(record));
            FilterByPlayerCommand = new RelayCommand(async _ => await FilterByPlayerAsync());
            SelectTileCommand = new RelayCommand(tile => SelectTile(tile));
            DeselectTileCommand = new RelayCommand(tile => DeselectTile(tile));
            ClearSelectedTilesCommand = new RelayCommand(_ => ClearSelectedTiles());
            SelectHuPaiCommand = new RelayCommand(tile => SelectHuPai(tile));
            HuPaiCommand = new RelayCommand(_ => HuPai());
            DiagnoseDataCommand = new RelayCommand(async _ => await DiagnoseDataAsync());
            RepairDataCommand = new RelayCommand(async _ => await RepairDataAsync());

            // 加载初始数据
            _ = LoadInitialDataAsync();
        }

        public ObservableCollection<string> DefaultPlayers { get; }
        public ObservableCollection<MahjongRecord> Records { get; } = new();
        public ObservableCollection<Player> PlayerStatistics { get; } = new();
        public ObservableCollection<HuType> HuTypes { get; } = new();
        public ObservableCollection<HuTypeStatistics> HuTypeStatistics { get; } = new();
        public ObservableCollection<MahjongTile> AvailableTiles { get; } = new();
        public ObservableCollection<MahjongTile> SelectedTiles { get; } = new();
        public ObservableCollection<MahjongTile> WanTiles { get; } = new();
        public ObservableCollection<MahjongTile> TongTiles { get; } = new();
        public ObservableCollection<MahjongTile> TiaoTiles { get; } = new();
        public ObservableCollection<MahjongTile> ZiTiles { get; } = new();

        public string SelectedPlayer
        {
            get => _selectedPlayer;
            set => SetProperty(ref _selectedPlayer, value);
        }

        public bool IsZhuangJia
        {
            get => _isZhuangJia;
            set => SetProperty(ref _isZhuangJia, value);
        }

        public HuType? SelectedHuType
        {
            get => _selectedHuType;
            set => SetProperty(ref _selectedHuType, value);
        }

        public string TileDetails
        {
            get => _tileDetails;
            set => SetProperty(ref _tileDetails, value);
        }

        public string Notes
        {
            get => _notes;
            set => SetProperty(ref _notes, value);
        }

        public int Score
        {
            get => _score;
            set => SetProperty(ref _score, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public MahjongRecord? SelectedRecord
        {
            get => _selectedRecord;
            set => SetProperty(ref _selectedRecord, value);
        }

        public ICommand AddRecordCommand { get; }
        public ICommand ExportToExcelCommand { get; }
        public ICommand RefreshDataCommand { get; }
        public ICommand DeleteRecordCommand { get; }
        public ICommand FilterByPlayerCommand { get; }
        public ICommand SelectTileCommand { get; }
        public ICommand DeselectTileCommand { get; }
        public ICommand ClearSelectedTilesCommand { get; }
        public ICommand SelectHuPaiCommand { get; }
        public ICommand HuPaiCommand { get; }
        public ICommand DiagnoseDataCommand { get; }
        public ICommand RepairDataCommand { get; }
        
        // 烟花动画事件
        public event Action? ZhangHaoWon;
        
        protected virtual void OnZhangHaoWon()
        {
            ZhangHaoWon?.Invoke();
        }

        private async Task LoadInitialDataAsync()
        {
            try
            {
                IsLoading = true;
                
                // 加载胡牌类型
                var huTypes = await _dataService.GetHuTypesAsync();
                HuTypes.Clear();
                foreach (var huType in huTypes)
                {
                    HuTypes.Add(huType);
                }

                // 加载记录
                await RefreshDataAsync();

                // 设置默认选择
                if (DefaultPlayers.Count > 0)
                    SelectedPlayer = DefaultPlayers[0];
                if (HuTypes.Count > 0)
                    SelectedHuType = HuTypes[0];
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载数据时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task AddRecordAsync()
        {
            if (string.IsNullOrWhiteSpace(SelectedPlayer))
            {
                MessageBox.Show("请选择玩家姓名", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            
            // 检查是否是张昊赢了，如果是则触发烟花动画
            bool isZhangHaoWin = SelectedPlayer == "张昊";

            if (SelectedHuType == null)
            {
                MessageBox.Show("请选择胡牌类型", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (SelectedTiles.Count == 0)
            {
                MessageBox.Show("请选择至少一张牌", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var tileDetails = string.Join("、", SelectedTiles.Select(t => t.Name));
                
                // 调试信息
                System.Diagnostics.Debug.WriteLine($"添加记录:");
                System.Diagnostics.Debug.WriteLine($"  玩家姓名: {SelectedPlayer}");
                System.Diagnostics.Debug.WriteLine($"  庄家状态: {IsZhuangJia}");
                System.Diagnostics.Debug.WriteLine($"  胡牌类型: {SelectedHuType?.Name ?? "未选择"}");
                System.Diagnostics.Debug.WriteLine($"  牌面详情: {tileDetails}");
                System.Diagnostics.Debug.WriteLine($"  胡牌: {GetHuPaiTileName()}");
                System.Diagnostics.Debug.WriteLine($"  得分: {Score}");
                System.Diagnostics.Debug.WriteLine($"  备注: {Notes}");
                
                var record = new MahjongRecord
                {
                    PlayerName = SelectedPlayer,
                    IsZhuangJia = IsZhuangJia,
                    HuType = SelectedHuType?.Name ?? "",
                    TileDetails = tileDetails,
                    HuPai = GetHuPaiTileName(), // 获取胡牌名称
                    Score = Score,
                    Notes = Notes
                };

                await _dataService.AddRecordAsync(record);
                
                // 如果玩家名字不在默认列表中，则添加进去
                if (!string.IsNullOrWhiteSpace(SelectedPlayer) && !DefaultPlayers.Contains(SelectedPlayer))
                {
                    DefaultPlayers.Add(SelectedPlayer);
                }
                
                // 清空输入
                ClearSelectedTiles();
                Notes = string.Empty;
                Score = 1;

                // 刷新数据
                await RefreshDataAsync();
                
                // 如果是张昊赢了，触发烟花动画事件
                if (isZhangHaoWin)
                {
                    OnZhangHaoWon();
                }
                
                MessageBox.Show("记录添加成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"添加记录时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task ExportToExcelAsync()
        {
            try
            {
                var saveFileDialog = new SaveFileDialog
                {
                    Filter = "Excel文件 (*.xlsx)|*.xlsx",
                    FileName = $"麻将记录_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    IsLoading = true;
                    await _dataService.ExportToExcelAsync(saveFileDialog.FileName);
                    MessageBox.Show($"数据已成功导出到: {saveFileDialog.FileName}", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导出Excel时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task RefreshDataAsync()
        {
            try
            {
                IsLoading = true;
                
                // 加载记录
                var records = await _dataService.GetAllRecordsAsync();
                Records.Clear();
                foreach (var record in records)
                {
                    Records.Add(record);
                }

                // 加载玩家统计
                var playerStats = await _dataService.GetPlayerStatisticsAsync();
                PlayerStatistics.Clear();
                foreach (var stat in playerStats)
                {
                    PlayerStatistics.Add(stat);
                }

                // 加载胡牌类型统计
                var huTypeStats = await _dataService.GetHuTypeStatisticsAsync();
                HuTypeStatistics.Clear();
                foreach (var stat in huTypeStats)
                {
                    HuTypeStatistics.Add(stat);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"刷新数据时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task DeleteRecordAsync(object? parameter)
        {
            if (parameter is MahjongRecord record)
            {
                var result = MessageBox.Show($"确定要删除这条记录吗？\n玩家: {record.PlayerName}\n胡牌类型: {record.HuType}", 
                    "确认删除", MessageBoxButton.YesNo, MessageBoxImage.Question);
                
                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        await _dataService.DeleteRecordAsync(record.Id);
                        await RefreshDataAsync();
                        MessageBox.Show("记录删除成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"删除记录时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private async Task FilterByPlayerAsync()
        {
            if (SelectedRecord == null)
            {
                MessageBox.Show("请先选择一条记录，然后点击筛选按钮", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                IsLoading = true;
                
                var playerName = SelectedRecord.PlayerName;
                if (string.IsNullOrWhiteSpace(playerName))
                {
                    MessageBox.Show("选中的记录没有玩家姓名", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 获取筛选后的记录
                var records = await _dataService.GetRecordsByPlayerAsync(playerName);
                
                // 显示筛选结果
                if (records.Count > 0)
                {
                    Records.Clear();
                    foreach (var record in records)
                    {
                        Records.Add(record);
                    }
                    
                    MessageBox.Show($"成功找到 {records.Count} 条玩家 '{playerName}' 的记录。", 
                        "筛选成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show($"没有找到玩家 '{playerName}' 的其他记录。", 
                        "筛选结果", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"筛选数据时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void InitializeMahjongTiles()
        {
            // 万子
            for (int i = 1; i <= 9; i++)
            {
                var tile = new MahjongTile { Name = $"{i}万", DisplayName = $"{i}万", Category = "万子" };
                AvailableTiles.Add(tile);
                WanTiles.Add(tile);
            }

            // 筒子
            for (int i = 1; i <= 9; i++)
            {
                var tile = new MahjongTile { Name = $"{i}筒", DisplayName = $"{i}筒", Category = "筒子" };
                AvailableTiles.Add(tile);
                TongTiles.Add(tile);
            }

            // 条子
            for (int i = 1; i <= 9; i++)
            {
                var tile = new MahjongTile { Name = $"{i}条", DisplayName = $"{i}条", Category = "条子" };
                AvailableTiles.Add(tile);
                TiaoTiles.Add(tile);
            }

            // 字牌
            var ziTiles = new[] { "东", "南", "西", "北", "中", "发", "白" };
            foreach (var zi in ziTiles)
            {
                var tile = new MahjongTile { Name = zi, DisplayName = zi, Category = "字牌" };
                AvailableTiles.Add(tile);
                ZiTiles.Add(tile);
            }
        }

        private void SelectTile(object? parameter)
        {
            if (parameter is MahjongTile tile)
            {
                if (!SelectedTiles.Any(t => t.Name == tile.Name))
                {
                    var selectedTile = new MahjongTile
                    {
                        Name = tile.Name,
                        DisplayName = tile.DisplayName,
                        Category = tile.Category,
                        IsSelected = true,
                        IsHuPai = false // 新选择的牌默认不是胡牌
                    };
                    SelectedTiles.Add(selectedTile);
                }
            }
        }

        private void DeselectTile(object? parameter)
        {
            if (parameter is MahjongTile tile)
            {
                var selectedTile = SelectedTiles.FirstOrDefault(t => t.Name == tile.Name);
                if (selectedTile != null)
                {
                    SelectedTiles.Remove(selectedTile);
                }
            }
        }

        private void ClearSelectedTiles()
        {
            SelectedTiles.Clear();
        }

        /// <summary>
        /// 选择胡牌
        /// </summary>
        private void SelectHuPai(object? parameter)
        {
            Console.WriteLine("=== SelectHuPai 方法被调用 ===");
            Console.WriteLine($"参数类型: {parameter?.GetType().Name ?? "null"}");
            Console.WriteLine($"参数内容: {parameter}");
            
            if (parameter is MahjongTile tile)
            {
                Console.WriteLine($"选择胡牌: {tile.DisplayName}");
                Console.WriteLine($"胡牌名称: {tile.Name}");
                Console.WriteLine($"胡牌类别: {tile.Category}");
                
                // 重置所有牌的胡牌状态
                Console.WriteLine("重置所有牌的胡牌状态:");
                foreach (var selectedTile in SelectedTiles)
                {
                    selectedTile.IsHuPai = false;
                    Console.WriteLine($"  重置 {selectedTile.DisplayName} 的胡牌状态为 false");
                }
                
                // 在SelectedTiles中找到对应的牌并设置胡牌状态
                var targetTile = SelectedTiles.FirstOrDefault(t => t.Name == tile.Name);
                if (targetTile != null)
                {
                    targetTile.IsHuPai = true;
                    Console.WriteLine($"  设置 {targetTile.DisplayName} 的胡牌状态为 true");
                    
                    // 强制刷新UI
                    OnPropertyChanged(nameof(SelectedTiles));
                    Console.WriteLine("已调用 OnPropertyChanged");
                }
                else
                {
                    Console.WriteLine($"  警告：在SelectedTiles中找不到 {tile.DisplayName}");
                    Console.WriteLine("SelectedTiles中的牌:");
                    foreach (var st in SelectedTiles)
                    {
                        Console.WriteLine($"    {st.DisplayName} ({st.Name})");
                    }
                }
            }
            else
            {
                Console.WriteLine("参数不是 MahjongTile 类型");
            }
            Console.WriteLine("=== SelectHuPai 方法结束 ===\n");
        }

        /// <summary>
        /// 胡牌操作
        /// </summary>
        private void HuPai()
        {
            var huPaiTile = SelectedTiles.FirstOrDefault(t => t.IsHuPai);
            if (huPaiTile != null)
            {
                // 更新牌面详情为胡牌
                TileDetails = huPaiTile.Name;
                
                // 调试信息
                System.Diagnostics.Debug.WriteLine($"胡牌操作开始:");
                System.Diagnostics.Debug.WriteLine($"  选择的胡牌: {huPaiTile.DisplayName}");
                System.Diagnostics.Debug.WriteLine($"  胡牌类别: {huPaiTile.Category}");
                System.Diagnostics.Debug.WriteLine($"  胡牌名称: {huPaiTile.Name}");
                System.Diagnostics.Debug.WriteLine($"  庄家状态: {IsZhuangJia}");
                System.Diagnostics.Debug.WriteLine($"  胡牌类型: {SelectedHuType?.Name ?? "未选择"}");
                System.Diagnostics.Debug.WriteLine($"  SelectedHuType对象: {SelectedHuType}");
                System.Diagnostics.Debug.WriteLine($"  HuTypes集合内容:");
                foreach (var huType in HuTypes)
                {
                    System.Diagnostics.Debug.WriteLine($"    {huType.Name}");
                }
                
                // 自动计算分数
                var calculatedScore = CalculateScore(huPaiTile);
                Score = calculatedScore;
                
                System.Diagnostics.Debug.WriteLine($"  计算完成，设置Score为: {calculatedScore}");
                
                MessageBox.Show($"已选择胡牌：{huPaiTile.DisplayName}\n自动计算得分：{calculatedScore}", "胡牌选择", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("请先选择一张牌作为胡牌", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// 计算胡牌得分
        /// </summary>
        private int CalculateScore(MahjongTile huPaiTile)
        {
            Console.WriteLine("=== 开始计算胡牌得分 ===");
            Console.WriteLine($"输入参数:");
            Console.WriteLine($"  胡牌名称: {huPaiTile.Name}");
            Console.WriteLine($"  胡牌显示名称: {huPaiTile.DisplayName}");
            Console.WriteLine($"  胡牌类别: {huPaiTile.Category}");
            Console.WriteLine($"  庄家状态: {IsZhuangJia}");
            Console.WriteLine($"  胡牌类型: {SelectedHuType?.Name ?? "未选择"}");
            
            int tileScore = 0;
            int multiplier = 1;
            
            // 1. 胡牌基础得分
            Console.WriteLine("\n--- 步骤1: 计算胡牌基础得分 ---");
            if (huPaiTile.Category == "万子")
            {
                Console.WriteLine($"  类别为万子，尝试解析数字...");
                var numberStr = huPaiTile.Name.Replace("万", "");
                Console.WriteLine($"  替换后字符串: '{numberStr}'");
                if (int.TryParse(numberStr, out int number))
                {
                    tileScore = number * 3;
                    Console.WriteLine($"  解析成功: {number} × 3 = {tileScore}");
                }
                else
                {
                    Console.WriteLine($"  解析失败: 无法将 '{numberStr}' 转换为数字");
                }
            }
            else if (huPaiTile.Category == "筒子")
            {
                Console.WriteLine($"  类别为筒子，尝试解析数字...");
                var numberStr = huPaiTile.Name.Replace("筒", "");
                Console.WriteLine($"  替换后字符串: '{numberStr}'");
                if (int.TryParse(numberStr, out int number))
                {
                    tileScore = number * 3;
                    Console.WriteLine($"  解析成功: {number} × 3 = {tileScore}");
                }
                else
                {
                    Console.WriteLine($"  解析失败: 无法将 '{numberStr}' 转换为数字");
                }
            }
            else if (huPaiTile.Category == "条子")
            {
                Console.WriteLine($"  类别为条子，尝试解析数字...");
                var numberStr = huPaiTile.Name.Replace("条", "");
                Console.WriteLine($"  替换后字符串: '{numberStr}'");
                if (int.TryParse(numberStr, out int number))
                {
                    tileScore = number * 3;
                    Console.WriteLine($"  解析成功: {number} × 3 = {tileScore}");
                }
                else
                {
                    Console.WriteLine($"  解析失败: 无法将 '{numberStr}' 转换为数字");
                }
            }
            else if (huPaiTile.Category == "字牌")
            {
                Console.WriteLine($"  类别为字牌，固定得分: 10 × 3 = 30");
                tileScore = 10 * 3;
            }
            else
            {
                Console.WriteLine($"  未知类别: {huPaiTile.Category}");
            }
            
            Console.WriteLine($"  胡牌基础得分结果: {tileScore}");
            
            // 2. 胡牌类型倍数
            Console.WriteLine("\n--- 步骤2: 确定胡牌类型倍数 ---");
            if (SelectedHuType?.Name == "平胡")
            {
                multiplier = 1;
                Console.WriteLine($"  胡牌类型为平胡，倍数 = 1");
            }
            else if (SelectedHuType?.Name == "自摸")
            {
                multiplier = 2;
                Console.WriteLine($"  胡牌类型为自摸，倍数 = 2");
            }
            else if (!string.IsNullOrEmpty(SelectedHuType?.Name))
            {
                multiplier = 4;
                Console.WriteLine($"  胡牌类型为 {SelectedHuType.Name}，倍数 = 4");
            }
            else
            {
                multiplier = 1;
                Console.WriteLine($"  未选择胡牌类型，默认倍数 = 1");
            }
            
            // 3. 计算最终得分
            Console.WriteLine("\n--- 步骤3: 计算倍数后得分 ---");
            int multipliedScore = tileScore * multiplier;
            Console.WriteLine($"  计算: {tileScore} × {multiplier} = {multipliedScore}");
            
            // 4. 庄家额外得分
            Console.WriteLine("\n--- 步骤4: 计算庄家额外得分 ---");
            int finalScore = multipliedScore;
            if (IsZhuangJia)
            {
                finalScore += 15;
                Console.WriteLine($"  庄家额外得分: {multipliedScore} + 15 = {finalScore}");
            }
            else
            {
                Console.WriteLine($"  非庄家，无额外得分: {multipliedScore}");
            }
            
            // 最终结果
            Console.WriteLine("\n=== 计分完成 ===");
            Console.WriteLine($"最终得分: {finalScore}");
            Console.WriteLine("================\n");
            
            return finalScore;
        }

        /// <summary>
        /// 获取胡牌名称
        /// </summary>
        private string GetHuPaiTileName()
        {
            var huPaiTile = SelectedTiles.FirstOrDefault(t => t.IsHuPai);
            return huPaiTile?.DisplayName ?? "";
        }

        private async Task DiagnoseDataAsync()
        {
            try
            {
                IsLoading = true;
                var repairService = new DataRepairService(_dataService);
                var diagnosis = await repairService.DiagnoseDataIssuesAsync();
                
                MessageBox.Show(diagnosis, "数据诊断报告", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"诊断数据时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task RepairDataAsync()
        {
            try
            {
                var result = MessageBox.Show("确定要修复数据问题吗？这将自动清理玩家姓名中的空格和特殊字符，并清理无效的玩家姓名。", 
                    "确认修复", MessageBoxButton.YesNo, MessageBoxImage.Question);
                
                if (result == MessageBoxResult.Yes)
                {
                    IsLoading = true;
                    
                    // 执行数据修复
                    var repairService = new DataRepairService(_dataService);
                    var repairReport = await repairService.RepairDataIssuesAsync();
                    
                    // 清理无效的玩家姓名
                    var cleanupReport = CleanupInvalidPlayerNamesAsync();
                    
                    // 合并修复报告
                    var fullReport = repairReport + "\n\n" + cleanupReport;
                    
                    MessageBox.Show(fullReport, "数据修复报告", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // 修复后刷新数据
                    await RefreshDataAsync();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"修复数据时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 清理无效的玩家姓名（记录表中不存在的玩家）
        /// </summary>
        private string CleanupInvalidPlayerNamesAsync()
        {
            try
            {
                // 获取当前记录表中所有实际存在的玩家名字
                var existingPlayerNames = Records
                    .Select(r => r.PlayerName?.Trim())
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct()
                    .ToHashSet();

                // 获取默认玩家列表的副本，避免在遍历时修改集合
                var playersToRemove = new List<string>();
                
                foreach (var playerName in DefaultPlayers)
                {
                    // 如果玩家名字不在记录表中，且不是预设的默认玩家，则标记为删除
                    if (!existingPlayerNames.Contains(playerName.Trim()) && 
                        !IsPresetPlayer(playerName))
                    {
                        playersToRemove.Add(playerName);
                    }
                }

                // 删除无效的玩家名字
                foreach (var playerName in playersToRemove)
                {
                    DefaultPlayers.Remove(playerName);
                }

                // 如果当前选中的玩家被删除了，重置选择
                if (!string.IsNullOrWhiteSpace(SelectedPlayer) && 
                    !DefaultPlayers.Contains(SelectedPlayer))
                {
                    SelectedPlayer = DefaultPlayers.Count > 0 ? DefaultPlayers[0] : string.Empty;
                }

                // 返回清理报告
                if (playersToRemove.Count > 0)
                {
                    return $"玩家姓名清理完成：\n删除了 {playersToRemove.Count} 个无效的玩家姓名：\n{string.Join("\n", playersToRemove)}";
                }
                else
                {
                    return "玩家姓名清理完成：没有发现无效的玩家姓名";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"清理无效玩家名字时出错: {ex.Message}");
                return $"玩家姓名清理失败：{ex.Message}";
            }
        }

        /// <summary>
        /// 判断是否为预设的默认玩家
        /// </summary>
        private bool IsPresetPlayer(string playerName)
        {
            var presetPlayers = new[] { "张昊", "刘心宇", "王琨", "杨坤" };
            return presetPlayers.Contains(playerName);
        }
    }
}
