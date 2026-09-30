namespace OrdinacijaAPI.Models
{
    public class AuditLogEntry
    {
        public int Id { get; set; }
        public DateTime LogTime { get; set; }
        public int? UserId { get; set; }
        public string? Username { get; set; }
        public string? UserRole { get; set; }
        public string Action { get; set; } = string.Empty;
        public string Entity { get; set; } = string.Empty;
        public string? EntityId { get; set; }
        public string? HttpMethod { get; set; }
        public string? Endpoint { get; set; }
        public int? StatusCode { get; set; }
        public string? IpAddress { get; set; }
        public string? Details { get; set; }
        public bool CanRestore { get; set; }
    }

    public class AuditLogQuery
    {
        public string? Entity { get; set; }
        public string? Action { get; set; }
        public string? Username { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 25;
    }

    public class AuditLogPage
    {
        public List<AuditLogEntry> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }
}