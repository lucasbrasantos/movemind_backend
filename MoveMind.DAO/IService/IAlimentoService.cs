using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.IService
{
    public interface IAlimentoService
    {
        Task<ServiceResult<ResultadoPaginado<AlimentoResumoDTO>>> ListarAsync(ListagemPaginadaRequest request, CancellationToken cancellationToken = default);
        Task<ServiceResult<AlimentoResponseDTO>> ObterAsync(int id, CancellationToken cancellationToken = default);
        Task<Dictionary<int, AlimentoResponseDTO>> ObterEmLoteAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default);
        Task<AlimentoSugestaoDTO[]> SugerirAsync(string nome, string? preparo, CancellationToken cancellationToken = default);
        Task<AlimentoSugestaoDTO[]> SugerirAsync2(string nome, string? preparo, CancellationToken cancellationToken = default);
        Task<Dictionary<Guid, AlimentoSugestaoDTO[]>> SugerirEmLoteAsync2(AlimentoImagem2[] alimentos, int limite, CancellationToken cancellationToken = default);
    }
}
