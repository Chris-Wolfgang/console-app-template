namespace ConsoleAppTemplate;

internal static class ExitCode
{
    internal const int Success = 0;

    /// <summary>
    /// The command line could not be used: an unrecognised command or argument, or a failed
    /// validation attribute such as [Required] or [Range]. 1 is also the value CommandLineUtils
    /// returns for a validation failure, so both kinds of usage error share it.
    /// </summary>
    internal const int UsageError = 1;

    internal const int UnhandledException = 10;
    internal const int ApplicationError = 11;
    internal const int Canceled = 12;
}
