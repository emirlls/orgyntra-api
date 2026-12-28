namespace Orgyntra.DomainServices.Accounts;

/// <param name="Email">Also the user name: people sign in with it.</param>
public sealed record NewAccount(string Email, string Password, string Name, string Surname);
