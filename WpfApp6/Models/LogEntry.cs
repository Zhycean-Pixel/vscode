namespace WpfApp6.Models
{
    /// <summary>
    /// 日志条目模型
    /// </summary>
    public class LogEntry
    {
        public string Timestamp { get; set; }
        public string Message { get; set; }
        public string FullText => $"[{Timestamp}] {Message}";
    }
}
