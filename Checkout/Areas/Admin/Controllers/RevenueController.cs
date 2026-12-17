using Checkout.Areas.Admin.Models;
using Checkout.Data;
using Checkout.Models.Enums;
using Checkout.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Checkout.Areas.Admin.Controllers;

/// <summary>Doanh thu nền tảng = tổng phí hoa hồng của các đơn ĐÃ THANH TOÁN (đơn hủy/hết hạn không tính).</summary>
[Area("Admin")]
[Authorize(Policy = "AdminOnly")]
public class RevenueController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly PlatformOptions _platform;

    public RevenueController(ApplicationDbContext db, IOptions<PlatformOptions> platform)
    {
        _db = db;
        _platform = platform.Value;
    }

    public async Task<IActionResult> Index(DateTime? from, DateTime? to)
    {
        var q = _db.Orders.AsNoTracking().Where(o => o.Status == OrderStatus.Paid);
        if (from.HasValue)
        {
            var f = from.Value.Date;
            q = q.Where(o => (o.PaidAt ?? o.CreatedAt) >= f);
        }
        if (to.HasValue)
        {
            var t = to.Value.Date.AddDays(1);
            q = q.Where(o => (o.PaidAt ?? o.CreatedAt) < t);
        }

        // Đồ án quy mô nhỏ: tải các cột cần thiết rồi gom nhóm trong C# cho đơn giản
        var rows = await q.Select(o => new
        {
            When = o.PaidAt ?? o.CreatedAt,
            o.EventId,
            EventTitle = o.Event.Title,
            OrganizerId = o.Event.OrganizerId,
            OrganizerName = o.Event.Organizer.FullName,
            o.TotalAmount,
            o.PlatformFee
        }).ToListAsync();

        var vm = new PlatformRevenueViewModel
        {
            From = from,
            To = to,
            CommissionRate = _platform.CommissionRate,
            TotalOrders = rows.Count,
            TotalGross = rows.Sum(r => r.TotalAmount),
            TotalFee = rows.Sum(r => r.PlatformFee),
            ByMonth = rows
                .GroupBy(r => new { r.When.Year, r.When.Month })
                .OrderByDescending(g => g.Key.Year).ThenByDescending(g => g.Key.Month)
                .Select(g => new RevenueLineViewModel
                {
                    Label = $"{g.Key.Month:00}/{g.Key.Year}",
                    Orders = g.Count(),
                    Gross = g.Sum(x => x.TotalAmount),
                    Fee = g.Sum(x => x.PlatformFee)
                }).ToList(),
            ByOrganizer = rows
                .GroupBy(r => new { r.OrganizerId, r.OrganizerName })
                .Select(g => new RevenueLineViewModel
                {
                    Label = g.Key.OrganizerName,
                    Orders = g.Count(),
                    Gross = g.Sum(x => x.TotalAmount),
                    Fee = g.Sum(x => x.PlatformFee)
                }).OrderByDescending(x => x.Fee).ToList(),
            ByEvent = rows
                .GroupBy(r => new { r.EventId, r.EventTitle, r.OrganizerName })
                .Select(g => new RevenueLineViewModel
                {
                    Label = g.Key.EventTitle,
                    Sub = g.Key.OrganizerName,
                    Orders = g.Count(),
                    Gross = g.Sum(x => x.TotalAmount),
                    Fee = g.Sum(x => x.PlatformFee)
                }).OrderByDescending(x => x.Fee).Take(20).ToList()
        };

        return View(vm);
    }
}
