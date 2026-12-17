using Microsoft.AspNetCore.Mvc;
using MyFirstMVC.Services;

namespace MyFirstMVC.Controllers;

public class PaymentsController : Controller
{
    private readonly CourseService _courseService;
    private readonly KashierService _kashierService;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(
        CourseService courseService,
        KashierService kashierService,
        ILogger<PaymentsController> logger)
    {
        _courseService = courseService;
        _kashierService = kashierService;
        _logger = logger;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(int courseId, CancellationToken cancellationToken)
    {
        var course = _courseService.GetById(courseId);
        if (course is null)
        {
            TempData["PaymentError"] = "Selected course was not found.";
            return RedirectToAction("Index", "Courses");
        }

        var orderId = $"ORD-{course.Id}-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}";

        var merchantRedirectUrl =
          "https://squeeze-gratified-scrutiny.ngrok-free.dev/Payments/Return";
        

        _logger.LogInformation("Merchant redirect URL: {Url}", merchantRedirectUrl);

        const string customerEmail = "student@example.com";

        try
        {
            var sessionUrl = await _kashierService.CreatePaymentSessionAsync(
                course.Price,
                orderId,
                customerEmail,
                merchantRedirectUrl,
                cancellationToken);

            return Redirect(sessionUrl);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start Kashier checkout for course {CourseId}, order {OrderId}.", course.Id, orderId);
            TempData["PaymentError"] = "Unable to start payment session right now. Please try again.";
            return RedirectToAction("Index", "Courses");
        }
    }

    [HttpGet]
    public IActionResult Return()
    {
        return Content("Returned from Kashier checkout. Payment verification will be added in the next milestone.");
    }
}
