namespace MoveMind.DAO.Models.API
{
    public class GeminiOptions
    {
        public string ApiKey { get; set; } = string.Empty;
        public string Model { get; set; } = "gemini-3.8-flash";
        public int TimeoutSegundos { get; set; } = 60;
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
        public int IntervaloFilaSegundos { get; set; } = 2;
        public int ProcessamentoLimiteSegundos { get; set; } = 120;
        public int ExpiracaoHoras { get; set; } = 24;
        public int ImagemMaxBytes { get; set; } = 5 * 1024 * 1024;
        public int ImagemMaxPixels { get; set; } = MoveMind.Util.Helpers.ValidacaoImagemRefeicao.LimitePixelsPadrao;
    }
}
