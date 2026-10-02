using MoveMind.DAO.Entities.Saude;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Enums;
using MoveMind.Util.Helpers;

namespace MoveMind.DAO.Service
{
    public static class MetaPeriodo
    {
        private static readonly TimeZoneInfo Brasilia = ResolveTimeZone();

        public static DateOnly Hoje => DateOnly.FromDateTime(HorarioBrasilia.Agora());

        // As colunas antigas ja guardam instantes UTC. Mantenha esse formato no banco;
        // a API apresenta somente a data de negocio em Brasilia.
        public static DateOnly Data(DateTime utc) => DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Brasilia));

        public static DateTime ParaUtc(DateOnly data) =>
            TimeZoneInfo.ConvertTimeToUtc(data.ToDateTime(TimeOnly.MinValue), Brasilia);

        public static (DateOnly Inicio, DateOnly Fim) Semana(DateOnly data)
        {
            var inicio = data.AddDays(-(int)data.DayOfWeek);
            return (inicio, inicio.AddDays(6));
        }

        public static MetaHabito? Vigente(IEnumerable<MetaHabito> metas, DateOnly data) => metas
            .Where(m => Data(m.DataInicioVigencia) <= data &&
                (!m.DataFimVigencia.HasValue || Data(m.DataFimVigencia.Value) >= data))
            .OrderByDescending(m => m.DataInicioVigencia).FirstOrDefault();

        public static decimal ValorBase(MetaHabito meta) => meta.Unidade.ToLowerInvariant() switch
        {
            "mililitros" => meta.ValorAlvo,
            "litros" => meta.ValorAlvo * 1000m,
            "minutos" => meta.ValorAlvo,
            "horas" => meta.ValorAlvo * 60m,
            _ => throw new InvalidOperationException("Unidade da meta invalida.")
        };

        public static decimal AlvoParaDias(MetaHabito? meta, int dias, decimal referenciaDiaria) =>
            meta is null ? referenciaDiaria * dias :
            meta.Periodicidade == PeriodicidadeMeta.Semanal
                ? ValorBase(meta) * dias / 7m
                : ValorBase(meta) * dias;

        public static MetaPeriodoResumoDTO Resumir(
            IEnumerable<MetaHabito> metas, DateOnly inicio, DateOnly fim,
            decimal referenciaDiaria, decimal realizado)
        {
            var lista = metas.ToArray();
            var alvo = 0m;
            var configurada = false;
            var padrao = false;
            var semanal = false;
            var diaria = false;
            for (var data = inicio; data <= fim; data = data.AddDays(1))
            {
                var meta = Vigente(lista, data);
                configurada |= meta is not null;
                padrao |= meta is null;
                semanal |= meta?.Periodicidade == PeriodicidadeMeta.Semanal;
                diaria |= meta is null || meta?.Periodicidade == PeriodicidadeMeta.Diaria;
                alvo += AlvoParaDias(meta, 1, referenciaDiaria);
            }
            return new MetaPeriodoResumoDTO
            {
                Inicio = inicio,
                Fim = fim,
                Periodicidade = semanal && diaria ? "mista" : semanal ? "semanal" : "diaria",
                Alvo = Math.Round(alvo, 2),
                Realizado = realizado,
                Percentual = alvo <= 0 ? 0 : Math.Round(realizado / alvo * 100m, 2),
                MetaConfigurada = configurada,
                MetaPadraoAplicada = padrao
            };
        }

        private static TimeZoneInfo ResolveTimeZone()
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"); }
            catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time"); }
        }
    }
}
