using System.ComponentModel.DataAnnotations;
using ConsoleAppTemplate.Model;
#if (otel)
using ConsoleAppTemplate.Framework;
#endif
using McMaster.Extensions.CommandLineUtils;
using Microsoft.Extensions.Logging;

namespace ConsoleAppTemplate.Command;

[Command
(
    // TODO You can override the default name for the command by uncommenting the line below
    //Name = "<override with command if needed>",

    // TODO Add a description for your command
    Description = "<add description here>",

    // TODO Specify response file handling. The template sets ParseArgsAsSpaceSeparated; McMaster's default is Disabled. See https://natemcmaster.github.io/CommandLineUtils/v3.0/api/McMaster.Extensions.CommandLineUtils.ResponseFileHandling.html
    ResponseFileHandling = ResponseFileHandling.ParseArgsAsSpaceSeparated

)]
internal class SampleCommand
{


    [FileExists]
    [Required]
    [Argument(0, Description = "Filename and path to the file to process")]
    public required string SourcePath { get; set; }



    [Required]
    [Argument(1, Description = "Filename and path to receive the output")]
    public required string DestinationPath { get; set; }




    [Option
        (
            Description = "Character to separate values",
            ValueName = ";"
        )
    ]
    public char Delimiter { get; set; } = ',';



    [Option
        (
            Description = "Number of lines to process"
        )
    ]
    // Ensures the user does not enter a negative number
    [Range(0, 10_000)]
    public int MaxLines { get; set; } = 1000;



    [Option
        (
            Description = "When specified, sends an email notification to the specified address"
        )
    ]
    [EmailAddress]
    [MaxLength(255)]
    public string? EmailAddress { get; set; }


    internal async Task<int> OnExecuteAsync
    (
        SampleConfiguration configuration,
        IConsole console,
        IReporter reporter,
        ILogger<SampleCommand> logger,
        CancellationToken cancellationToken
    )
    {
        logger.LogDebug("Starting {Command}", GetType().Name);

        // TODO Remove along with SampleConfiguration - demonstrates reading bound configuration
        logger.LogDebug("CommandTimeout is {CommandTimeout}", configuration.CommandTimeout);

        try
        {
            // TODO Validate command line arguments

#if (otel)
            // Sample OpenTelemetry usage: open a span for this unit of work and tag it.
            // The span is exported over OTLP when an endpoint is configured, and to the
            // console only when OpenTelemetry:ConsoleExporter is true (default false). Adapt
            // or remove as you instrument your own code. See Framework/Telemetry.cs.
            using var activity = Telemetry.ActivitySource.StartActivity("ProcessSample");
            activity?.SetTag("sample.max_lines", MaxLines);
#endif

            // TODO Your code here - pass cancellationToken to your async calls so
            // Ctrl+C / host shutdown stops the command gracefully
            console.WriteLine("Hello world!");
            await Task.Yield(); // Simulate doing work
            cancellationToken.ThrowIfCancellationRequested();

#if (otel)
            // Sample metric: record that one item was processed.
            Telemetry.ItemsProcessed.Add(1);
#endif

            // Note You can use the reporter to write to the console
            reporter.Warn("Sample console warning");
        }
        catch (OperationCanceledException e) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(e, "{Command} was canceled", GetType().Name);
            return ExitCode.Canceled;
        }
        catch (Exception e)
        {
            logger.LogCritical(e, "Unhandled error: {Message}", e.Message);
            await console.Error.WriteLineAsync(e.Message);
            return ExitCode.ApplicationError;
        }


        logger.LogInformation("Completed {Command}", GetType().Name);

        return ExitCode.Success;
    }
}
