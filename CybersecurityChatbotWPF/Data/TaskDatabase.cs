using System.IO;
using CybersecurityChatbotWPF.Models;
using Microsoft.Data.Sqlite;

namespace CybersecurityChatbotWPF.Data
{
    /// <summary>
    /// SQLite data layer for the Task Assistant (Task 1 — Part 3).
    ///
    /// Uses Microsoft.Data.Sqlite (no server installation required).
    /// The database file is created next to the executable on first run.
    ///
    /// Schema
    /// ──────
    /// CREATE TABLE Tasks (
    ///     Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    ///     Title       TEXT    NOT NULL,
    ///     Description TEXT    NOT NULL,
    ///     ReminderAt  TEXT,          -- ISO-8601, NULL when not set
    ///     IsCompleted INTEGER NOT NULL DEFAULT 0,
    ///     CreatedAt   TEXT    NOT NULL
    /// )
    /// </summary>
    public class TaskDatabase
    {
        private readonly string _connectionString;

        public TaskDatabase()
        {
            // Place the .db file next to the running executable
            string dbPath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "cybertasks.db");

            _connectionString = $"Data Source={dbPath}";
            InitialiseSchema();
        }

        // ── Schema bootstrap ─────────────────────────────────────────────────────

        private void InitialiseSchema()
        {
            using var conn = OpenConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                """
                CREATE TABLE IF NOT EXISTS Tasks (
                    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                    Title       TEXT    NOT NULL,
                    Description TEXT    NOT NULL,
                    ReminderAt  TEXT,
                    IsCompleted INTEGER NOT NULL DEFAULT 0,
                    CreatedAt   TEXT    NOT NULL
                );
                """;
            cmd.ExecuteNonQuery();
        }

        // ── CRUD ─────────────────────────────────────────────────────────────────

        /// <summary>Inserts a new task and returns the auto-assigned ID.</summary>
        public int AddTask(CyberTask task)
        {
            using var conn = OpenConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                """
                INSERT INTO Tasks (Title, Description, ReminderAt, IsCompleted, CreatedAt)
                VALUES ($title, $desc, $reminder, 0, $created);
                SELECT last_insert_rowid();
                """;
            cmd.Parameters.AddWithValue("$title",   task.Title);
            cmd.Parameters.AddWithValue("$desc",    task.Description);
            cmd.Parameters.AddWithValue("$reminder",
                task.ReminderAt.HasValue
                    ? (object)task.ReminderAt.Value.ToString("o")
                    : DBNull.Value);
            cmd.Parameters.AddWithValue("$created", task.CreatedAt.ToString("o"));

            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        /// <summary>Returns all tasks ordered by creation date descending.</summary>
        public List<CyberTask> GetAllTasks()
        {
            var result = new List<CyberTask>();
            using var conn = OpenConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                "SELECT Id, Title, Description, ReminderAt, IsCompleted, CreatedAt " +
                "FROM Tasks ORDER BY CreatedAt DESC;";

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new CyberTask
                {
                    Id          = reader.GetInt32(0),
                    Title       = reader.GetString(1),
                    Description = reader.GetString(2),
                    ReminderAt  = reader.IsDBNull(3)
                                    ? null
                                    : DateTime.Parse(reader.GetString(3)),
                    IsCompleted = reader.GetInt32(4) == 1,
                    CreatedAt   = DateTime.Parse(reader.GetString(5))
                });
            }
            return result;
        }

        /// <summary>Marks a task as completed in the database.</summary>
        public void MarkCompleted(int id)
        {
            using var conn = OpenConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = "UPDATE Tasks SET IsCompleted = 1 WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            cmd.ExecuteNonQuery();
        }

        /// <summary>Permanently deletes a task from the database.</summary>
        public void DeleteTask(int id)
        {
            using var conn = OpenConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM Tasks WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            cmd.ExecuteNonQuery();
        }

        // ── Helper ───────────────────────────────────────────────────────────────

        private SqliteConnection OpenConnection()
        {
            var conn = new SqliteConnection(_connectionString);
            conn.Open();
            return conn;
        }
    }
}
