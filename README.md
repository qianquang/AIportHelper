# AIportHelper - AI 驱动的串口调试助手

一个基于 WPF + Semantic Kernel 的智能串口调试工具，通过自然语言对话即可动态创建界面控件、发送串口命令并解析设备返回数据。

## 功能特性

- **AI 对话控制界面**：通过自然语言与 AI 交互，自动添加按钮、文本、列表、串口读取等控件
- **意图识别**：IntentAgent 自动判断用户意图，区分闲聊和控件操作
- **串口通信**：支持打开/关闭串口，发送自定义协议帧并读取响应
- **多协议解析**：支持 ASCII、NUMBER（大端）、BCD、DATE 等多种数据解析方式
- **布局管理**：支持保存/加载控件布局（JSON 格式）
- **撤回/重做**：完整的命令模式支持，可撤回和重做控件操作
- **日志系统**：同时输出到控制台和文件，便于调试

## 技术栈

- **框架**：.NET 8.0 + WPF
- **AI 引擎**：Microsoft Semantic Kernel + DeepSeek API（兼容 OpenAI 接口）
- **串口通信**：System.IO.Ports
- **日志**：Microsoft.Extensions.Logging + 自定义文件日志

## 项目结构

```
WpfApp1/
├── Agents/
│   ├── IntentAgent.cs      # 意图判断 Agent
│   └── UIAgent.cs          # UI 控件管理 Agent
├── Controls/
│   ├── CommandManager.cs   # 命令管理器（撤回/重做/快照）
│   ├── ControlCommand.cs   # 控件命令
│   ├── ControlDescriptor.cs # 控件描述
│   └── LayoutState.cs      # 布局状态
├── Logging/
│   ├── FileLoggerProvider.cs    # 文件日志
│   └── AgentLoggingFilter.cs   # Agent 调用日志过滤
├── MainWindow.xaml / .cs   # 主窗口
├── ReadControl.xaml / .cs   # 串口读取控件
├── ControlsPlugin.cs        # SK 插件（供 AI 调用的工具）
└── App.xaml / .cs           # 应用入口
```

## 快速开始

### 1. 配置 API Key

打开 `WpfApp1/MainWindow.xaml.cs`，找到以下代码并替换为你自己的 DeepSeek API Key：

```csharp
var apiKey = "YOUR_API_KEY_HERE";
```

### 2. 运行

```bash
dotnet run --project WpfApp1
```

### 3. 使用示例

在对话框中输入自然语言指令，例如：

- `添加一个按钮，显示"开始测试"`
- `添加一个串口读取控件，用ASCII方式解析，命令字节0x01，数据范围[2:10]`
- `看看界面上有哪些控件`
- `撤回`

## 许可证

MIT License
