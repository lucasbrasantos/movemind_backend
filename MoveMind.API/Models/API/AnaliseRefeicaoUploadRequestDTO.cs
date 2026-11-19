namespace MoveMind.API.Models.API
{
    // IFormFile pertence ao transporte HTTP; os contratos do fluxo ficam no DAO.
    public class AnaliseRefeicaoUploadRequestDTO
    {
        public Guid IdRequisicao { get; set; }
        public IFormFile? Imagem { get; set; }
    }
}
