using Dapper;
using Microsoft.Data.SqlClient;
using NotificationService.Models;

namespace NotificationService.Data;

/// <summary>
/// Minimal data access for the existing sent_notifications table. Deliberately
/// not a generic repository/unit-of-work - it's one class with the two
/// inserts this service actually needs.
/// </summary>
public class SentNotificationsStore(IConfiguration configuration)
{
    private readonly string _connectionString =
        configuration.GetConnectionString("Default")
        ?? throw new InvalidOperationException("Missing 'ConnectionStrings:Default' configuration value.");

    private const string InsertSql = """
        INSERT INTO sent_notifications (channel, notification_id, user_id, is_sent, timestamp)
        VALUES (@Channel, @NotificationId, @UserId, @IsSent, @Timestamp)
        """;

    public async Task InsertAsync(SentNotification record, CancellationToken ct)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.ExecuteAsync(new CommandDefinition(InsertSql, record, cancellationToken: ct));
    }

    public async Task InsertManyAsync(IEnumerable<SentNotification> records, CancellationToken ct)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.ExecuteAsync(new CommandDefinition(InsertSql, records, cancellationToken: ct));
    }
}
