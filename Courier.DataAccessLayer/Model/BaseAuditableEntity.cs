using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Courier.DataAccessLayer.Model
{
    public class BaseAuditableEntity
    {
        public Guid CreateBy { get; set; }
        public Guid UpdateBy { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }
}
