using Microsoft.AspNetCore.Mvc;

namespace MoveMind.API.Areas.API.V1
{
    [ApiController]
    [Area("API")]
    [Route("api/v1/test")]
    public class TestController : ControllerBase
    {
        [HttpGet]
        public IActionResult Get()
        {
            return Ok(new
            {
                message = "MoveMind API test endpoint",
                status = "ok"
            });
        }

        [HttpGet("ping")]
        public IActionResult ping()
        {
            return Ok(new
            {
                message = "MoveMind API ping endpoint",
                status = "ok"
            });
        }
    }
}
