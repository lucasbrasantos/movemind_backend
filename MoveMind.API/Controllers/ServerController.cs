using Microsoft.AspNetCore.Mvc;

namespace MoveMind.API.Controllers
{
    [ApiExplorerSettings(IgnoreApi = true)]
    public class ServerController : Controller
    {
        public IActionResult Index()
        {
            return Ok("Server is running...");
        }

        [Route("ping")]
        public IActionResult Ping()
        {
            return Ok("Pong");
        }
    }
}
