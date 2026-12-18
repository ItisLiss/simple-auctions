#:sdk Microsoft.NET.Sdk.Web
#:property PublishAot=false
// Skriver ut lösenordshashar för seed.sql, i samma format som API:et skapar vid registrering.
// Kör från rotmappen: dotnet run Database/hash-password.cs -- "lösenord1" "lösenord2"
using Microsoft.AspNetCore.Identity;

if (args.Length == 0)
{
    Console.WriteLine("Ange ett eller flera lösenord, t.ex.: dotnet run Database/hash-password.cs -- \"DemoPassword123!\"");
    return;
}

var hasher = new PasswordHasher<object>();
foreach (var password in args)
    Console.WriteLine($"{password}  ->  {hasher.HashPassword(null!, password)}");
