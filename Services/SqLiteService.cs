using System.Data;
using Microsoft.Data.Sqlite;
using AiExplanationApp.Models;
using Microsoft.Extensions.Configuration;

namespace AiExplanationApp.Services;

public class SqLiteService
{
    private readonly string _connectionString;

    public SqLiteService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") ?? "Data Source=app.db";
    }

    public void InitializeDatabase()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        
        var sql = @"
            CREATE TABLE IF NOT EXISTS code_explanations (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                language TEXT NOT NULL,
                code TEXT NOT NULL,
                ai_response TEXT NOT NULL,
                created_at DATETIME DEFAULT CURRENT_TIMESTAMP
            );
        ";
        using var command = new SqliteCommand(sql, connection);
        command.ExecuteNonQuery();
    }

    public async Task<int> SaveExplanationAsync(CodeExplanation explanation)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var sql = @"
            INSERT INTO code_explanations (language, code, ai_response, created_at)
            VALUES (@language, @code, @ai_response, @created_at);
            SELECT last_insert_rowid();
        ";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@language", explanation.Language);
        command.Parameters.AddWithValue("@code", explanation.Code);
        command.Parameters.AddWithValue("@ai_response", explanation.AiResponse);
        command.Parameters.AddWithValue("@created_at", DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));

        var id = await command.ExecuteScalarAsync();
        return Convert.ToInt32(id);
    }

    public async Task<CodeExplanation?> GetExplanationByIdAsync(int id)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var sql = "SELECT id, language, code, ai_response, created_at FROM code_explanations WHERE id = @id";
        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@id", id);

        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new CodeExplanation
            {
                Id = reader.GetInt32(0),
                Language = reader.GetString(1),
                Code = reader.GetString(2),
                AiResponse = reader.GetString(3),
                CreatedAt = reader.GetDateTime(4)
            };
        }
        return null;
    }

    public async Task<List<CodeExplanation>> GetHistoryAsync()
    {
        var result = new List<CodeExplanation>();
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var sql = "SELECT id, language, code, ai_response, created_at FROM code_explanations ORDER BY created_at DESC";
        using var command = new SqliteCommand(sql, connection);

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(new CodeExplanation
            {
                Id = reader.GetInt32(0),
                Language = reader.GetString(1),
                Code = reader.GetString(2),
                AiResponse = reader.GetString(3),
                CreatedAt = reader.GetDateTime(4)
            });
        }
        return result;
    }
}
