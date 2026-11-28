using System.Globalization;
using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Options;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;

namespace MoveMind.API.Services;

public sealed class FirebasePushSender(
    IOptions<FirebaseAdminOptions> options, IHostEnvironment environment, ILogger<FirebasePushSender> logger)
    : IEnvioPush, IDisposable
{
    private readonly Lazy<FirebaseApp> _firebase = new(() =>
    {
        var config = options.Value;
        var json = FirebaseGoogleVerifier.CarregarCredencial(config, environment.ContentRootPath);
        return FirebaseApp.Create(new AppOptions
        {
            ProjectId = config.ProjectId,
            Credential = CredentialFactory.FromJson<ServiceAccountCredential>(json).ToGoogleCredential()
        }, "movemind-push");
    });

    public async Task<StatusEnvioPush> EnviarAsync(
        string fid, int usuarioId, NotificacaoPushDTO aviso, CancellationToken cancellationToken)
    {
        try
        {
            await FirebaseMessaging.GetMessaging(_firebase.Value).SendAsync(new Message
            {
                Fid = fid,
                Notification = new Notification { Title = aviso.Titulo, Body = aviso.Mensagem },
                Data = new Dictionary<string, string>
                {
                    ["type"] = aviso.Tipo!,
                    ["usuarioId"] = usuarioId.ToString(CultureInfo.InvariantCulture),
                    ["notificacaoId"] = aviso.Id.ToString(CultureInfo.InvariantCulture)
                },
                Android = new AndroidConfig
                {
                    Priority = Priority.High,
                    TimeToLive = TimeSpan.FromMinutes(5),
                    Notification = new AndroidNotification
                    {
                        ChannelId = "movemind_reminders", Icon = "ic_stat_notification", Sound = "default"
                    }
                }
            }, cancellationToken);
            return StatusEnvioPush.Aceito;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (FirebaseMessagingException ex) when (ex.MessagingErrorCode == MessagingErrorCode.Unregistered)
        {
            return StatusEnvioPush.InstalacaoInvalida;
        }
        catch (Exception ex)
        {
            logger.LogWarning("Falha no push {TipoPush}. Tipo {TipoFalha}, código FCM {CodigoFcm}.",
                aviso.Tipo, ex.GetType().Name, (ex as FirebaseMessagingException)?.MessagingErrorCode);
            return StatusEnvioPush.Falhou;
        }
    }

    public void Dispose()
    {
        if (_firebase.IsValueCreated) _firebase.Value.Delete();
    }
}
