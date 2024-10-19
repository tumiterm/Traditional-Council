using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities.Common
{
    public sealed class ValidationResponse
    {
        public int ErrorCode { get; set; }
        public string ErrorDescription { get; set; }
        public ICollection<ValidationError> Errors { get; set; }
        public bool IsSuccess { get; set; }
        public bool IsError { get; set; }
        public string Message { get; set; }
        public string MessageTitle { get; set; }
        public string ReturnCode { get; set; }

        public ValidationResponse()
        {
            ErrorCode = 0;
            Errors = new Collection<ValidationError>();
            IsError = false;
        }

        public ValidationResponse(string errorDescription) : this()
        {
            ErrorDescription = errorDescription;
            IsError = true;
        }

    }
}
