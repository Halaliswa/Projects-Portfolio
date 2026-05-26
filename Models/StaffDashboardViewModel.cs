// ViewModels/Staff/StaffDashboardViewModel.cs
using System.Collections.Generic;
using ScalaPharmacy.Models;

namespace ScalaPharmacy.ViewModels.Staff
{
    public class StaffDashboardViewModel
    {
        public Employee Employee { get; set; }
        public Shift TodayShift { get; set; }
        public List<Shift> UpcomingShifts { get; set; }
        public List<LeaveRequest> PendingLeaveRequests { get; set; }
        public List<Attendance> RecentAttendance { get; set; }
    }
}