using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Data.SqlClient;

namespace SqlIdTest
{
    public class SequentialGuidPerformance
    {
        private readonly string _connectionString;
        private readonly Random _random = new Random();
        private readonly List<Guid> _insertedIds = new List<Guid>();

        public SequentialGuidPerformance(string connectionString)
        {
            _connectionString = connectionString;
        }

        public void RunTest()
        {
            Console.WriteLine();
            Console.WriteLine("Starting Sequential GUID Performance Test");

            CreateTable();

            var startTimestamp = Stopwatch.GetTimestamp();
            var endTime = startTimestamp + Stopwatch.Frequency * (long)Program.TestDuration.TotalSeconds;
            int operationCount = 0;
            int insertCount = 0;
            int deleteCount = 0;

            while (Stopwatch.GetTimestamp() < endTime)
            {
                if (_random.NextDouble() < 0.66)
                {
                    InsertRow();
                    insertCount++;
                }
                else
                {
                    SelectAndDeleteRandomRow();
                    deleteCount++;
                }
                operationCount++;
            }

            var finalTimestamp = Stopwatch.GetTimestamp();
            var elapsedTime = Stopwatch.GetElapsedTime(startTimestamp, finalTimestamp);

            Console.WriteLine($"Sequential GUID Test completed in: {elapsedTime.TotalSeconds:F2} seconds");
            Console.WriteLine($"Total operations: {operationCount} ({insertCount} inserts, {deleteCount} deletes)");
            Console.WriteLine($"Operations per second: {operationCount / elapsedTime.TotalSeconds:F2}");

            //CleanupTable();
        }

        private void CreateTable()
        {
            using var connection = new SqlConnection(_connectionString);
            connection.Open();

            var createTableSql = @"
                IF OBJECT_ID('SequentialGuidTest', 'U') IS NOT NULL
                    DROP TABLE SequentialGuidTest;

                CREATE TABLE SequentialGuidTest (
                    Id uniqueidentifier PRIMARY KEY,
                    Value nvarchar(max)
                );";

            using var command = new SqlCommand(createTableSql, connection);
            command.ExecuteNonQuery();
        }

        private void InsertRow()
        {
            var id = SequentialGuidValueGenerator.Single();
            var value = $"Test value {DateTime.Now.Ticks}";

            using var connection = new SqlConnection(_connectionString);
            connection.Open();

            var insertSql = "INSERT INTO SequentialGuidTest (Id, Value) VALUES (@Id, @Value)";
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

            var selectSql = "SELECT Value FROM SequentialGuidTest WHERE Id = @Id";
            using var selectCommand = new SqlCommand(selectSql, connection);
            selectCommand.Parameters.AddWithValue("@Id", idToDelete);

            var value = selectCommand.ExecuteScalar();

            if (value != null)
            {
                var deleteSql = "DELETE FROM SequentialGuidTest WHERE Id = @Id";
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

            var dropTableSql = "DROP TABLE IF EXISTS SequentialGuidTest";
            using var command = new SqlCommand(dropTableSql, connection);
            command.ExecuteNonQuery();
        }
    }
}