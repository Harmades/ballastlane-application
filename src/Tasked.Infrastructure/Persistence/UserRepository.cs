using Npgsql;
using Tasked.Application.Abstractions;
using Tasked.Domain.Users;

namespace Tasked.Infrastructure.Persistence;

/// <summary>Users in PostgreSQL with hand-written SQL (TR-11).</summary>
public sealed class UserRepository(NpgsqlDataSource dataSource) : IUserRepository
{
    private const string Columns = "id, email, display_name, password_hash, created_at";

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        SingleAsync($"SELECT {Columns} FROM users WHERE id = @value", id, cancellationToken);

    public Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        SingleAsync($"SELECT {Columns} FROM users WHERE normalized_email = @value", normalizedEmail, cancellationToken);

    public async Task<bool> AddAsync(User user, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);

        await using var command = dataSource.CreateCommand("""
            INSERT INTO users (id, email, normalized_email, display_name, password_hash, created_at)
            VALUES (@id, @email, @normalized_email, @display_name, @password_hash, @created_at)
            """);
        command.Parameters.AddWithValue("id", user.Id);
        command.Parameters.AddWithValue("email", user.Email.Value);
        command.Parameters.AddWithValue("normalized_email", user.Email.Normalized);
        command.Parameters.AddWithValue("display_name", user.DisplayName);
        command.Parameters.AddWithValue("password_hash", user.PasswordHash);
        command.Parameters.AddWithValue("created_at", user.CreatedAt.ToUniversalTime());
        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
            return true;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return false;
        }
    }

    public async Task UpdatePasswordHashAsync(User user, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);

        await using var command = dataSource.CreateCommand("UPDATE users SET password_hash = @password_hash WHERE id = @id");
        command.Parameters.AddWithValue("id", user.Id);
        command.Parameters.AddWithValue("password_hash", user.PasswordHash);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<User?> SingleAsync<T>(string sql, T value, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("value", value!);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return User.Rehydrate(
            id: reader.GetGuid(0),
            email: Email.Rehydrate(reader.GetString(1)),
            displayName: reader.GetString(2),
            passwordHash: reader.GetString(3),
            createdAt: reader.GetFieldValue<DateTimeOffset>(4));
    }
}
