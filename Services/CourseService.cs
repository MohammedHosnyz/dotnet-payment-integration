using MyFirstMVC.Models;

namespace MyFirstMVC.Services;

public class CourseService
{
    private static readonly IReadOnlyList<Course> _courses =
    [
        new Course
        {
            Id = 1,
            Name = "ASP.NET Core Fundamentals",
            Description = "Learn backend development with C#.",
            Instructor = "Abdallah Samer",
            ImageUrl = "/images/courses/aspnet.jpg",
            Price = 100m
        },
        new Course
        {
            Id = 2,
            Name = "C# Programming",
            Description = "Learn C# from the ground up.",
            Instructor = "Omar Hassan",
            ImageUrl = "/images/courses/csharp.jpg",
            Price = 150m
        },
        new Course
        {
            Id = 3,
            Name = "SQL for Developers",
            Description = "Learn databases and SQL queries.",
            Instructor = "Nour El-Din",
            ImageUrl = "/images/courses/sql.jpg",
            Price = 200m
        }
    ];

    public IReadOnlyList<Course> GetAll() => _courses;

    public Course? GetById(int id) => _courses.FirstOrDefault(c => c.Id == id);
}
