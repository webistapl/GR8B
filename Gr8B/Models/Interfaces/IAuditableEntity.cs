using System;

namespace Gr8B.Models.Interfaces
{
    public interface IAuditableEntity
    {
        DateTime? CreatedDateTime { get; set; }
        long? CreatedBy { get; set; }
        DateTime? ModifiedDateTime { get; set; }
        long? ModifiedBy { get; set; }
    }
}
