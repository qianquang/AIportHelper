using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace WpfApp1.Controls
{
    /// <summary>
    /// 命令管理器 — 编排层
    /// 协调 LayoutState（结果）和命令栈（步骤），提供保存/加载/撤回/重做
    /// </summary>
    public class CommandManager
    {
        private readonly Stack<ControlCommand> _undoStack = new();
        private readonly Stack<ControlCommand> _redoStack = new();

        private readonly Func<ControlDescriptor, UIElement> _factory;
        private readonly Panel _panel;

        /// <summary>
        /// 布局结果状态（保存/加载的数据源）
        /// </summary>
        public LayoutState State { get; } = new();

        public bool CanUndo => _undoStack.Count > 0;
        public bool CanRedo => _redoStack.Count > 0;

        /// <summary>
        /// 创建命令管理器
        /// </summary>
        /// <param name="factory">从描述创建 UIElement 的工厂方法</param>
        /// <param name="panel">控件所在的面板</param>
        public CommandManager(Func<ControlDescriptor, UIElement> factory, Panel panel)
        {
            _factory = factory;
            _panel = panel;
        }

        /// <summary>
        /// 创建并执行一个添加控件的命令
        /// </summary>
        /// <param name="descriptor">控件描述</param>
        public void Execute(ControlDescriptor descriptor)
        {
            var element = _factory(descriptor);
            var command = new ControlCommand(descriptor, element, _panel, State, _panel.Children.Count);
            command.Execute();

            _undoStack.Push(command);
            _redoStack.Clear();
        }

        /// <summary>
        /// 撤回最后一步操作
        /// </summary>
        public bool Undo()
        {
            if (!CanUndo) return false;

            var command = _undoStack.Pop();
            command.Undo();
            _redoStack.Push(command);
            return true;
        }

        /// <summary>
        /// 重做最后一步撤回
        /// </summary>
        public bool Redo()
        {
            if (!CanRedo) return false;

            var command = _redoStack.Pop();
            command.Redo();
            _undoStack.Push(command);
            return true;
        }

        /// <summary>
        /// 保存当前布局到 JSON 文件
        /// </summary>
        public void Save(string path)
        {
            var json = State.ToJson();
            File.WriteAllText(path, json);
        }

        /// <summary>
        /// 从 JSON 加载布局，重建面板和撤回栈
        /// </summary>
        public void Load(string json)
        {
            var loadedState = LayoutState.FromJson(json);

            // 清空当前状态
            _panel.Children.Clear();
            _undoStack.Clear();
            _redoStack.Clear();
            State.Clear();

            // 从加载的结果重建 UI 和撤回栈
            foreach (var descriptor in loadedState.Controls)
            {
                var element = _factory(descriptor);
                var command = new ControlCommand(descriptor, element, _panel, State, _panel.Children.Count);
                command.Execute();
                _undoStack.Push(command);
            }
        }

        /// <summary>
        /// 清除所有状态
        /// </summary>
        public void Clear()
        {
            _panel.Children.Clear();
            _undoStack.Clear();
            _redoStack.Clear();
            State.Clear();
        }
    }
}
