using System;

namespace MahjongRecorder.Models
{
    public class MahjongRecord
    {
        public int Id { get; set; }
        public string PlayerName { get; set; } = string.Empty;
        public bool IsZhuangJia { get; set; } = false; // 是否为庄家
        public string HuType { get; set; } = string.Empty;
        public string TileDetails { get; set; } = string.Empty;
        public string HuPai { get; set; } = string.Empty; // 胡牌字段
        public DateTime RecordTime { get; set; }
        public int Score { get; set; }
        public string Notes { get; set; } = string.Empty;
    }

    public class Player
    {
        public string Name { get; set; } = string.Empty;
        public int TotalWins { get; set; }
        public int TotalScore { get; set; }
        public double AverageScore => TotalWins > 0 ? (double)TotalScore / TotalWins : 0;
    }

    public class HuType
    {
        public string Name { get; set; } = string.Empty;
        public int BaseScore { get; set; }
    }

    public class HuTypeStatistics
    {
        public string HuType { get; set; } = string.Empty;
        public int Count { get; set; }
        public int BaseScore { get; set; }
    }

    public class MahjongTile
    {
        public string Name { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public bool IsSelected { get; set; } = false;
        public bool IsHuPai { get; set; } = false; // 是否为胡牌
    }
}
