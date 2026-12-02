using System.ComponentModel.DataAnnotations;
using Genealogy.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Genealogy.Pages.Admin;

public sealed class AnnouncementsModel(ClubData data) : PageModel
{
    [BindProperty]
    public AnnouncementInput Input { get; set; } = new();

    [TempData]
    public string? Status { get; set; }

    public long? AnnouncementId { get; private set; }
    public IReadOnlyList<Announcement> Announcements { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync([FromRoute] long? id)
    {
        AnnouncementId = id;
        if (id is null)
            return await ListAsync();

        var announcement = await data.FindAnnouncementAsync(id.Value);
        if (announcement is null)
            return NotFound();

        Input.Heading = announcement.Heading;
        Input.Message = announcement.Message;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync([FromRoute] long? id)
    {
        AnnouncementId = id;
        var message = Input.Message?.ReplaceLineEndings("\n") ?? "";
        if (message.Length > AnnouncementInput.MessageMaxLength)
        {
            ModelState.AddModelError("Input.Message",
                $"The message must be {AnnouncementInput.MessageMaxLength:N0} characters or fewer.");
        }

        if (!ModelState.IsValid)
            return id is null ? await ListAsync() : Page();

        var announcement = new Announcement(id ?? 0, Input.Heading.Trim(), message.Trim());
        if (!await data.SaveAnnouncementAsync(announcement))
            return NotFound();

        Status = id is null ? "Announcement posted." : "Announcement updated.";
        return RedirectToPage(new { id = (long?)null });
    }

    public async Task<IActionResult> OnPostDeleteAsync([FromRoute] long id)
    {
        if (!await data.DeleteAnnouncementAsync(id))
            return NotFound();

        Status = "Announcement deleted.";
        return RedirectToPage(new { id = (long?)null });
    }

    private async Task<PageResult> ListAsync()
    {
        Announcements = await data.ListAnnouncementsAsync();
        return Page();
    }

    public sealed class AnnouncementInput
    {
        public const int HeadingMaxLength = 160;
        public const int MessageMaxLength = 1000;

        [Required, StringLength(HeadingMaxLength)]
        public string Heading { get; set; } = "";

        [Required]
        public string Message { get; set; } = "";
    }
}
