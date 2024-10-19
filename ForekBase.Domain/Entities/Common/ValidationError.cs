using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities.Common
{
    public sealed class ValidationError
    {
        public int Code { get; set; }
        public Guid? Id { get; set; }
        public string Message { get; set; }
        public Guid? ParentId { get; set; }
        public string ParentPath { get; set; }
        public ValidationError()
        {
            Code = 0;
        }

        public ValidationError(string message)
        {
            Message = message;
        }
    }
}
