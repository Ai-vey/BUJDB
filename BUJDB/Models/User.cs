using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BUJDB.Models
{
    public class User
    {
        public long Id { get; set; }
        public string Surname { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Patronymic { get; set; } = string.Empty;
        public string Login { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }

        public static byte[] ToBytes(string value) =>
            value != null ? Encoding.UTF8.GetBytes(value) : Array.Empty<byte>();

        public static string FromBytes(byte[] data) =>
            data != null && data.Length > 0 ? Encoding.UTF8.GetString(data) : string.Empty;

        public static bool IsDeletedFromBytes(byte[]? data) =>
        data != null && data.Length > 0 && Encoding.UTF8.GetString(data) == "1";
    }
}
