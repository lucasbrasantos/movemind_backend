using System.Globalization;
using MoveMind.DAO.Entities.Saude;
using MoveMind.Util.Enums;
using MoveMind.Util.Helpers;

namespace MoveMind.DAO.Service;

internal static class LembreteAgenda
{
    public static bool LerHorario(string? texto, out TimeOnly horario) =>
        TimeOnly.TryParseExact(texto, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out horario);

    public static string Formatar(TimeOnly horario) => horario.ToString("HH:mm", CultureInfo.InvariantCulture);

    public static IEnumerable<TimeOnly> Horarios(Lembrete lembrete)
    {
        yield return TimeOnly.FromTimeSpan(lembrete.Horario);
        foreach (var extra in lembrete.HorariosAdicionais.Split(',', StringSplitOptions.RemoveEmptyEntries))
            if (LerHorario(extra, out var horario)) yield return horario;
    }

    public static int[] Dias(Lembrete lembrete) => lembrete.DiasSemana.Split(',')
        .Select(dia => int.TryParse(dia, out var numero) ? numero : 0)
        .Where(dia => dia is >= 1 and <= 7).Distinct().Order().ToArray();

    public static DateTime? Proximo(Lembrete lembrete, DateTime agoraUtc)
    {
        var horarios = Horarios(lembrete).Order().ToArray();
        var hoje = DateOnly.FromDateTime(HorarioBrasilia.Normalizar(agoraUtc));
        if (lembrete.Recorrencia == RecorrenciaLembrete.Unica)
            return lembrete.DataUnica is DateOnly data && data >= hoje
                ? HorariosFuturos(data, horarios, agoraUtc).FirstOrDefault() : null;

        var dias = Dias(lembrete);
        for (var distancia = 0; distancia <= 7 && dias.Length > 0; distancia++)
        {
            var dia = hoje.AddDays(distancia);
            var diaIso = dia.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)dia.DayOfWeek;
            if (dias.Contains(diaIso) && HorariosFuturos(dia, horarios, agoraUtc).FirstOrDefault() is DateTime proximo)
                return proximo;
        }
        return null;
    }

    private static IEnumerable<DateTime?> HorariosFuturos(DateOnly data, TimeOnly[] horarios, DateTime agoraUtc) =>
        horarios.Select(hora => HorarioBrasilia.ParaUtc(data, hora))
            .Where(hora => hora > agoraUtc).Select(hora => (DateTime?)hora);
}
