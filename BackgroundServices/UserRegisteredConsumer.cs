namespace NotificationService.BackgroundServices;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;
using NotificationService.Models;
using NotificationService.Services;

public class UserRegisteredConsumer : BackgroundService
{
    private readonly ILogger<UserRegisteredConsumer> _logger;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;
    private IConnection? _connection;
    private IModel? _channel;

    public UserRegisteredConsumer(ILogger<UserRegisteredConsumer> logger, IEmailService emailService,IConfiguration configuration){
        _logger = logger; _emailService = emailService; _configuration = configuration; InitializeRabbitMQ();
    }

    private void InitializeRabbitMQ()
    {
        try
        {
            var rabbitConfig = _configuration.GetSection("RabbitMQ");
            var factory = new ConnectionFactory
            {
                HostName = rabbitConfig["HostName"] ?? "localhost",
                UserName = rabbitConfig["UserName"] ?? "admin",
                Password = rabbitConfig["Password"] ?? "admin",
                Port = int.Parse(rabbitConfig["Port"] ?? "5672"),
                DispatchConsumersAsync = true
            };
            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();
            _channel.QueueDeclare(
                queue: "user_registered",
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null
            );
            // Configuration du prefetch count pour ne traiter qu'un message à la fois
            _channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

            _logger.LogInformation("🐰 Connexion RabbitMQ établie avec succès");
        }
        catch (Exception ex)
        {
            _logger.LogError($"❌ Erreur lors de la connexion à RabbitMQ: {ex.Message}");
            throw;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_channel == null)
        {
            _logger.LogError("❌ Channel RabbitMQ non initialisé");
            return;
        }
        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            try{
                _logger.LogInformation($"📨 Message reçu de la queue 'user_registered'");
                _logger.LogDebug($"Contenu: {message}");
                var userEvent = JsonSerializer.Deserialize<UserRegisteredEvent>(message);
                if (userEvent != null) {
                    _logger.LogInformation($"👤 Traitement de l'inscription: {userEvent.FirstName} {userEvent.LastName} ({userEvent.Email})");
                    // Envoyer l'email de bienvenue via MailHog
                    await _emailService.SendWelcomeEmailAsync(userEvent.Email, userEvent.FirstName, userEvent.LastName);
                    _logger.LogInformation($"✅ Notification envoyée avec succès pour l'utilisateur ID {userEvent.UserId}");
                    // Acknowledge le message (confirme le traitement réussi)
                    _channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
                }
                else{
                    _logger.LogWarning("⚠️ Message reçu mais désérialisation a échoué");
                    _channel.BasicNack(deliveryTag: ea.DeliveryTag, multiple: false, requeue: false);
                }
            }catch (Exception ex){
                _logger.LogError($"❌ Erreur lors du traitement du message: {ex.Message}");
                _channel.BasicNack(deliveryTag: ea.DeliveryTag, multiple: false, requeue: true);// Reject le message et le remet en queue pour réessayer
            }
        };
        _channel.BasicConsume(queue: "user_registered", autoAck: false, consumer: consumer);

        _logger.LogInformation("Service en écoute sur la queue 'user_registered'...");
        _logger.LogInformation("Emails seront envoyés via MailHog (localhost:1025)");

        // Garde le service en vie
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
        }
    }

    public override void Dispose()
    {
        _logger.LogInformation("🛑 Arrêt du consumer RabbitMQ");
        _channel?.Close();
        _connection?.Close();
        base.Dispose();
    }
}