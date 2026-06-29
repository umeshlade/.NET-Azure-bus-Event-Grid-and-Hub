using System.Text;
using Azure;
using Azure.Messaging.EventGrid;
using Azure.Messaging.EventGrid.Models;
using Azure.Messaging.EventHubs;
using Azure.Messaging.EventHubs.Consumer;
using Azure.Messaging.EventHubs.Producer;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;

var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
    .AddEnvironmentVariables()
    .Build();

var settings = new AppSettings(configuration);

Console.WriteLine("=== Azure Messaging Samples ===\n");

await ServiceBusSample.SendAndReceiveAsync(settings.ServiceBusConnectionString, settings.ServiceBusQueueName);
await EventGridSample.PublishEventAsync(settings.EventGridTopicEndpoint, settings.EventGridTopicKey);
await EventHubSample.SendEventAsync(settings.EventHubConnectionString, settings.EventHubName);
await EventHubSample.ReceiveEventsAsync(settings.EventHubConnectionString, settings.EventHubName);

Console.WriteLine("\nSample run complete. Replace the sample values in appsettings.json or environment variables and run again.");

internal sealed class AppSettings
{
    public string ServiceBusConnectionString { get; }
    public string ServiceBusQueueName { get; }
    public string EventGridTopicEndpoint { get; }
    public string EventGridTopicKey { get; }
    public string EventHubConnectionString { get; }
    public string EventHubName { get; }

    public AppSettings(IConfiguration configuration)
    {
        ServiceBusConnectionString = GetSetting(configuration, "SERVICEBUS_CONNECTION_STRING", "ServiceBusConnectionString");
        ServiceBusQueueName = GetSetting(configuration, "SERVICEBUS_QUEUE_NAME", "ServiceBusQueueName");
        EventGridTopicEndpoint = GetSetting(configuration, "EVENTGRID_TOPIC_ENDPOINT", "EventGridTopicEndpoint");
        EventGridTopicKey = GetSetting(configuration, "EVENTGRID_TOPIC_KEY", "EventGridTopicKey");
        EventHubConnectionString = GetSetting(configuration, "EVENTHUB_CONNECTION_STRING", "EventHubConnectionString");
        EventHubName = GetSetting(configuration, "EVENTHUB_NAME", "EventHubName");
    }

    private static string GetSetting(IConfiguration config, string envName, string jsonName)
    {
        var value = config[envName] ?? config[jsonName];
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"Missing configuration for '{envName}' or '{jsonName}'.");
        }

        return value;
    }
}

internal static class ServiceBusSample
{
    public static async Task SendAndReceiveAsync(string connectionString, string queueName)
    {
        Console.WriteLine("--- Service Bus sample ---");

        await using var client = new ServiceBusClient(connectionString);
        var sender = client.CreateSender(queueName);
        var message = new ServiceBusMessage("Hello from .NET Service Bus!");

        Console.WriteLine($"Sending message to queue '{queueName}'...");
        await sender.SendMessageAsync(message);
        Console.WriteLine("Message sent.");

        var receiver = client.CreateReceiver(queueName, new ServiceBusReceiverOptions
        {
            ReceiveMode = ServiceBusReceiveMode.PeekLock
        });

        var receivedMessage = await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(10));
        if (receivedMessage is null)
        {
            Console.WriteLine("No message received from Service Bus queue.");
            return;
        }

        Console.WriteLine($"Received message: {receivedMessage.Body}");
        await receiver.CompleteMessageAsync(receivedMessage);
    }
}

internal static class EventGridSample
{
    public static async Task PublishEventAsync(string topicEndpoint, string topicKey)
    {
        Console.WriteLine("\n--- Event Grid sample ---");

        var endpointUri = new Uri(topicEndpoint);
        var credential = new AzureKeyCredential(topicKey);
        var publisher = new EventGridPublisherClient(endpointUri, credential);

        var eventGridEvent = new EventGridEvent(
            subject: "SampleSubject",
            eventType: "Contoso.Items.Created",
            dataVersion: "1.0",
            data: new { Message = "Hello from .NET Event Grid", CreatedAt = DateTime.UtcNow })
        {
            Id = Guid.NewGuid().ToString()
        };

        Console.WriteLine("Publishing an Event Grid event...");
        await publisher.SendEventAsync(eventGridEvent);
        Console.WriteLine("Event Grid event published.");
    }
}

internal static class EventHubSample
{
    public static async Task SendEventAsync(string connectionString, string eventHubName)
    {
        Console.WriteLine("\n--- Event Hub producer sample ---");

        await using var producerClient = new EventHubProducerClient(connectionString, eventHubName);
        using var batch = await producerClient.CreateBatchAsync();

        var payload = new EventData(Encoding.UTF8.GetBytes("Hello from .NET Event Hub!"));
        if (!batch.TryAdd(payload))
        {
            throw new InvalidOperationException("The event is too large for the batch.");
        }

        Console.WriteLine($"Sending an event to Event Hub '{eventHubName}'...");
        await producerClient.SendAsync(batch);
        Console.WriteLine("Event Hub event sent.");
    }

    public static async Task ReceiveEventsAsync(string connectionString, string eventHubName)
    {
        Console.WriteLine("\n--- Event Hub consumer sample ---");

        await using var consumerClient = new EventHubConsumerClient(
            EventHubConsumerClient.DefaultConsumerGroupName,
            connectionString,
            eventHubName);

        using var cancellationSource = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        Console.WriteLine("Reading events from Event Hub for 15 seconds...");

        await foreach (PartitionEvent partitionEvent in consumerClient.ReadEventsAsync(cancellationSource.Token))
        {
            var body = partitionEvent.Data?.EventBody.ToString();
            Console.WriteLine($"Partition {partitionEvent.Partition.PartitionId} received event: {body}");
        }

        Console.WriteLine("Event Hub read complete.");
    }
}
