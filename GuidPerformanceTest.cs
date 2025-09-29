using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace SqlIdTest
{
    public enum SqlDataType
    {
        UniqueIdentifier,
        Char,
        Varchar,
        NVarchar,
    }
    
    public class GuidPerformanceTest<TId>
    {
        private readonly string _connectionString;
        private readonly string _scenarioName;
        private readonly string _tableName;
        private readonly string _columnType;
        private readonly Func<TId> _createNewId;
        
        private readonly Random _random = new();
        private readonly List<TId> _insertedIds = new();

        public GuidPerformanceTest(string connectionString, string scenarioName, SqlDataType dataType, int charLength, Func<TId> createNewId)
        {
            _connectionString = connectionString;
            _scenarioName = scenarioName;
            
            _columnType = (dataType, charLength) switch {
                (SqlDataType.UniqueIdentifier, _) => "uniqueidentifier",
                (SqlDataType.Char, var n) => $"char({n})",
                (SqlDataType.Varchar, var n) => $"varchar({n})",
                (SqlDataType.NVarchar, var n) =>  $"nvarchar({n})",
                _ => throw new ArgumentOutOfRangeException(nameof(dataType), dataType, null)
            };
            _createNewId = createNewId;
            
            _tableName = Regex.Replace(scenarioName, "[^a-zA-Z0-9]", "");
        }

        public void RunTest()
        {
            Console.WriteLine();
            Console.WriteLine($"Starting {_scenarioName} Test");

            CreateTable();

            var endTime = Program.TestDuration;
            int operationCount = 0;
            int insertCount = 0;
            int deleteCount = 0;
            
            void LogCheckpoint(TimeSpan at)
            {
                Console.WriteLine($"At {at}: {operationCount} operations ({insertCount} inserts, {deleteCount} deletes). Operations per second: {operationCount / at.TotalSeconds:F2}");
            }
            
            List<TimeSpan> logCheckpoints = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(60), TimeSpan.FromMinutes(3), TimeSpan.FromMinutes(5)];

            var startTimestamp = Stopwatch.GetTimestamp();
            var elapsed = Stopwatch.GetElapsedTime(startTimestamp, Stopwatch.GetTimestamp());
            while (elapsed <= endTime)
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

                elapsed = Stopwatch.GetElapsedTime(startTimestamp, Stopwatch.GetTimestamp());

                if (logCheckpoints.Count >= 0 && elapsed > logCheckpoints[0])
                {
                    var checkpoint = logCheckpoints[0];
                    logCheckpoints.RemoveAt(0);
                    LogCheckpoint(checkpoint);
                }
            }
            
            Console.WriteLine($"Completed {_scenarioName} Test");
            
            //CleanupTable();
        }

        private void CreateTable()
        {
            using var connection = new SqlConnection(_connectionString);
            connection.Open();

            var createTableSql = $@"
                IF OBJECT_ID('{_tableName}', 'U') IS NOT NULL
                    DROP TABLE {_tableName};

                CREATE TABLE {_tableName} (
                    Id {_columnType} PRIMARY KEY,
                    Value nvarchar(max)
                );";

            using var command = new SqlCommand(createTableSql, connection);
            command.ExecuteNonQuery();
        }

        private void InsertRow()
        {
            var id = _createNewId();
            var value = $"Test value {DateTime.Now.Ticks}";

            using var connection = new SqlConnection(_connectionString);
            connection.Open();

            var insertSql = $"INSERT INTO {_tableName} (Id, Value) VALUES (@Id, @Value)";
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

            var selectSql = $"SELECT Value FROM {_tableName} WHERE Id = @Id";
            using var selectCommand = new SqlCommand(selectSql, connection);
            selectCommand.Parameters.AddWithValue("@Id", idToDelete);

            var value = selectCommand.ExecuteScalar();

            if (value != null)
            {
                var deleteSql = $"DELETE FROM {_tableName} WHERE Id = @Id";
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

            var dropTableSql = $"DROP TABLE IF EXISTS {_tableName}";
            using var command = new SqlCommand(dropTableSql, connection);
            command.ExecuteNonQuery();
        }
    }
}