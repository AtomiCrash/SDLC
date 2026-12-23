using Microsoft.AspNetCore.Mvc;

if (args.Contains("--check")) { Checks.Run(); return; }
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
var path = Path.Combine(builder.Environment.ContentRootPath,"App_Data","demo.json");
builder.Services.AddSingleton<IStateStore>(new JsonStateStore(path));
builder.Services.AddSingleton<LessonDemo>();
var app = builder.Build();
app.MapDefaultControllerRoute();
app.Run();

[AutoValidateAntiforgeryToken]
public class HomeController(LessonDemo model) : Controller
{
    [HttpGet]
    public IActionResult Index([FromQuery] HistoryFilter filter)
    {
        if (!ModelState.IsValid || filter.From>filter.To)
        {
            ViewData["Error"]="Проверьте начало и конец периода.";
            return View(new HistoryPage(model.Snapshot() with { Rows=[], Notices=[] }, filter));
        }
        return View(new HistoryPage(model.Snapshot(filter),filter));
    }

    [HttpPost]
    public IActionResult Change(string operation, int id, int days, string client="Анна")
    {
        try { TempData["Status"] = model.Change(operation,id,days,client); }
        catch (InvalidOperationException e) { TempData["Status"] = e.Message; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        { TempData["Status"]="Запись не удалась. Состояние оставлено без изменений."; }
        return RedirectToAction(nameof(Index));
    }
}
