namespace MoveMind.Util.Enums
{
    public enum TipoHabito
    {
        Agua = 1,
        Sono = 2,
        Alimentacao = 3,
        Medicamento = 4,
        AtividadeFisica = 5
    }

    public enum PeriodicidadeMeta
    {
        Diaria = 1,
        Semanal = 2,
        Mensal = 3,
        Personalizada = 4
    }

    public enum OrigemRegistro
    {
        Manual = 1,
        Sensor = 2,
        IA = 3,
        Integracao = 4
    }

    public enum ModuloDestino
    {
        Agua = 1,
        Sono = 2,
        Alimentacao = 3,
        Medicamento = 4,
        Geral = 5
    }

    public enum RecorrenciaLembrete
    {
        Unica = 1,
        Recorrente = 2
    }

    public enum CanalNotificacao
    {
        Push = 1,
        Email = 2,
        Sistema = 3
    }

    public enum StatusNotificacao
    {
        Agendada = 1,
        Enviada = 2,
        Falhou = 3,
        Lida = 4
    }

    public enum TipoInsight
    {
        Agua = 1,
        Sono = 2,
        Alimentacao = 3,
        Medicamento = 4,
        Meta = 5,
        Geral = 6
    }

    public enum FonteInsight
    {
        Regra = 1,
        IA = 2,
        Sistema = 3
    }

    public enum AcaoAuditoria
    {
        Criar = 1,
        Atualizar = 2,
        Deletar = 3,
        Login = 4,
        Logout = 5,
        Importar = 6,
        Exportar = 7,
        Erro = 8
    }

    public enum StatusImportacaoLote
    {
        Pendente = 1,
        Processando = 2,
        Concluido = 3,
        ConcluidoComErro = 4,
        Falhou = 5
    }

    public enum ClassificacaoRefeicao
    {
        NaoClassificada = 0,
        Saudavel = 1,
        Moderada = 2,
        NaoSaudavel = 3
    }

    public enum FonteClassificacao
    {
        Manual = 1,
        Regra = 2,
        IA = 3
    }
}
