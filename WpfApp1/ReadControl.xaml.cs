using System.IO.Ports;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace WpfApp1
{
    /// <summary>
    /// ReadControl.xaml 的交互逻辑
    /// </summary>
    public partial class ReadControl : UserControl
    {
        SerialPort? _serialPort;
        SentAgreement sentAgreement = new SentAgreement();
        ParsingMethod parsingMethod;//解释数据的方法
        int startIndex;//数据在返回数据中的开始位置
        int endIndex;//数据在返回数据中的结束位置
        int unit;//数据在返回数据中的是以几个字节为单位的

        /// <summary>
        /// 解析方式
        /// </summary>
        public ParsingMethod ParsingMethod => parsingMethod;

        /// <summary>
        /// 命令字节
        /// </summary>
        public byte Order => sentAgreement.GetOrder();

        /// <summary>
        /// 数据起始位置
        /// </summary>
        public int StartIndex => startIndex;

        /// <summary>
        /// 数据结束位置
        /// </summary>
        public int EndIndex => endIndex;

        /// <summary>
        /// 数据单元大小
        /// </summary>
        public int Unit => unit;

        public ReadControl()
        {
            InitializeComponent();
        }

        public ReadControl(SerialPort serialPort, ParsingMethod method, byte order, int startIndex, int endIndex, int unit)
        {
            InitializeComponent();
            _serialPort = serialPort;
            parsingMethod = method;
            sentAgreement.SetOrder(order);
            this.startIndex = startIndex;
            this.endIndex = endIndex;
            this.unit = unit;
        }

        private void Btn_Read_Click(object sender, RoutedEventArgs e)
        {
            if (_serialPort == null || !_serialPort.IsOpen)
            {
                Out.Text = "串口未打开";
                Log("错误：串口未打开");
                return;
            }

            try
            {
                // 1. 拼接协议帧并发送
                byte[] frame = sentAgreement.SplicingAgreement();
                byte[] frameout = new byte[1200 + frame.Length];
                Array.Fill(frameout, (byte)0xFE, 0, 1200);
                Array.Copy(frame, 0, frameout, 1200, frame.Length);
                _serialPort.Write(frameout, 0, frameout.Length);

                Log($"[发送] 长度={frameout.Length} 帧头={ToHexString(frame)} 填充=0xFE×1200");

                // 2. 等待设备响应
                Thread.Sleep(500);

                // 3. 读取返回数据
                byte[] buffer = new byte[_serialPort.BytesToRead];
                _serialPort.Read(buffer, 0, buffer.Length);

                Log($"[接收] 长度={buffer.Length} 数据={ToHexString(buffer)}");

                // 4. 按解析方式处理数据并显示
                string result = ParsingDate(buffer, startIndex, endIndex, unit, parsingMethod);
                Out.Text = result;

                Log($"[解析] 方法={parsingMethod} 范围=[{startIndex}:{endIndex}] 单元={unit} 结果={result}");
            }
            catch (Exception ex)
            {
                Out.Text = $"错误：{ex.Message}";
                Log($"[异常] {ex.Message}");
            }
        }

        /// <summary>
        /// 写入日志到 LogBox
        /// </summary>
        private void Log(string message)
        {
            string line = $"[{DateTime.Now:HH:mm:ss.fff}] {message}\n";
            LogBox.AppendText(line);
            LogBox.ScrollToEnd();
        }

        /// <summary>
        /// 将字节数组转为十六进制字符串（前64字节，超出显示省略号）
        /// </summary>
        private static string ToHexString(byte[] data, int maxLen = 64)
        {
            if (data.Length == 0) return "(空)";
            int len = Math.Min(data.Length, maxLen);
            var sb = new StringBuilder(len * 3);
            for (int i = 0; i < len; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(data[i].ToString("X2"));
            }
            if (data.Length > maxLen)
                sb.Append($" ...共{data.Length}字节");
            return sb.ToString();
        }

        public string ParsingDate(byte[] data, int startIndex, int endIndex, int unit, ParsingMethod parsingMethod)
        {
            StringBuilder builder = new();
            for (int i = startIndex; i < endIndex; i += unit)
            {
                switch (parsingMethod)
                {
                    case ParsingMethod.ASCII:
                        if (data[i] is >= 0x30 and <= 0x39)
                        {
                            builder.Append((char)data[i]);
                        }
                        break;
                    case ParsingMethod.NUMBER:
                        uint numberuint = ReadUInt32(data, i, i + unit);
                        builder.Append(numberuint);
                        builder.Append(" , ");
                        break;
                    case ParsingMethod.BCD:
                        int numberint = BcdToInt(data[i]);
                        builder.Append(numberint);
                        builder.Append(" , ");
                        break;
                    case ParsingMethod.Default:
                    default:
                        builder.Append("解析失败");
                        break;
                }
            }
            return builder.ToString();
        }

        ///工具方法
        /// <summary>
        /// 提取数据
        /// </summary>
        private static byte[] ExtractPayload(byte[] frame, byte command)
        {
            int payloadStart = 4;
            int payloadLength = frame.Length - payloadStart - 2;
            return frame.Skip(payloadStart).Take(payloadLength).ToArray();
        }
        /// <summary>
        /// 将单字节BCD转换为整数
        /// </summary>
        private static int BcdToInt(byte value)
        {
            return ((value >> 4) & 0x0F) * 10 + (value & 0x0F);
        }
        /// <summary>
        /// 按大端顺序读取32位无符号整数
        /// </summary>
        private static uint ReadUInt32(byte[] data, int start, int end)
        {
            int length = end - start + 1;
            uint result = 0;

            for (int i = 0; i < length; i++)
            {
                result = (result << 8) | data[start + i];
            }

            return result;
        }
    }

    public enum ParsingMethod
    {
        Default,// 默认
        ASCII,//ASCII解析方式
        NUMBER,//按大端顺序解析为具体数字
        BCD,//解析为BCD格式
        DATE//解析为日期
        // TODO: 添加更多解析方式
    }
    public class SentAgreement
    {
        byte start = 0x68;       // 起始位
        byte lenth = 0x06;       // 长度
        byte def = 0x00;         // 默认位
        byte order;       // 命令位
        byte check;              // 和校验位
        byte end = 0x68;         // 结束位

        /// <summary>
        /// 设置命令位
        /// </summary>
        public void SetOrder(byte order)
        {
            this.order = order;
        }

        /// <summary>
        /// 获取命令位
        /// </summary>
        public byte GetOrder()
        {
            return order;
        }

        /// <summary>
        /// 拼接协议帧并返回完整字节数组
        /// </summary>
        public byte[] SplicingAgreement()
        {
            // 计算和校验：前面所有字节之和取低8位
            check = (byte)((start + lenth + def + order) % 256);

            // 拼接完整帧
            byte[] bytes = new byte[6];
            bytes[0] = start;
            bytes[1] = lenth;
            bytes[2] = def;
            bytes[3] = order;
            bytes[4] = check;
            bytes[5] = end;

            return bytes;
        }
    }
}
