namespace WpfApp1.Controls
{
    /// <summary>
    /// 可序列化的控件描述，捕获创建时的全部参数
    /// </summary>
    public class ControlDescriptor
    {
        public string ControlType { get; set; } = "";
        public string Text { get; set; } = "";
        public string ParsingMethod { get; set; } = "";
        public string Order { get; set; } = "";
        public int StartIndex { get; set; }
        public int EndIndex { get; set; }
        public int Unit { get; set; } = 1;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
