using Microsoft.SemanticKernel;
using System.ComponentModel;

namespace WpfApp1
{
    /// <summary>
    /// 提供动态添加控件的功能，供 Semantic Kernel 调用
    /// </summary>
    public class ControlsPlugin
    {
        private readonly MainWindow _mainWindow;

        /// <summary>
        /// 支持的控件类型列表
        /// </summary>
        public static readonly string[] SupportedTypes = ["button", "textblock", "list"];

        public ControlsPlugin(MainWindow mainWindow)
        {
            _mainWindow = mainWindow;
        }

        /// <summary>
        /// 获取界面上所有已添加的控件信息
        /// </summary>
        [KernelFunction("get_all_controls")]
        [Description("获取当前界面中所有已添加的控件信息，返回每个控件的类型和关键属性")]
        public string GetAllControls()
        {
            return _mainWindow.Dispatcher.Invoke(() =>
            {
                return _mainWindow.GetAllControlsInfo();
            });
        }

        /// <summary>
        /// 添加常规动态控件（button、textblock、list、usercontrol1）
        /// </summary>
        [KernelFunction("add_custom_control")]
        [Description("""
            通过此工具在界面中动态添加指定类型的自定义控件。
            支持的控件类型如下：
            - button：按钮控件，text 为按钮上显示的文本
            - textblock：文本块控件，text 为显示的文本内容
            - list：列表控件，text 为列表项内容，多个项用分号分隔
            - usercontrol1：自定义控件，text 为显示的文本内容
            其他类型均不支持，请返回提示信息告知用户
            """)]
        public string AddCustomControl(
            [Description("控件类型，如button、textblock、list、usercontrol1")] string controlType,
            [Description("显示的文本内容或者列表项内容")] string text)
        {
            var type = controlType?.ToLower()?.Trim();

            if (string.IsNullOrEmpty(type) || !SupportedTypes.Contains(type))
            {
                return $"不支持的控件类型：{controlType}，当前支持的类型有：{string.Join("、", SupportedTypes)}";
            }

            _mainWindow.Dispatcher.Invoke(() =>
            {
                _mainWindow.AddControl(type, text);
            });

            return $"已成功创建 {type} 控件，内容为：{text}";
        }

        /// <summary>
        /// 添加串口读取控件 ReadControl
        /// </summary>
        [KernelFunction("add_read_control")]
        [Description("""
            通过此工具在界面中动态添加一个串口读取控件 ReadControl。
            此控件用于连接串口设备，发送指定命令帧并读取设备返回的数据，解析后显示结果。
            parsingMethod: 解析方法——
              'Default'=默认，解析失败时返回提示；
              'ASCII'=逐字节提取ASCII数字字符(0x30-0x39)；
              'NUMBER'=按大端顺序将unit个字节解析为具体数字；
              'BCD'=将单字节BCD编码转换为整数；
              'DATE'=解析为日期格式。
            order: 命令字节（十六进制），如 '0x01' 或 '1'。
            startIndex: 数据在返回帧中的起始位置索引。
            endIndex: 数据在返回帧中的结束位置索引。
            unit: 数据单元大小（字节数），用于控制解析步长。
            """)]
        public string AddReadControl(
            [Description("解析方法名称：Default、ASCII、NUMBER（大端数字）、BCD、DATE")] string parsingMethod,
            [Description("命令字节，例如: '0x01' 或 '1'")] string order,
            [Description("数据在返回帧中的起始位置索引")] int startIndex,
            [Description("数据在返回帧中的结束位置索引")] int endIndex,
            [Description("数据单元大小（字节数）")] int unit)
        {
            _mainWindow.Dispatcher.Invoke(() =>
            {
                _mainWindow.AddControl("readcontrol", "", parsingMethod, order, startIndex, endIndex, unit);
            });

            return $"已成功创建 readcontrol 控件，解析方法：{parsingMethod}，命令字节：{order}，数据范围：[{startIndex}:{endIndex}]，单元大小：{unit}";
        }
    }
}
