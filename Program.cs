using System;

namespace SqlIdTest
{
    class Program
    {
        public static readonly TimeSpan TestDuration = TimeSpan.FromMinutes(0.5);
        private static string connectionString = "Server=.;Database=SqlIdPerformance;User Id=sa;Password=Password01!;TrustServerCertificate=true;";

        static void Main(string[] args)
        {
            Console.WriteLine("SQL Insert Performance Benchmark");
            Console.WriteLine("=================================");
            
            new GuidPerformanceTest<Guid>(connectionString, "random guid", SqlDataType.UniqueIdentifier, 0, Guid.NewGuid).RunTest();
            new GuidPerformanceTest<Guid>(connectionString, "sequential guid", SqlDataType.UniqueIdentifier, 0, SequentialGuidValueGenerator.Single).RunTest();
            new GuidPerformanceTest<string>(connectionString, "char(36)", SqlDataType.Char, 36, SequentialGuidValueGenerator.SingleString).RunTest();
            new GuidPerformanceTest<string>(connectionString, "varchar(36)", SqlDataType.Varchar, 36, SequentialGuidValueGenerator.SingleString).RunTest();
            new GuidPerformanceTest<string>(connectionString, "nvarchar(36)", SqlDataType.NVarchar, 36, SequentialGuidValueGenerator.SingleString).RunTest();
            new GuidPerformanceTest<string>(connectionString, "nvarchar(450)", SqlDataType.NVarchar, 450, SequentialGuidValueGenerator.SingleString).RunTest();
            new GuidPerformanceTest<string>(connectionString, "random guid in varchar(36)", SqlDataType.Varchar, 36, () => Guid.NewGuid().ToString()).RunTest();
            
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }
    }
}