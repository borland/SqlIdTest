using System;

namespace SqlIdTest
{
    class Program
    {
        public const int LoopIterations = 100000;
        private static string connectionString = "Server=.;Database=SqlIdTest;User Id=sa;Password=Password01!;TrustServerCertificate=true;";

        static void Main(string[] args)
        {
            Console.WriteLine("SQL Insert Performance Benchmark");
            Console.WriteLine("=================================");

            var randomGuidTest = new RandomGuidPerformance(connectionString);
            randomGuidTest.RunTest();

            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }
    }
}