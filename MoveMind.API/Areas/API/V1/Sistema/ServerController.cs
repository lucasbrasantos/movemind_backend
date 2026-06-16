using Microsoft.AspNetCore.Mvc;
using MoveMind.API.Extensions;
using MoveMind.Util.Responses;

namespace MoveMind.API.Areas.API.V1.Sistema
{
    [ApiController]
    [Area("API")]
    [Route("api/v1/server")]
    public class ServerController : ControllerBase
    {
        [HttpGet("status")]
        public IActionResult Status()
        {
            var response = new
            {
                message = "MoveMind API server is running",
                status = "ok"
            };

            return this.CreateResponse(ServiceResult<object>.Ok(response));
        }

        [HttpGet("ping")]
        public IActionResult Ping()
        {
            var response = new
            {
                message = "Pong",
                status = "ok"
            };

            return this.CreateResponse(ServiceResult<object>.Ok(response));
        }
    }
}
