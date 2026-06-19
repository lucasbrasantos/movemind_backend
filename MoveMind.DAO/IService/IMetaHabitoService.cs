using MoveMind.DAO.Models.API;
using MoveMind.Util.Enums;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.IService
{
    public interface IMetaHabitoService
    {
        Task<ServiceResult<MetasHabitoResponseDTO>> ObterMetasAsync(int usuarioId, CancellationToken cancellationToken = default);

        Task<ServiceResult<MetasHabitoResponseDTO>> SalvarMetasAsync(int usuarioId, MetasHabitoRequestDTO request, CancellationToken cancellationToken = default);

        Task<ServiceResult<MetaHabitoResponseDTO>> ObterMetaAsync(int usuarioId, string tipoHabito, CancellationToken cancellationToken = default);

        Task<ServiceResult<MetaHabitoResponseDTO>> SalvarMetaAsync(int usuarioId, string tipoHabito, MetaHabitoRequestDTO request, CancellationToken cancellationToken = default);

        Task<ServiceResult<MetaHabitoResponseDTO>> SalvarMetaPorTipoAsync(int usuarioId, TipoHabito tipoHabito, MetaHabitoRequestDTO request, CancellationToken cancellationToken = default);
    }
}
