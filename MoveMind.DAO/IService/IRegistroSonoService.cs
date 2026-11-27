using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.IService
{
    public interface IRegistroSonoService
    {
        Task<ServiceResult<ResultadoPaginado<RegistroSonoResponseDTO>>> ListarAsync(int usuarioId, RegistroSonoListagemRequestDTO request, CancellationToken cancellationToken = default);
        Task<ServiceResult<RegistroSonoResponseDTO>> CriarAsync(int usuarioId, RegistroSonoRequestDTO request, CancellationToken cancellationToken = default);
        Task<ServiceResult<RegistroSonoResponseDTO>> AtualizarAsync(int usuarioId, int id, RegistroSonoRequestDTO request, CancellationToken cancellationToken = default);
        Task<ServiceResult> ExcluirAsync(int usuarioId, int id, CancellationToken cancellationToken = default);
        Task<ServiceResult<RegistroSonoResumoResponseDTO>> ObterResumoAsync(int usuarioId, DateOnly? inicio, DateOnly? fim, bool porFimSono = false, CancellationToken cancellationToken = default);
    }
}
