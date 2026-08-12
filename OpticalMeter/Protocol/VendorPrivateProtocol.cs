using OpticalMeter.Contract;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OpticalMeter.Protocol
{
    /// <summary>
    /// 厂商私有二进制协议（示例）
    /// 帧格式: [0xAA] [命令码] [数据长度] [数据...] [校验]
    /// </summary>
    public class VendorPrivateProtocol : IProtocol
    {
        public string Name => "VendorPrivate";

        private const byte HEADER = 0xAA;
        private const byte CMD_READ_POWER = 0x10;
        private const byte CMD_SET_WAVELENGTH = 0x20;
        private const byte CMD_GET_WAVELENGTH = 0x21;
        private const byte CMD_ZERO = 0x30;

        public byte[] Encode(string command, Dictionary<string, string> parameters)
        {
            return command switch
            {
                "readPower" => BuildFrame(CMD_READ_POWER, Array.Empty<byte>()),

                "setWavelength" => BuildFrame(CMD_SET_WAVELENGTH,
                    BitConverter.GetBytes(
                        (ushort)(double.Parse(parameters["value"], CultureInfo.InvariantCulture) * 10))),

                "getWavelength" => BuildFrame(CMD_GET_WAVELENGTH, Array.Empty<byte>()),

                "zero" => BuildFrame(CMD_ZERO, Array.Empty<byte>()),

                _ => throw new NotSupportedException($"不支持的命令: {command}")
            };
        }

        public string Decode(byte[] response)
        {
            if (response == null || response.Length < 6)
                throw new InvalidOperationException("响应帧太短");

            if (response[0] != HEADER)
                throw new InvalidOperationException($"帧头错误: 0x{response[0]:X2}");

            // 数据区从第4字节开始，长度由第3字节指定
            var dataLen = response[2];
            var data = response.Skip(3).Take(dataLen).ToArray();

            // 对于功率读取，数据区是 IEEE754 float
            if (data.Length >= 4)
            {
                var value = BitConverter.ToSingle(data, 0);
                return value.ToString(CultureInfo.InvariantCulture);
            }

            return BitConverter.ToString(data);
        }

        private byte[] BuildFrame(byte cmd, byte[] data)
        {
            var frame = new byte[4 + data.Length];
            frame[0] = HEADER;
            frame[1] = cmd;
            frame[2] = (byte)data.Length;
            if (data.Length > 0)
                Array.Copy(data, 0, frame, 3, data.Length);
            frame[frame.Length - 1] = CalcChecksum(frame, frame.Length - 1);
            return frame;
        }

        private byte CalcChecksum(byte[] data, int length)
        {
            byte sum = 0;
            for (int i = 0; i < length; i++)
                sum ^= data[i];
            return sum;
        }
    }
}