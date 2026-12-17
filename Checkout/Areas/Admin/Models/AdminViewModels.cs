using Checkout.Models.Enums;

namespace Checkout.Areas.Admin.Models;

// ===== Tất cả sự kiện + Gỡ sự kiện =====
public class AdminEventRowViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string OrganizerName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public EventStatus Status { get; set; }
    public DateTime StartTime { get; set; }
    public int PaidOrders { get; set; }
    public decimal Gross { get; set; }
    public decimal Fee { get; set; }
    public string? RemovalReason { get; set; }
}

// ===== Kiểm duyệt bình luận =====
public class AdminCommentRowViewModel
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsHidden { get; set; }
}

// ===== Doanh thu nền tảng =====
public class RevenueLineViewModel
{
    public string Label { get; set; } = string.Empty;
    public string? Sub { get; set; }
    public int Orders { get; set; }
    public decimal Gross { get; set; }
    public decimal Fee { get; set; }
    public decimal Net => Gross - Fee;
}

public class PlatformRevenueViewModel
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public decimal CommissionRate { get; set; }
    public int TotalOrders { get; set; }
    public decimal TotalGross { get; set; }
    public decimal TotalFee { get; set; }
    public List<RevenueLineViewModel> ByMonth { get; set; } = new();
    public List<RevenueLineViewModel> ByOrganizer { get; set; } = new();
    public List<RevenueLineViewModel> ByEvent { get; set; } = new();
}
