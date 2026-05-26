using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.Models
{
    public class AvailableShiftSwapViewModel
    {
        public int ShiftId { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string ShiftType { get; set; }
        public string ShiftDate { get; set; }
        public string TimeRange { get; set; }
    }
}