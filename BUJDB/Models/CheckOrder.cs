using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace BUJDB.Models
{
    public class CheckOrder
    {
        public long Id { get; set; }
        public long OrderId { get; set; }
        public long? SetId { get; set; }
        public long? BlockId { get; set; }
        public long? ElementId { get; set; }
        public long UserId { get; set; }
        public long CheckId { get; set; }
        public long StatusId { get; set; }
        public DateTime DatePlanEnd { get; set; }
        public DateTime? DateFactEnd { get; set; }
        public string Description { get; set; } = string.Empty;
        public string CheckName { get; set; } = string.Empty;

        public List<CheckMethod> Methods { get; set; } = new ();
    }
}
