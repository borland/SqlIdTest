using System;

namespace SqlIdTest
{
    class Program
    {
        public static readonly TimeSpan TestDuration = TimeSpan.FromSeconds(10);
        private static string connectionString = "Server=.;Database=SqlIdPerformance;User Id=sa;Password=Password01!;TrustServerCertificate=true;";

        static void Main(string[] args)
        {
            Console.WriteLine("SQL Insert Performance Benchmark");
            Console.WriteLine("=================================");
            
            new RandomGuidPerformance(connectionString).RunTest();
            new SequentialGuidPerformance(connectionString).RunTest();
            new StringSequentialGuidPerformance(connectionString, CharDataType.Char, 36).RunTest();
            new StringSequentialGuidPerformance(connectionString, CharDataType.Varchar, 36).RunTest();
            new StringSequentialGuidPerformance(connectionString, CharDataType.NVarchar, 36).RunTest();
            new StringSequentialGuidPerformance(connectionString, CharDataType.NVarchar, 450).RunTest();

            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }
    }
}