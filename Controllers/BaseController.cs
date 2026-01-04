using HardwareStore.Services;
using Microsoft.AspNetCore.Mvc;

namespace HardwareStore.Controllers
{
    public class BaseController : Controller
    {
        protected readonly ISessionService _sessionService;

        public BaseController(ISessionService sessionService)
        {
            _sessionService = sessionService;
        }

        protected void SetUserInViewData()
        {
            ViewData["IsAuthenticated"] = _sessionService.IsUserAuthenticated();
            ViewData["UserName"] = _sessionService.GetUserName();
            ViewData["UserId"] = _sessionService.GetUserId();
            ViewData["IsAdmin"] = _sessionService.IsAdmin();
        }
    }
}