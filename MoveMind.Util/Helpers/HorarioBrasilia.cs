namespace MoveMind.Util.Helpers
{
    public static class HorarioBrasilia
    {
        private static readonly TimeZoneInfo TimeZone = ObterTimeZone();

        public static DateTime Agora()
        {
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZone);
        }

        public static DateTime ParaUtc(DateOnly data, TimeOnly horario) =>
            TimeZoneInfo.ConvertTimeToUtc(data.ToDateTime(horario), TimeZone);

        public static DateTime Normalizar(DateTime value)
        {
            return value.Kind switch
            {
                DateTimeKind.Utc => TimeZoneInfo.ConvertTimeFromUtc(value, TimeZone),
                DateTimeKind.Local => TimeZoneInfo.ConvertTime(value, TimeZone),
                _ => DateTime.SpecifyKind(value, DateTimeKind.Unspecified)
            };
        }

        private static TimeZoneInfo ObterTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time");
            }
        }
    }
}
