using Checkout.Areas.Admin.Models;
using Checkout.Data;
using Checkout.Models.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Checkout.Areas.Admin.Controllers;

/// <summary>Admin kiểm duyệt bình luận: ẩn/hiện (IsHidden) hoặc xóa hẳn.</summary>
[Area("Admin")]
[Authorize(Policy = "AdminOnly")]
public class CommentsController : Controller
{
    private readonly ApplicationDbContext _db;
    public CommentsController(ApplicationDbContext db) => _db = db;

    // state: "" = tất cả, "visible" = đang hiển thị, "hidden" = đã ẩn
    public async Task<IActionResult> Index(string? q, string? state, int page = 1)
    {
        var query = _db.EventComments.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            query = query.Where(c => c.Content.Contains(kw) || c.User.FullName.Contains(kw)
                                     || c.User.Email.Contains(kw) || c.Event.Title.Contains(kw));
        }
        if (state == "visible") query = query.Where(c => !c.IsHidden);
        else if (state == "hidden") query = query.Where(c => c.IsHidden);

        ViewBag.Q = q;
        ViewBag.State = state;

        var result = await query
            .OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
            .Select(c => new AdminCommentRowViewModel
            {
                Id = c.Id,
                EventId = c.EventId,
                EventTitle = c.Event.Title,
                UserName = c.User.FullName,
                UserEmail = c.User.Email,
                Content = c.Content,
                CreatedAt = c.CreatedAt,
                IsHidden = c.IsHidden
            })
            .ToPagedResultAsync(page, 20);

        return View(result);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetHidden(int id, bool hidden, string? q, string? state, int page = 1)
    {
        var n = await _db.EventComments.Where(c => c.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.IsHidden, hidden));

        TempData[n > 0 ? "Success" : "Error"] = n > 0
            ? (hidden ? "Đã ẩn bình luận." : "Đã hiện lại bình luận.")
            : "Không tìm thấy bình luận.";
        return RedirectToAction(nameof(Index), new { q, state, page });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string? q, string? state, int page = 1)
    {
        var n = await _db.EventComments.Where(c => c.Id == id).ExecuteDeleteAsync();
        TempData[n > 0 ? "Success" : "Error"] = n > 0 ? "Đã xóa bình luận." : "Không tìm thấy bình luận.";
        return RedirectToAction(nameof(Index), new { q, state, page });
    }
}
