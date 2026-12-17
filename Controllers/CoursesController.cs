using Microsoft.AspNetCore.Mvc;
using MyFirstMVC.Services;

namespace MyFirstMVC.Controllers;

public class CoursesController : Controller
{
    private readonly CourseService _courseService;

    public CoursesController(CourseService courseService)
    {
        _courseService = courseService;
    }

    public IActionResult Index()
    {
        var courses = _courseService.GetAll();
        return View(courses);
    }
}
