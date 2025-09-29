using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Data.SqlClient;

namespace SqlIdTest
{
    public enum CharDataType
    {
        Char,
        Varchar,
        NVarchar,
    }
    
    public class StringSequentialGuidPerformance
    {
        private readonly string _connectionString;
        private readonly int _charLength;
        private readonly string _dataType;
        private readonly string _tableName;
        private readonly Random _random = new Random();
        private readonly List<string> _insertedIds = new List<string>();

        public StringSequentialGuidPerformance(string connectionString, CharDataType dataType, int charLength)
        {
            _connectionString = connectionString;
            _charLength = charLength;
            _dataType = dataType switch {
                CharDataType.Char => "char",
                CharDataType.Varchar => "varchar",
                CharDataType.NVarchar => "nvarchar",
                _ => throw new ArgumentOutOfRangeException(nameof(dataType), dataType, null)
            };
            _tableName = $"StringGuid{dataType}{_charLength}Test";
        }

        public void RunTest()
        {
            Console.WriteLine();
            Console.WriteLine($"Starting String Sequential GUID {_dataType}({_charLength}) Performance Test");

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

            Console.WriteLine($"String Sequential GUID {_dataType}({_charLength}) Test completed in: {elapsedTime.TotalSeconds:F2} seconds");
            Console.WriteLine($"Total operations: {operationCount} ({insertCount} inserts, {deleteCount} deletes)");
            Console.WriteLine($"Operations per second: {operationCount / elapsedTime.TotalSeconds:F2}");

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
                    Id {_dataType}({_charLength}) PRIMARY KEY,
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