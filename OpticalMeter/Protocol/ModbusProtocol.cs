using OpticalMeter.Contract;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OpticalMeter.OpticalMeter.Protocol
{
    public class ModbusProtocol : IProtocol
    {
        public string Name => "Modbus";

        private byte _slaveAddress = 0x01;

        public byte[] Encode(string command, Dictionary<string, string> parameters)
        {
            if (parameters?.TryGetValue("address", out var addr) == true)
                _slaveAddress = byte.Parse(addr);

            return command switch
            {
                "readPower" => BuildReadHoldingRegisters(0x0000, 2),
                "setWavelength" => BuildWriteSingleRegister(0x0010,
                    (ushort)(double.Parse(parameters["value"], CultureInfo.InvariantCulture) * 10)),
                "getWavelength" => BuildReadHoldingRegisters(0x0010, 1),
                _ => throw new NotSupportedException($"不支持的命令: {command}")
            };
        }

        public string Decode(byte[] response)
        {
            if (response == null || response.Length < 5)
                throw new InvalidOperationException("Modbus响应太短");

            var dataLen = response[2];
            var data = response.Skip(3).Take(dataLen).ToArray();

            if (data.Length >= 4)
            {
                if (BitConverter.IsLittleEndian)
                    Array.Reverse(data, 0, 4);
                var value = BitConverter.ToSingle(data, 0);
                return value.ToString(CultureInfo.InvariantCulture);
            }

            if (data.Length >= 2)
            {
                var value = (ushort)((data[0] << 8) | data[1]);
                return value.ToString(CultureInfo.InvariantCulture);
            }

            return "";
        }

        private byte[] BuildReadHoldingRegisters(ushort startReg, ushort count)
        {
            var frame = new byte[]
            {
                _slaveAddress, 0x03,
                (byte)(startReg >> 8), (byte)(startReg & 0xFF),
                (byte)(count >> 8), (byte)(count & 0xFF)
            };
            return AppendCrc(frame);
        }

        private byte[] BuildWriteSingleRegister(ushort reg, ushort value)
        {
            var frame = new byte[]
            {
                _slaveAddress, 0x06,
                (byte)(reg >> 8), (byte)(reg & 0xFF),
                (byte)(value >> 8), (byte)(value & 0xFF)
            };
            return AppendCrc(frame);
        }

        private byte[] AppendCrc(byte[] data)
        {
            ushort crc = 0xFFFF;
            foreach (var b in data)
            {
                crc ^= b;
                for (int i = 0; i < 8; i++)
                {
                    if ((crc & 0x0001) != 0)
                    {
                        crc >>= 1;
                        crc ^= 0xA001;
                    }
                    else
                    {
                        crc >>= 1;
                    }
                }
            }

            var result = new byte[data.Length + 2];
            Array.Copy(data, result, data.Length);
            result[data.Length] = (byte)(crc & 0xFF);        // CRC Low
            result[data.Length + 1] = (byte)(crc >> 8);      // CRC High
            return result;
        }
    }
}