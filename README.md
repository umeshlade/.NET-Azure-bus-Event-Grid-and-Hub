# .NET Azure Messaging Sample

This repository contains a practical .NET console app sample that uses:

- Azure Service Bus
- Azure Event Grid
- Azure Event Hub

## Requirements

- .NET 8 SDK
- Azure resources:
  - Service Bus namespace with a queue
  - Event Grid topic
  - Event Hub namespace with an event hub

## Setup

1. Open `appsettings.json` and replace the placeholder values with your connection strings and resource names.
2. Alternatively, set the following environment variables:
   - `SERVICEBUS_CONNECTION_STRING`
   - `SERVICEBUS_QUEUE_NAME`
   - `EVENTGRID_TOPIC_ENDPOINT`
   - `EVENTGRID_TOPIC_KEY`
   - `EVENTHUB_CONNECTION_STRING`
   - `EVENTHUB_NAME`

## Run

```powershell
cd "d:\Umesh\.NET Azure bus Event Grid and Hub"
dotnet restore
dotnet run --project AzureMessagingSamples.csproj
```

## What it does

- Sends a message to Azure Service Bus and receives it back from the queue.
- Publishes a sample event to Azure Event Grid.
- Sends an event to Azure Event Hub.
- Reads events from Azure Event Hub for 15 seconds.
