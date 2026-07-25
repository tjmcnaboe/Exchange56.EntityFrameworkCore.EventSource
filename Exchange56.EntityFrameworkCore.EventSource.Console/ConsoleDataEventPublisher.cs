using Exchange56.EntityFrameworkCore.EventSource.Interfaces;
using System.Text.Json;

namespace Exchange56.EntityFrameworkCore.EventSource.Console
{
    /// <summary>
    /// A console-based implementation of IDataEventPublisher for debugging purposes.
    /// Writes all data events to the console output with formatted timestamps and details.
    /// </summary>
    public class ConsoleDataEventPublisher : IDataEventPublisher
    {
        public bool PublishObjectUpdates { get; set; } = true;
        public bool PublishObjectCreated { get; set; } = true;
        public bool PublishObjectDeleted { get; set; } = true;

        public Task OnDataItemCreated(object data, string correlationId)
        {
            if (PublishObjectCreated)
            {
                WriteEvent("CREATED", data, correlationId);
            }
            return Task.CompletedTask;
        }

        public Task OnDataItemDeleted(object data, string correlationId)
        {
            if (PublishObjectDeleted)
            {
                WriteEvent("DELETED", data, correlationId);
            }
            return Task.CompletedTask;
        }

        public Task OnDataItemUpdated(object data, string correlationId)
        {
            if (PublishObjectUpdates)
            {
                WriteEvent("UPDATED", data, correlationId);
            }
            return Task.CompletedTask;
        }

        public Task OnTransactionCompleted()
        {
            WriteLine("[TRANSACTION COMPLETED]");
            return Task.CompletedTask;
        }

        public Task OnTransactionFailed()
        {
            WriteLine("[TRANSACTION FAILED]");
            return Task.CompletedTask;
        }

        private void WriteEvent(string eventType, object data, string correlationId)
        {
            try
            {
                var dataType = (data as IDataEventEntity)?.GetDataType() ?? data.GetType().Name;
                var serializedData = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });

                WriteLine($"""
                ╔════════════════════════════════════════════════════════════╗
                ║ Event Type: {eventType,-45}║
                ║ Data Type: {dataType,-47}║
                ║ Correlation ID: {correlationId,-38}║
                ║ Timestamp: {System.DateTime.UtcNow:O,-42}║
                ╠════════════════════════════════════════════════════════════╣
                ║ Data:                                                      ║
                {FormatDataOutput(serializedData)}
                ╚════════════════════════════════════════════════════════════╝
                """);
            }
            catch (Exception ex)
            {
                WriteLine($"[ERROR] Failed to serialize event: {ex.Message}");
                WriteLine($"Event Type: {eventType}, Correlation ID: {correlationId}");
                WriteLine($"Data Object Type: {data?.GetType().Name ?? "null"}");
            }
        }

        private string FormatDataOutput(string serializedData)
        {
            var lines = serializedData.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
            var formattedLines = lines.Select(line => $"║ {line,-59}║");
            return string.Join(Environment.NewLine, formattedLines);
        }

        private void WriteLine(string message)
        {
            System.Console.WriteLine(message);
        }
    }
}
