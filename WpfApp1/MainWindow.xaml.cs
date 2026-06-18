using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Ports;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfApp1.Agents;
using WpfApp1.Controls;
using WpfApp1.Logging;

namespace WpfApp1
{
    /// <summary>
    /// 对话消息数据模型
    /// </summary>
    public class ChatMessage
    {
        public string Role { get; set; } = "";
        public string Message { get; set; } = "";
        public Brush Background { get; set; } = Brushes.Transparent;
        public HorizontalAlignment Alignment { get; set; } = HorizontalAlignment.Left;
    }

    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private IntentAgent _intentAgent = null!;
        private UIAgent _uiAgent = null!;
        private SerialPort? _serialPort;
        private CommandManager _commandManager = null!;
        private ObservableCollection<ChatMessage> _chatMessages = null!;
        private ILoggerFactory _loggerFactory = null!;
        private ILogger _logger = null!;

        public MainWindow()
        {
            InitializeComponent();

            InitializeLogging();
            InitializeCommandManager();
            InitializeChatMessages();
            InitializeAgent();
        }

        /// <summary>
        /// 初始化日志系统（控制台 + 文件）
        /// </summary>
        private void InitializeLogging()
        {
            var logDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
            Directory.CreateDirectory(logDirectory);
            var logFilePath = Path.Combine(logDirectory, $"agent_{DateTime.Now:yyyyMMdd}.log");

            _loggerFactory = LoggerFactory.Create(builder =>
            {
                builder.AddConsole();
                builder.AddProvider(new FileLoggerProvider(logFilePath));
                builder.SetMinimumLevel(LogLevel.Debug);
            });

            _logger = _loggerFactory.CreateLogger("Agent");
            _logger.LogInformation("=== Agent 日志系统初始化完成 ===");
            _logger.LogInformation("日志文件: {FilePath}", logFilePath);
        }

        /// <summary>
        /// 初始化聊天消息集合
        /// </summary>
        private void InitializeChatMessages()
        {
            _chatMessages = new ObservableCollection<ChatMessage>();
            ChatListBox.ItemsSource = _chatMessages;
        }

        /// <summary>
        /// 初始化命令管理器，用于撤回/重做/快照
        /// </summary>
        private void InitializeCommandManager()
        {
            _commandManager = new CommandManager(CreateControlFromDescriptor, DynamicControlsPanel);
        }

        /// <summary>
        /// 初始化 Agent：创建 Kernel、注册插件、创建 UIAgent 和 IntentAgent
        /// </summary>
        private void InitializeAgent()
        {
            // DeepSeek API 配置（兼容 OpenAI 接口）
            var apiKey = "YOUR_API_KEY_HERE";
            var modelId = "deepseek-v4-flash";
            var baseUrl = "https://api.deepseek.com";

            var builder = Kernel.CreateBuilder();

            // 注册 OpenAI 兼容的聊天补全服务
            builder.AddOpenAIChatCompletion(modelId, new Uri(baseUrl), apiKey);

            // 注册工具调用日志过滤器（自动拦截所有 [KernelFunction] 的调用和返回）
            builder.Services.AddSingleton<IFunctionInvocationFilter>(
                new AgentLoggingFilter(_logger));

            // 注册控件插件（Agent 自动继承）
            builder.Plugins.AddFromObject(new ControlsPlugin(this));

            var kernel = builder.Build();

            // 创建 UIAgent（系统提示词已内置）
            _uiAgent = new UIAgent(kernel, _logger);

            // 创建 IntentAgent（入口 Agent，用于判断用户意图）
            _intentAgent = new IntentAgent(kernel, _uiAgent, _logger);
        }

        /// <summary>
        /// 从描述创建控件（工厂方法，供 CommandManager 快照恢复使用）
        /// </summary>
        private UIElement CreateControlFromDescriptor(ControlDescriptor desc)
        {
            return desc.ControlType.ToLower() switch
            {
                "button" => new Button { Content = desc.Text, Width = 150, Height = 40, Margin = new Thickness(5) },
                "textblock" => new TextBlock { Text = desc.Text, FontSize = 16, Margin = new Thickness(5) },
                "list" => CreateListControl(desc.Text),
                "readcontrol" => CreateReadControl(desc.ParsingMethod, desc.Order, desc.StartIndex, desc.EndIndex, desc.Unit),
                _ => new TextBlock { Text = $"未知控件类型: {desc.ControlType}", Foreground = System.Windows.Media.Brushes.Red }
            };
        }

        /// <summary>
        /// 向主窗体右侧动态面板添加指定类型的控件（通过命令管理器）
        /// </summary>
        public void AddControl(string controlType, string text, string parsingMethod = "", string order = "", int startIndex = 0, int endIndex = 0, int unit = 1)
        {
            var descriptor = new ControlDescriptor
            {
                ControlType = controlType,
                Text = text,
                ParsingMethod = parsingMethod,
                Order = order,
                StartIndex = startIndex,
                EndIndex = endIndex,
                Unit = unit
            };

            _commandManager.Execute(descriptor);
            UpdateUndoRedoButtons();
        }

        /// <summary>
        /// 获取界面上所有已添加的控件信息（供AI调用）
        /// </summary>
        public string GetAllControlsInfo()
        {
            if (DynamicControlsPanel.Children.Count == 0)
            {
                return "当前界面上没有已添加的控件。";
            }

            var sb = new StringBuilder();
            sb.AppendLine($"当前界面上共有 {DynamicControlsPanel.Children.Count} 个控件：");
            sb.AppendLine();

            for (int i = 0; i < DynamicControlsPanel.Children.Count; i++)
            {
                var control = DynamicControlsPanel.Children[i];
                sb.AppendLine($"【控件 {i + 1}】");

                switch (control)
                {
                    case Button button:
                        sb.AppendLine($"  类型: button");
                        sb.AppendLine($"  内容: {button.Content}");
                        break;
                    case TextBlock textBlock:
                        sb.AppendLine($"  类型: textblock");
                        sb.AppendLine($"  内容: {textBlock.Text}");
                        break;
                    case ListBox listBox:
                        sb.AppendLine($"  类型: list");
                        sb.AppendLine($"  项目数: {listBox.Items.Count}");
                        sb.AppendLine($"  内容: {string.Join("; ", listBox.Items.Cast<string>())}");
                        break;
                    case ReadControl readControl:
                        sb.AppendLine($"  类型: readcontrol");
                        sb.AppendLine($"  解析方式: {readControl.ParsingMethod}");
                        sb.AppendLine($"  命令字节: 0x{readControl.Order:X2}");
                        sb.AppendLine($"  数据范围: [{readControl.StartIndex}:{readControl.EndIndex}]");
                        sb.AppendLine($"  单元大小: {readControl.Unit} 字节");
                        break;
                    default:
                        sb.AppendLine($"  类型: {control.GetType().Name}");
                        break;
                }

                sb.AppendLine();
            }

            return sb.ToString();
        }

        /// <summary>
        /// 创建串口读取控件
        /// </summary>
        private UIElement CreateReadControl(string parsingMethod, string order, int startIndex, int endIndex, int unit)
        {
            // 解析 order 字符串为 byte
            byte orderByte = 0x00;
            if (!string.IsNullOrEmpty(order))
            {
                order = order.Trim();
                if (order.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                    orderByte = Convert.ToByte(order, 16);
                else
                    orderByte = byte.Parse(order);
            }

            // 解析 parsingMethod 字符串为枚举
            var method = ParsingMethod.Default;
            if (!string.IsNullOrEmpty(parsingMethod) && Enum.TryParse<ParsingMethod>(parsingMethod, true, out var parsed))
            {
                method = parsed;
            }

            return new ReadControl(_serialPort, method, orderByte, startIndex, endIndex, unit);
        }

        /// <summary>
        /// 创建一个简单的列表控件
        /// </summary>
        private UIElement CreateListControl(string text)
        {
            var listBox = new ListBox { Width = 200, Height = 120, Margin = new Thickness(5) };
            var items = text.Split(',', '，', ';', '；', '\n', '|');
            foreach (var item in items)
            {
                var trimmed = item.Trim();
                if (!string.IsNullOrEmpty(trimmed))
                    listBox.Items.Add(trimmed);
            }
            return listBox;
        }

        /// <summary>
        /// 添加聊天消息到界面
        /// </summary>
        private void AddChatMessage(string role, string message, bool isUser = false)
        {
            var chatMessage = new ChatMessage
            {
                Role = role,
                Message = message,
                Background = isUser ? new SolidColorBrush(Color.FromRgb(220, 230, 255)) : new SolidColorBrush(Color.FromRgb(240, 240, 240)),
                Alignment = isUser ? HorizontalAlignment.Right : HorizontalAlignment.Left
            };

            _chatMessages.Add(chatMessage);

            // 自动滚动到底部
            ChatListBox.ScrollIntoView(chatMessage);
        }

        /// <summary>
        /// 发送用户输入到 Agent，Agent 自动管理历史和工具调用
        /// </summary>
        private async Task<string> SendAsync(string userInput)
        {
            StatusText.Text = "AI 正在思考...";
            SendButton.IsEnabled = false;

            try
            {
                return await _intentAgent.InvokeAsync(userInput);
            }
            finally
            {
                SendButton.IsEnabled = true;
                StatusText.Text = "就绪";
            }
        }

        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            var input = InputTextBox.Text.Trim();
            if (string.IsNullOrEmpty(input)) return;

            // 添加用户消息到聊天记录
            AddChatMessage("你", input, true);

            // 清空输入框
            InputTextBox.Text = string.Empty;

            try
            {
                var response = await SendAsync(input);

                // 添加 AI 回复到聊天记录
                AddChatMessage("AI", response, false);
            }
            catch (Exception ex)
            {
                // 添加错误消息到聊天记录
                AddChatMessage("系统", $"错误：{ex.Message}", false);
                StatusText.Text = $"错误：{ex.Message}";
            }
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            InputTextBox.Text = string.Empty;
            DynamicControlsPanel.Children.Clear();
            _chatMessages.Clear();
            _commandManager.Clear();
            _intentAgent.ClearHistory();
            UpdateUndoRedoButtons();
            StatusText.Text = "就绪";
        }

        /// <summary>
        /// 更新撤回/重做按钮状态
        /// </summary>
        private void UpdateUndoRedoButtons()
        {
            UndoButton.IsEnabled = _commandManager.CanUndo;
            RedoButton.IsEnabled = _commandManager.CanRedo;
        }

        /// <summary>
        /// 撤回
        /// </summary>
        private void UndoButton_Click(object sender, RoutedEventArgs e)
        {
            if (_commandManager.Undo())
            {
                UpdateUndoRedoButtons();
                StatusText.Text = "已撤回";
            }
        }

        /// <summary>
        /// 重做
        /// </summary>
        private void RedoButton_Click(object sender, RoutedEventArgs e)
        {
            if (_commandManager.Redo())
            {
                UpdateUndoRedoButtons();
                StatusText.Text = "已重做";
            }
        }

        /// <summary>
        /// 保存当前布局到 JSON 文件
        /// </summary>
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "JSON 文件|*.json",
                    FileName = $"layout_{DateTime.Now:yyyyMMdd_HHmmss}.json"
                };
                if (dialog.ShowDialog() == true)
                {
                    _commandManager.Save(dialog.FileName);
                    StatusText.Text = $"已保存到 {dialog.FileName}";
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = $"保存失败：{ex.Message}";
            }
        }

        /// <summary>
        /// 从 JSON 文件加载布局
        /// </summary>
        private void LoadButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new Microsoft.Win32.OpenFileDialog
                {
                    Filter = "JSON 文件|*.json"
                };
                if (dialog.ShowDialog() == true)
                {
                    var json = File.ReadAllText(dialog.FileName);
                    _commandManager.Load(json);
                    UpdateUndoRedoButtons();
                    StatusText.Text = $"已加载 {dialog.FileName}";
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = $"加载失败：{ex.Message}";
            }
        }

        /// <summary>
        /// 下拉框打开时自动刷新可用串口列表
        /// </summary>
        private void SerialPortComboBox_DropDownOpened(object sender, EventArgs e)
        {
            var selected = SerialPortComboBox.SelectedItem as string;
            SerialPortComboBox.Items.Clear();
            foreach (var port in SerialPort.GetPortNames())
            {
                SerialPortComboBox.Items.Add(port);
            }
            // 恢复之前选中的串口
            if (selected != null && SerialPortComboBox.Items.Contains(selected))
                SerialPortComboBox.SelectedItem = selected;
            else if (SerialPortComboBox.Items.Count > 0)
                SerialPortComboBox.SelectedIndex = 0;
        }

        /// <summary>
        /// 打开串口
        /// </summary>
        private void OpenPortButton_Click(object sender, RoutedEventArgs e)
        {
            var portName = SerialPortComboBox.SelectedItem as string;
            if (string.IsNullOrEmpty(portName))
            {
                StatusText.Text = "请先选择一个串口";
                return;
            }

            try
            {
                _serialPort = new SerialPort(portName, 9600);
                _serialPort.Open();
                OpenPortButton.IsEnabled = false;
                ClosePortButton.IsEnabled = true;
                SerialPortComboBox.IsEnabled = false;
                StatusText.Text = $"已打开串口 {portName}";
            }
            catch (Exception ex)
            {
                StatusText.Text = $"打开串口失败：{ex.Message}";
            }
        }

        /// <summary>
        /// 关闭串口
        /// </summary>
        private void ClosePortButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_serialPort?.IsOpen == true)
                {
                    _serialPort.Close();
                }
                _serialPort?.Dispose();
                _serialPort = null;
                OpenPortButton.IsEnabled = true;
                ClosePortButton.IsEnabled = false;
                SerialPortComboBox.IsEnabled = true;
                StatusText.Text = "串口已关闭";
            }
            catch (Exception ex)
            {
                StatusText.Text = $"关闭串口失败：{ex.Message}";
            }
        }
    }
}
