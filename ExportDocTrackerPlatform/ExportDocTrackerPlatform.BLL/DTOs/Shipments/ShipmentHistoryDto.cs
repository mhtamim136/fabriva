using System.Text.Json;

namespace ExportDocTrackerPlatform.BLL.DTOs.Shipments
{
    public class ShipmentHistoryEventDto
    {
        public string event_type { get; set; } = string.Empty;
        public DateTime timestamp { get; set; }
        public string details { get; set; } = string.Empty;
        public string? actor_name { get; set; }
        public string? actor_role { get; set; }
        public string? tx_id { get; set; }
    }

    public class ShipmentHistoryDto
    {
        public Guid shipment_id { get; set; }
        public string shipment_number { get; set; } = string.Empty;
        public string source { get; set; } = string.Empty;
        public bool ledger_available { get; set; }
        public JsonElement? ledger_history { get; set; }
        public List<ShipmentHistoryEventDto> fallback_events { get; set; } = new();
    }
}
