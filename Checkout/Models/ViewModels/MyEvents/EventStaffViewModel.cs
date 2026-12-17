namespace Checkout.Models.ViewModels.MyEvents;

// StaffRowViewModel được định nghĩa trong MyEventsViewModels.cs (bản đầy đủ hơn), không khai báo lại ở đây.

public class AssignStaffViewModel
{
    public int EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public List<StaffRowViewModel> Assigned { get; set; } = new();
    public List<StaffRowViewModel> Available { get; set; } = new();
    public bool HasAnyStaff { get; set; }
}