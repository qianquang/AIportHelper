using System.Text.Json;

namespace WpfApp1.Controls
{
    /// <summary>
    /// 布局结果状态 — 当前界面上所有控件的有序描述
    /// 用于保存/加载，是唯一的数据源
    /// </summary>
    public class LayoutState
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        private readonly List<ControlDescriptor> _controls = [];

        /// <summary>
        /// 当前控件描述列表（只读）
        /// </summary>
        public IReadOnlyList<ControlDescriptor> Controls => _controls;

        /// <summary>
        /// 控件数量
        /// </summary>
        public int Count => _controls.Count;

        /// <summary>
        /// 添加一个控件描述到列表末尾
        /// </summary>
        public void Add(ControlDescriptor descriptor)
        {
            _controls.Add(descriptor);
        }

        /// <summary>
        /// 在指定位置插入一个控件描述
        /// </summary>
        public void Insert(int index, ControlDescriptor descriptor)
        {
            if (index >= 0 && index <= _controls.Count)
                _controls.Insert(index, descriptor);
            else
                _controls.Add(descriptor);
        }

        /// <summary>
        /// 移除指定位置的控件描述
        /// </summary>
        public bool RemoveAt(int index)
        {
            if (index < 0 || index >= _controls.Count)
                return false;

            _controls.RemoveAt(index);
            return true;
        }

        /// <summary>
        /// 清空所有控件描述
        /// </summary>
        public void Clear()
        {
            _controls.Clear();
        }

        /// <summary>
        /// 序列化为 JSON 字符串
        /// </summary>
        public string ToJson()
        {
            return JsonSerializer.Serialize(_controls, JsonOptions);
        }

        /// <summary>
        /// 从 JSON 字符串加载
        /// </summary>
        public static LayoutState FromJson(string json)
        {
            var state = new LayoutState();
            var controls = JsonSerializer.Deserialize<List<ControlDescriptor>>(json);
            if (controls != null)
            {
                state._controls.AddRange(controls);
            }
            return state;
        }
    }
}
