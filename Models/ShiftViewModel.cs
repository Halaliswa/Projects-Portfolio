// Models/ShiftViewModel.cs
using System;

namespace ScalaPharmacy.Models
{
    public class ShiftViewModel
    {
        public int Id { get; set; }
        public string ShiftType { get; set; }
        public DateTime ShiftDate { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string Status { get; set; }
        public bool IsAccepted { get; set; }
    }
}