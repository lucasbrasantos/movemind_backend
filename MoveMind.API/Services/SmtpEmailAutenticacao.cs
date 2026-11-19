using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;

namespace MoveMind.API.Services;

public class SmtpEmailAutenticacao(IOptions<SmtpOptions> options) : IEmailAutenticacao
{
    public async Task EnviarCodigoAsync(string email, string nome, string codigo, bool recuperacao, CancellationToken cancellationToken = default)
    {
        var config = options.Value;
        if (string.IsNullOrWhiteSpace(config.Username) || string.IsNullOrWhiteSpace(config.Password) ||
            !string.Equals(config.FromAddress, config.Username, StringComparison.OrdinalIgnoreCase) ||
            config.Host != "smtp.gmail.com" || config.Port != 587)
            throw new InvalidOperationException("Configuração SMTP de autenticação indisponível.");
        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        prazo.CancelAfter(TimeSpan.FromSeconds(20));
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(config.FromName, config.FromAddress));
        message.To.Add(MailboxAddress.Parse(email));
        message.Subject = recuperacao ? "MoveMind — redefinir senha" : "MoveMind — confirme seu e-mail";
        message.Body = new TextPart("plain") { Text = $"Olá, {nome}!\n\nSeu código MoveMind é: {codigo}\n\nEle é válido por 5 minutos. Não compartilhe este código.\nSe você não solicitou, ignore esta mensagem.\n\nEquipe MoveMind" };
        using var client = new SmtpClient { Timeout = 20000 };
        await client.ConnectAsync(config.Host, config.Port, SecureSocketOptions.StartTls, prazo.Token);
        await client.AuthenticateAsync(config.Username, config.Password, prazo.Token);
        await client.SendAsync(message, prazo.Token);
        await client.DisconnectAsync(true, prazo.Token);
    }
}
