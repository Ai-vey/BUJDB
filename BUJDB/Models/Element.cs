using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BUJDB.Models
{
    public class Element
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public long MakerId { get; set; }
        public long OrderId { get; set; }
        public string Model { get; set; } = string.Empty;
        public string SerialNum { get; set; } = string.Empty;
    }
}
