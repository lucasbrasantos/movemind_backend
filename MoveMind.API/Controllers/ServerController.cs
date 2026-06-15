using Microsoft.AspNetCore.Mvc;

namespace MoveMind.API.Controllers
{
    [ApiExplorerSettings(IgnoreApi = true)]
    [Route("[controller]")]
    public class ServerController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        {
            return Ok("Server is running...");
        }
    }
}
