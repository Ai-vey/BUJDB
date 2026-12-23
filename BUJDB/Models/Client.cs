using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BUJDB.Models
{
    public class Client
    {
        public long Id { get; set; }
        public string Company { get; set; } = string.Empty;
        public string Surname { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Patronymic { get; set; } = string.Empty;
        public List<Contact> Contacts { get; set; } = new();
    }

    public class ContactType
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;

        public static byte[] ToBytes(string value) =>
            value != null ? Encoding.UTF8.GetBytes(value) : Array.Empty<byte>();
        public static string FromBytes(byte[] data) =>
            data != null && data.Length > 0 ? Encoding.UTF8.GetString(data) : string.Empty;
    }

    public class Contact
    {
        public long Id { get; set; }
        public long TypeId { get; set; }
        public string TypeName { get; set; } = string.Empty; // для отображения
        public string Value { get; set; } = string.Empty;
    }
}
