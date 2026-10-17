using Microsoft.AspNetCore.Mvc;
using MoveMind.API.Extensions;
using MoveMind.Util.Responses;
using Xunit;

namespace MoveMind.Tests.Alimentacao;

public class ControllerResponseTests
{
    private sealed class Controller : ControllerBase { }
    [Fact]
    public void ExclusaoNaoSerializaEnvelopeEm204()
    {
        var controller = new Controller();
        Assert.IsType<NoContentResult>(controller.CreateResponse(ServiceResult.NoContent()));
        Assert.IsType<NoContentResult>(controller.CreateResponse(ServiceResult<object>.NoContent()));
        var sucesso = Assert.IsType<ObjectResult>(controller.CreateResponse(ServiceResult.Ok()));
        Assert.Equal(200, sucesso.StatusCode);
        Assert.True(Assert.IsType<ResponseObject<object>>(sucesso.Value).IsRequestSuccessful);
    }
}
