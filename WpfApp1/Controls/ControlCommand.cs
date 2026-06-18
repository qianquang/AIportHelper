using System.Windows;
using System.Windows.Controls;

namespace WpfApp1.Controls
{
    /// <summary>
    /// 控件操作命令 — 步骤层
    /// 负责执行/撤回/重做控件操作，同步更新 LayoutState
    /// </summary>
    public class ControlCommand
    {
        /// <summary>
        /// 此命令关联的控件描述
        /// </summary>
        public ControlDescriptor Descriptor { get; }

        /// <summary>
        /// 此命令创建的 UI 元素（撤回时需要引用它来从面板移除）
        /// </summary>
        public UIElement Element { get; }

        private readonly Panel _panel;
        private readonly LayoutState _state;
        private readonly int _index;

        /// <summary>
        /// 创建一个添加控件的命令
        /// </summary>
        /// <param name="descriptor">控件描述</param>
        /// <param name="element">已创建的 UI 元素</param>
        /// <param name="panel">目标面板</param>
        /// <param name="state">布局状态（结果层）</param>
        /// <param name="index">插入位置</param>
        public ControlCommand(ControlDescriptor descriptor, UIElement element,
                              Panel panel, LayoutState state, int index)
        {
            Descriptor = descriptor;
            Element = element;
            _panel = panel;
            _state = state;
            _index = index;
        }

        /// <summary>
        /// 执行：将控件添加到面板，同步到 LayoutState
        /// </summary>
        public void Execute()
        {
            if (_index >= 0 && _index < _panel.Children.Count)
                _panel.Children.Insert(_index, Element);
            else
                _panel.Children.Add(Element);

            _state.Add(Descriptor);
        }

        /// <summary>
        /// 撤回：从面板移除控件，同步到 LayoutState
        /// </summary>
        public void Undo()
        {
            var index = _panel.Children.IndexOf(Element);
            if (index >= 0)
            {
                _panel.Children.RemoveAt(index);
                _state.RemoveAt(index);
            }
        }

        /// <summary>
        /// 重新执行（重做）
        /// </summary>
        public void Redo()
        {
            Execute();
        }
    }
}
