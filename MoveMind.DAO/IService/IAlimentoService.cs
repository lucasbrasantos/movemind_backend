using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.IService
{
    public interface IAlimentoService
    {
        Task<ServiceResult<ResultadoPaginado<AlimentoResumoDTO>>> ListarAsync(ListagemPaginadaRequest request, CancellationToken cancellationToken = default);
        Task<ServiceResult<AlimentoResponseDTO>> ObterAsync(int id, CancellationToken cancellationToken = default);
        Task<AlimentoSugestaoDTO[]> SugerirAsync(string nome, string? preparo, CancellationToken cancellationToken = default);
    }
}
