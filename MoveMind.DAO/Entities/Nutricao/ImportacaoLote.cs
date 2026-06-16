using MoveMind.DAO.Entities.Identity;
using MoveMind.Util.Enums;

namespace MoveMind.DAO.Entities.Nutricao
{
    public class ImportacaoLote
    {
        public int Id { get; set; }
        public int FonteId { get; set; }
        public int? ImportadoPorUsuarioId { get; set; }
        public string ArquivoNome { get; set; } = string.Empty;
        public string ArquivoHash { get; set; } = string.Empty;
        public string FormatoArquivo { get; set; } = string.Empty;
        public StatusImportacaoLote Status { get; set; } = StatusImportacaoLote.Pendente;
        public int TotalRegistros { get; set; }
        public int RegistrosCriados { get; set; }
        public int RegistrosAtualizados { get; set; }
        public int RegistrosIgnorados { get; set; }
        public int RegistrosComErro { get; set; }
        public DateTime IniciadoEm { get; set; }
        public DateTime? FinalizadoEm { get; set; }
        public string? Observacoes { get; set; }
        public string? PayloadResumoJson { get; set; }

        public Fonte Fonte { get; set; } = null!;
        public Usuario? ImportadoPorUsuario { get; set; }
        public ICollection<AlimentoFonte> AlimentosFonte { get; set; } = [];
        public ICollection<NutrienteFonte> NutrientesFonte { get; set; } = [];
        public ICollection<AlimentoNutrienteFonte> AlimentosNutrientesFonte { get; set; } = [];
        public ICollection<AlimentoNutriente> AlimentosNutrientes { get; set; } = [];
    }
}
