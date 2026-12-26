using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using ScoreTracker.Web.Components.Recaps;

namespace ScoreTracker.Web.Pages.Dev;

public sealed class MockedRecapModel(IWebHostEnvironment environment, IConfiguration configuration) : PageModel
{
    private const string Setting = "RecapMocks:Folder";

    public OpenedRecap Recap { get; private set; } = null!;

    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (!environment.IsDevelopment()) context.Result = NotFound();
        else if (string.IsNullOrEmpty(configuration[Setting]))
            context.Result = Content($"{Setting} has to name the folder with the mocks' cast.json in it.");
    }

    public IActionResult OnGet(string who, string viewer = RecapCast.Self, bool final = false, bool late = false)
    {
        if (new RecapCast(configuration[Setting]!).Open(who, viewer, final, late) is not { } recap) return NotFound();

        Recap = recap;
        return Page();
    }

    public IActionResult OnGetPicture(string file)
    {
        using var folder = new PhysicalFileProvider(configuration[Setting]!);
        var picture = folder.GetFileInfo(file);
        return picture.Exists && new FileExtensionContentTypeProvider().TryGetContentType(picture.Name, out var type)
            ? File(picture.CreateReadStream(), type)
            : NotFound();
    }
}
