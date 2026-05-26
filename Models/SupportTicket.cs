using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.Models
{
    public class SupportTicket
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string TicketNumber { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public TicketType Type { get; set; }
        public TicketStatus Status { get; set; } = TicketStatus.Open;
        public string AssignedToId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ResolvedAt { get; set; }

        // Navigation properties
        public virtual ApplicationUser User { get; set; }
        public virtual ApplicationUser AssignedTo { get; set; }
        public virtual ICollection<TicketResponse> Responses { get; set; } = new List<TicketResponse>();
    }

    public enum TicketType
    {
        Query,
        RefillRequest,
        SideEffectReport,
        Complaint,
        Other
    }

    public enum TicketStatus
    {
        Open,
        InProgress,
        Resolved,
        Closed
    }
}
