namespace MoveMind.DAO.Models.API
{
    public class GeminiOptions
    {
        public const int TimeoutMaximoSegundos = 300;
        public string ApiKey { get; set; } = string.Empty;
        public string Model { get; set; } = "gemini-3.8-flash";
        public int TimeoutSegundos { get; set; } = 180;
        public string? ThinkingLevel { get; set; } = "low";
        public int MaxOutputTokens { get; set; } = 4096;
        public int EsperaLimiteSegundos { get; set; } = 60;
        public int EsperaIndisponibilidadeSegundos { get; set; } = 15;
    }

    public class SupabaseOptions
    {
        public string Url { get; set; } = string.Empty;
        public string SecretKey { get; set; } = string.Empty;
        public string Bucket { get; set; } = "movemind-refeicoes";
        public int TimeoutSegundos { get; set; } = 30;
        public int UrlValidadeSegundos { get; set; } = 300;
    }

    public class AnaliseRefeicaoOptions
    {
        public string Fluxo { get; set; } = "Legado";
        public NovoFluxoAnaliseOptions NovoFluxo { get; set; } = new();
        public int IntervaloFilaSegundos { get; set; } = 2;
        public int ProcessamentoLimiteSegundos { get; set; } = 120;
        public int ExpiracaoHoras { get; set; } = 24;
        public int ImagemMaxBytes { get; set; } = 5 * 1024 * 1024;
        public int ImagemMaxPixels { get; set; } = MoveMind.Util.Helpers.ValidacaoImagemRefeicao.LimitePixelsPadrao;
    }

    public class NovoFluxoAnaliseOptions
    {
        public bool EstimativaIAHabilitada { get; set; } = true;
        public int MaxCandidatosInternos { get; set; } = 15;
        public int MaxPreCandidatosPorItem { get; set; } = 50;
        public int ProcessamentoLimiteSegundos { get; set; } = 240;
    }

    public class SeedNutricionalOptions
    {
        public bool Enabled { get; set; }
        public int TamanhoLote { get; set; } = 100;
        public List<ArquivoSeedNutricionalOptions> Arquivos { get; set; } = [];
    }

    public class ArquivoSeedNutricionalOptions
    {
        public string Fonte { get; set; } = "TBCA";
        public string Perfil { get; set; } = "TbcaJsonl";
        public string Caminho { get; set; } = string.Empty;
    }
}
