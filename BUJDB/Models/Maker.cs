using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BUJDB.Models
{
    public class Maker
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;

        // Вспомогательные методы для работы с bytea (как в других моделях)
        public static byte[] ToBytes(string value) =>
            value != null ? Encoding.UTF8.GetBytes(value) : Array.Empty<byte>();

        public static string FromBytes(byte[] data) =>
            data != null && data.Length > 0 ? Encoding.UTF8.GetString(data) : string.Empty;
    }
}
