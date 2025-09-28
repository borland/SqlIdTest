I want you to write a C# console app using .NET 8 to benchmark the SQL insert performance for different kinds of primary key columns

  I'm using Microsoft SQL server with standard Microsoft.Data.SqlClient. 
  Don't use Entity framework or any other third party libraries, just stick to the basics of SqlConnection, SqlDataReader, etc

  Assume I will provide the DB connection string, just use a placeholder when setting up the code.
  These tests use a class `SequentialGuidValueGenerator` with static methods `Single()` and `SingleString()`. I will provide the implementation for it later, just generate stubs to start with

  I want the console app to be structured as follows:

  - A "Program.cs" with a main method in it
  - A series of performance test files:
    - "RandomGuidPerformance.cs", which will use Guid.NewGuid() to create identifiers and store them in a uniqueidentifier column
    - "SequentialGuidPerformance.cs", which will use SequentialGuidValueGenerator.Single() to create identifiers and store them in a uniqueidentifier column
    - "StringGuidNV450Performance.cs", which will use SequentialGuidValueGenerator.SingleString() to create identifiers and store them in an nvarchar(450) column
    - "StringGuidC36Performance.cs", which will use SequentialGuidValueGenerator.SingleString() to create identifiers and store them in a char(36) column

  Each performance test file will have this structure
  - First, create an appropriately named database table matching the test file, with columns
          - Id (per the above instructions)
          - Value (nvarchar(max))
  - Second, loop 100,000 times an on each iteration
      - Make a random choice:
          - 66% of the time, insert a new row
          - 33% of the time, select and delete a random existing row
  - Measure the total time using StopWatch.GetTimeStamp and write it to the console

  Program.cs will call one of the performance test files; just start with RandomGuidPerformance. I will update it as I go