using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System.Text.Json;

namespace WpfApp1.Agents
{
    /// <summary>
    /// UI 控件管理 Agent，封装 ChatCompletionAgent 和对话历史
    /// </summary>
    public class UIAgent
    {
        private readonly ChatCompletionAgent _agent;
        private readonly ChatHistory _chatHistory = [];
        private readonly ILogger _logger;

        private const string DefaultInstructions = """
            你是一个 UI 控件管理助手。你有以下工具可以使用：

            1. get_all_controls — 获取当前界面上所有已添加的控件信息。每次回答前必须先调用此工具了解当前界面状态。
            2. add_custom_control — 添加通用控件，支持以下类型：
               - button：按钮
               - textblock：文本
               - list：列表（多个项目用逗号分隔）
               - usercontrol1：自定义控件
            3. add_read_control — 添加串口读取控件，需要提供：
               - parsingMethod：解析方式
                 Default=默认 | ASCII=提取ASCII数字 | NUMBER=按大端解析为数字 | BCD=BCD格式 | DATE=日期格式
               - order：命令字节（如 0x01）
               - startIndex：数据在返回帧中的起始位置
               - endIndex：数据在返回帧中的结束位置
               - unit：数据单元大小（字节数）

            重要规则：
            - 每次回答用户问题前，必须先调用 get_all_controls 工具查看当前界面上的控件状态
            - 当用户要求添加控件时，根据类型选择对应的工具
            - 如果用户要求的控件类型不在上述列表中，请告知不支持并列出支持的类型
            - 如果用户的请求不涉及添加控件，请直接回复

            重要：请使用纯文本回复，不要使用markdown格式（不要用**加粗、- 列表、# 标题等）。
            """;

        /// <summary>
        /// 创建 UIAgent 实例
        /// </summary>
        /// <param name="kernel">已注册插件的 Kernel</param>
        /// <param name="logger">日志记录器</param>
        public UIAgent(Kernel kernel, ILogger logger)
        {
            _logger = logger;

            _agent = new ChatCompletionAgent
            {
                Kernel = kernel,
                Name = "UIAgent",
                Arguments = new KernelArguments(new OpenAIPromptExecutionSettings
                {
                    FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
                })
            };

            _chatHistory.AddSystemMessage(DefaultInstructions);
            _logger.LogInformation("[UIAgent] 系统提示词已加载");
        }

        /// <summary>
        /// 发送用户消息并获取 AI 回复（自动管理历史和工具调用）
        /// </summary>
        public async Task<string> InvokeAsync(string userInput)
        {
            _logger.LogInformation("[UIAgent] 用户输入: {Input}", userInput);

            _chatHistory.AddUserMessage(userInput);

            // 记录发送给 AI 的完整聊天历史
            LogChatHistory("UIAgent");

            string response = "";
            await foreach (var msg in _agent.InvokeAsync(_chatHistory))
            {
                if (!string.IsNullOrEmpty(msg.Message.Content))
                {
                    response += msg.Message.Content;
                }
            }

            _chatHistory.AddAssistantMessage(response);
            _logger.LogInformation("[UIAgent] AI 原始回复: {Response}", response);

            return response;
        }

        /// <summary>
        /// 记录完整的聊天历史（含系统提示词）
        /// </summary>
        private void LogChatHistory(string agentName)
        {
            _logger.LogInformation("[{Agent}] ===== 发送给 AI 的完整消息历史 =====", agentName);
            for (int i = 0; i < _chatHistory.Count; i++)
            {
                var msg = _chatHistory[i];
                var role = msg.Role.Label;
                var content = msg.Content ?? "(null)";
                _logger.LogInformation("[{Agent}] [{Index}] Role={Role}, Content={Content}", agentName, i, role, content);
            }
            _logger.LogInformation("[{Agent}] ===== 消息历史结束 (共 {Count} 条) =====", agentName, _chatHistory.Count);
        }

        /// <summary>
        /// 清空对话历史（保留系统提示词）
        /// </summary>
        public void ClearHistory()
        {
            _chatHistory.Clear();
            _chatHistory.AddSystemMessage(DefaultInstructions);
        }
    }
}
