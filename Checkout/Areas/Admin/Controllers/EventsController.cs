using Checkout.Data;
using Checkout.Models.Common;
using Checkout.Models.Enums;
using Checkout.Areas.Admin.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Checkout.Services;
using Microsoft.EntityFrameworkCore;

namespace Checkout.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = "AdminOnly")]
public class EventsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IOrderService _orders;
    private readonly IEmailService _email;
    private readonly ILogger<EventsController> _log;

    public EventsController(ApplicationDbContext db, IOrderService orders, IEmailService email,
                            ILogger<EventsController> log)
    {
        _db = db; _orders = orders; _email = email; _log = log;
    }

    public IActionResult Index() => RedirectToAction(nameof(Pending));

    public async Task<IActionResult> Pending(int page = 1)
    {
        var result = await _db.Events.AsNoTracking()
            .Where(e => e.Status == EventStatus.Pending)
            .OrderBy(e => e.CreatedAt).ThenBy(e => e.Id)
            .Select(e => new EventApprovalViewModel
            {
                Id = e.Id,
                Title = e.Title,
                Description = e.Description,
                BannerUrl = e.BannerUrl,
                Location = e.Location,
                CategoryName = e.Category.Name,
                OrganizerName = e.Organizer.FullName,
                StartTime = e.StartTime,
                EndTime = e.EndTime,
                Tickets = e.TicketTypes.OrderBy(t => t.Id).Select(t => new ApprovalTicketViewModel
                {
                    Name = t.Name,
                    Price = t.Price,
                    TotalQuantity = t.TotalQuantity
                }).ToList()
            })
            .ToPagedResultAsync(page, 10);

        return View(result);
    }

    // ===== Tất cả sự kiện (để Admin tìm và gỡ) =====
    public async Task<IActionResult> All(string? q, EventStatus? status, int page = 1)
    {
        var query = _db.Events.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            query = query.Where(e => e.Title.Contains(kw) || e.Organizer.FullName.Contains(kw));
        }
        if (status.HasValue)
        {
            var st = status.Value;
            query = query.Where(e => e.Status == st);
        }

        ViewBag.Q = q;
        ViewBag.Status = status;

        var result = await query
            .OrderByDescending(e => e.CreatedAt).ThenByDescending(e => e.Id)
            .Select(e => new AdminEventRowViewModel
            {
                Id = e.Id,
                Title = e.Title,
                OrganizerName = e.Organizer.FullName,
                CategoryName = e.Category.Name,
                Status = e.Status,
                StartTime = e.StartTime,
                PaidOrders = _db.Orders.Count(o => o.EventId == e.Id && o.Status == OrderStatus.Paid),
                Gross = _db.Orders.Where(o => o.EventId == e.Id && o.Status == OrderStatus.Paid).Sum(o => (decimal?)o.TotalAmount) ?? 0,
                Fee = _db.Orders.Where(o => o.EventId == e.Id && o.Status == OrderStatus.Paid).Sum(o => (decimal?)o.PlatformFee) ?? 0,
                RemovalReason = e.RemovalReason
            })
            .ToPagedResultAsync(page, 15);

        return View(result);
    }

    // ===== Gỡ sự kiện vi phạm: chuyển Cancelled + hủy đơn + báo mail =====
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id, string? reason, string? q, EventStatus? status, int page = 1)
    {
        var back = RedirectToAction(nameof(All), new { q, status, page });

        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["Error"] = "Bắt buộc nhập lý do khi gỡ sự kiện.";
            return back;
        }

        var text = reason.Trim();
        if (text.Length > 500) text = text[..500];
        var now = DateTime.Now;

        // Cập nhật nguyên tử: chỉ gỡ được khi chưa ở trạng thái Cancelled (chặn bấm 2 lần)
        var n = await _db.Events
            .Where(e => e.Id == id && e.Status != EventStatus.Cancelled)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Status, EventStatus.Cancelled)
                .SetProperty(e => e.CancelledAt, now)
                .SetProperty(e => e.RemovalReason, text));

        if (n == 0)
        {
            TempData["Error"] = "Sự kiện không tồn tại hoặc đã bị hủy/gỡ trước đó.";
            return back;
        }

        // Hủy đơn + trả vé về kho (M2), rồi gửi mail báo cho người mua (M1)
        var affectedOrderIds = await _orders.CancelOrdersByEventAsync(id);
        try { await _email.SendEventCancelledAsync(affectedOrderIds); }
        catch (Exception ex) { _log.LogError(ex, "Gửi mail báo gỡ sự kiện {EventId} lỗi", id); }

        TempData["Success"] = $"Đã gỡ sự kiện #{id}, hủy {affectedOrderIds.Count} đơn hàng liên quan.";
        return back;
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var now = DateTime.Now;
        var n = await _db.Events
            .Where(e => e.Id == id && e.Status == EventStatus.Pending && e.StartTime > now)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Status, EventStatus.Published)
                .SetProperty(e => e.RejectionReason, (string?)null));

        TempData[n > 0 ? "Success" : "Error"] = n > 0
            ? "Đã duyệt sự kiện, sự kiện đã được công khai."
            : "Không duyệt được: sự kiện không còn chờ duyệt hoặc đã quá giờ bắt đầu. Hãy từ chối kèm lý do.";
        return RedirectToAction(nameof(Pending));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["Error"] = "Bắt buộc nhập lý do khi từ chối.";
            return RedirectToAction(nameof(Pending));
        }

        var text = reason.Trim();
        var n = await _db.Events.Where(e => e.Id == id && e.Status == EventStatus.Pending)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Status, EventStatus.Rejected)
                .SetProperty(e => e.RejectionReason, text));

        TempData[n > 0 ? "Success" : "Error"] = n > 0 ? "Đã từ chối sự kiện." : "Sự kiện không còn ở trạng thái chờ duyệt.";
        return RedirectToAction(nameof(Pending));
    }
}