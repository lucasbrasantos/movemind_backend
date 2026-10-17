using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;

namespace MoveMind.DAO.IService
{
    public interface IImagemRefeicaoStorage
    {
        bool Configurado { get; }
        Task EnviarAsync(string objeto, byte[] imagem, string contentType, CancellationToken cancellationToken = default);
        Task<byte[]> LerAsync(string objeto, CancellationToken cancellationToken = default);
        Task<FotoRefeicaoResponseDTO> AssinarAsync(string objeto, CancellationToken cancellationToken = default);
        Task ExcluirAsync(string objeto, CancellationToken cancellationToken = default);
    }

    public interface IIdentificacaoImagemRefeicaoService
    {
        bool Configurado { get; }
        Task<IdentificacaoImagemRefeicao> IdentificarAsync(byte[] imagem, string contentType, CancellationToken cancellationToken = default);
        Task<SessaoIdentificacaoImagem2> IdentificarAsync2(byte[] imagem, string contentType, CancellationToken cancellationToken = default);
        Task<ResultadoCorrelacaoImagem2> CorrelacionarAsync2(SessaoIdentificacaoImagem2 sessao, Dictionary<Guid, AlimentoSugestaoDTO[]> candidatos, CancellationToken cancellationToken = default);
        Task<EstimativaNutrientesImagem2[]> EstimarNutrientesAsync2(SessaoIdentificacaoImagem2 sessao, Guid[] itens, CancellationToken cancellationToken = default);
    }
}
