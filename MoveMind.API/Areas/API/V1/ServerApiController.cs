using Microsoft.AspNetCore.Mvc;

namespace MoveMind.API.Areas.API.V1
{
    [ApiController]
    [Area("API")]
    [Route("api/v1/server")]
    public class ServerApiController : ControllerBase
    {
        [HttpGet]
        public IActionResult Get()
        {
            return Ok(new
            {
                message = "MoveMind API server is running",
                status = "ok"
            });
        }

        [HttpGet("ping")]
        public IActionResult Ping()
        {
            return Ok(new
            {
                message = "Pong",
                status = "ok"
            });
        }
    }
}
