using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Data.SqlClient;

namespace SqlIdTest
{
    public class StringGuidNV450Performance
    {
        private readonly string _connectionString;
        private readonly Random _random = new Random();
        private readonly List<string> _insertedIds = new List<string>();

        public StringGuidNV450Performance(string connectionString)
        {
            _connectionString = connectionString;
        }

        public void RunTest()
        {
            Console.WriteLine("Starting String GUID NVARCHAR(450) Performance Test");

            CreateTable();

            var startTimestamp = Stopwatch.GetTimestamp();

            for (int i = 0; i < Program.LoopIterations; i++)
            {
                if (_random.NextDouble() < 0.66)
                {
                    InsertRow();
                }
                else
                {
                    SelectAndDeleteRandomRow();
                }
            }

            var endTimestamp = Stopwatch.GetTimestamp();
            var elapsedTime = Stopwatch.GetElapsedTime(startTimestamp, endTimestamp);

            Console.WriteLine($"String GUID NVARCHAR(450) Test completed in: {elapsedTime.TotalMilliseconds:F2} ms");

            CleanupTable();
        }

        private void CreateTable()
        {
            using var connection = new SqlConnection(_connectionString);
            connection.Open();

            var createTableSql = @"
                IF OBJECT_ID('StringGuidNV450Test', 'U') IS NOT NULL
                    DROP TABLE StringGuidNV450Test;

                CREATE TABLE StringGuidNV450Test (
                    Id nvarchar(450) PRIMARY KEY,
                    Value nvarchar(max)
                );";

            using var command = new SqlCommand(createTableSql, connection);
            command.ExecuteNonQuery();
        }

        private void InsertRow()
        {
            var id = SequentialGuidValueGenerator.SingleString();
            var value = $"Test value {DateTime.Now.Ticks}";

            using var connection = new SqlConnection(_connectionString);
            connection.Open();

            var insertSql = "INSERT INTO StringGuidNV450Test (Id, Value) VALUES (@Id, @Value)";
            using var command = new SqlCommand(insertSql, connection);
            command.Parameters.AddWithValue("@Id", id);
            command.Parameters.AddWithValue("@Value", value);

            command.ExecuteNonQuery();
            _insertedIds.Add(id);
        }

        private void SelectAndDeleteRandomRow()
        {
            if (_insertedIds.Count == 0) return;

            var randomIndex = _random.Next(_insertedIds.Count);
            var idToDelete = _insertedIds[randomIndex];

            using var connection = new SqlConnection(_connectionString);
            connection.Open();

            var selectSql = "SELECT Value FROM StringGuidNV450Test WHERE Id = @Id";
            using var selectCommand = new SqlCommand(selectSql, connection);
            selectCommand.Parameters.AddWithValue("@Id", idToDelete);

            var value = selectCommand.ExecuteScalar();

            if (value != null)
            {
                var deleteSql = "DELETE FROM StringGuidNV450Test WHERE Id = @Id";
                using var deleteCommand = new SqlCommand(deleteSql, connection);
                deleteCommand.Parameters.AddWithValue("@Id", idToDelete);

                deleteCommand.ExecuteNonQuery();
                _insertedIds.RemoveAt(randomIndex);
            }
        }

        private void CleanupTable()
        {
            using var connection = new SqlConnection(_connectionString);
            connection.Open();

            var dropTableSql = "DROP TABLE IF EXISTS StringGuidNV450Test";
            using var command = new SqlCommand(dropTableSql, connection);
            command.ExecuteNonQuery();
        }
    }
}