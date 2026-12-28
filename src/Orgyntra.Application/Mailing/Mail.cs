namespace Orgyntra.Mailing;

public sealed record Mail(string To, string Subject, string Text, string Html);
