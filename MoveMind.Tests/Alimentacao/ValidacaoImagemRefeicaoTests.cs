using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Service;
using MoveMind.Util.Enums;
using MoveMind.Util.Helpers;
using MoveMind.Util.Responses;
using System.Text;
using Xunit;

namespace MoveMind.Tests.Alimentacao;

public class ValidacaoImagemRefeicaoTests
{
    // Cabeçalhos estruturais para exercitar os limites de dimensões; não são um teste de decodificação JPEG.
    private static byte[] CabecalhoJpeg(ushort largura, ushort altura) =>
    [
        0xff, 0xd8,
        0xff, 0xc0, 0x00, 0x11, 0x08, (byte)(altura >> 8), (byte)(altura & 0xff), (byte)(largura >> 8), (byte)(largura & 0xff),
        0x03, 0x01, 0x11, 0x00, 0x02, 0x11, 0x01, 0x03, 0x11, 0x01,
        0xff, 0xda, 0x00, 0x0c, 0x03, 0x01, 0x00, 0x02, 0x11, 0x03, 0x11, 0x00, 0x3f, 0x00,
        0x00, 0xff, 0xd9
    ];

    private static AnaliseRefeicaoService Service(AlimentacaoTests.Fixture f, int pixels) => new(f.Context, f.Fotos, f.IA, f.Catalogo,
        Options.Create(new AnaliseRefeicaoOptions { ImagemMaxPixels = pixels }), NullLogger<AnaliseRefeicaoService>.Instance,
        Options.Create(new GeminiOptions { TimeoutSegundos = 60 }), Options.Create(new SupabaseOptions()));

    [Fact]
    public void Jpeg24MegapixelsAceitoNoPadraoELimitesPermanecemAplicados()
    {
        var jpeg = CabecalhoJpeg(4000, 6000);
        var resultado = ValidacaoImagemRefeicao.Validar(jpeg);
        Assert.Equal("image/jpeg", resultado.ContentType); Assert.Equal(4000u, resultado.Largura); Assert.Equal(6000u, resultado.Altura);
        Assert.False(resultado.ExcedeLimiteDimensoes);
        Assert.True(ValidacaoImagemRefeicao.Validar(jpeg, 20000000).ExcedeLimiteDimensoes);
        Assert.Equal("image/jpeg", ValidacaoImagemRefeicao.ContentType(CabecalhoJpeg(8000, 4000)));
        Assert.True(ValidacaoImagemRefeicao.Validar(CabecalhoJpeg(6000, 6000)).ExcedeLimiteDimensoes);
        Assert.True(ValidacaoImagemRefeicao.Validar(CabecalhoJpeg(10001, 1)).ExcedeLimiteDimensoes);
        Assert.Null(ValidacaoImagemRefeicao.ContentType(CabecalhoJpeg(0, 1000)));
    }

    [Fact]
    public async Task UploadEWorkerUsamOMesmoLimiteConfiguradoParaJpeg24Megapixels()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed();
        var service = Service(f, 32000000);
        var envio = await service.CriarAsync(1, Guid.NewGuid(), CabecalhoJpeg(4000, 6000), "image/jpeg");
        Assert.True(envio.Success); Assert.Equal(202, envio.StatusCode);
        Assert.True(await service.ProcessarProximaAsync());
        var resultado = await service.ObterAsync(1, envio.Data!.Id);
        Assert.Equal(EstadoAnaliseRefeicao.AguardandoConfirmacao, resultado.Data!.Estado); Assert.Equal(1, f.IA.Chamadas);
    }

    [Fact]
    public async Task ResolucaoExcedidaInformaDimensoesSemPersistirOuChamarProvedores()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed();
        var envio = await Service(f, 20000000).CriarAsync(1, Guid.NewGuid(), CabecalhoJpeg(4000, 6000), "image/jpeg");
        Assert.False(envio.Success); Assert.Equal(ServiceResultType.ValidationError, envio.Type);
        Assert.Contains("4000x6000", envio.Message); Assert.Contains("20000000 pixels", envio.Message);
        Assert.Empty(f.Context.AnalisesImagemRefeicao); Assert.Empty(f.Fotos.Objetos); Assert.Equal(0, f.IA.Chamadas);
    }

    [Fact]
    public async Task MimeDivergenteInformaTipoEsperadoSemConfundirComResolucao()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed();
        var envio = await Service(f, 32000000).CriarAsync(1, Guid.NewGuid(), CabecalhoJpeg(4000, 6000), "image/png");
        Assert.False(envio.Success); Assert.Contains("Content-Type", envio.Message); Assert.Contains("image/jpeg", envio.Message);
        Assert.DoesNotContain("excede", envio.Message); Assert.Empty(f.Fotos.Objetos);
    }

    [Fact]
    public async Task ArquivoRenomeadoInformaConteudoInvalidoSemConfundirComMime()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed();
        var envio = await Service(f, 32000000).CriarAsync(1, Guid.NewGuid(), Encoding.UTF8.GetBytes("nao e um JPEG"), "image/jpeg");
        Assert.False(envio.Success); Assert.Contains("conteudo do arquivo", envio.Message); Assert.DoesNotContain("Content-Type", envio.Message);
        Assert.Empty(f.Context.AnalisesImagemRefeicao); Assert.Empty(f.Fotos.Objetos);
    }
}
