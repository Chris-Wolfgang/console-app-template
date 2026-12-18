// NOTE: This class depends on Wolfgang.Etl.Abstractions
// TODO Please run the following in your project folder:
//   dotnet add package Wolfgang.Etl.Abstractions --version 0.29.0
#if (resilience)
//   dotnet add package Polly.Core --version 8.9.1
//
// NOTE: This command was generated with --resilience: the extract/transform/load pass runs
// through a Polly pipeline (retry, circuit breaker, timeout). Its settings come from a
// "Resilience" configuration section bound to ResilienceOptions (generated next to the first
// resilient command in this folder; later ones are generated with --skip-resilience-options and
// share it) - see the TODOs in ResilienceOptions.cs for the Program.cs and AppSettings.json lines.
#endif
//
// NOTE: If your application was created from the Wolfgang Console App template this
// command is registered automatically at startup (AutoRegisterCommandsConvention).
// In an app without that convention, add [Subcommand(typeof(EtlSubCommandTemplate))] to Program.

using System.ComponentModel.DataAnnotations;
using McMaster.Extensions.CommandLineUtils;
using Microsoft.Extensions.Logging;
#if (resilience)
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
#endif
using Wolfgang.Etl.Abstractions;

namespace {DefaultNamespace}.Command;

[Command
(
#if (HasAlternativeName)
    Name = "{alternative-name}",
#else
    // TODO You can override the default name for the command by uncommenting the line below
    // Name = "my-command",
#endif

    // TODO Add a description for your command
    Description = "{command-description}",

    // TODO Specify response file handling. The template sets ParseArgsAsSpaceSeparated; McMaster's default is Disabled. See https://natemcmaster.github.io/CommandLineUtils/v3.0/api/McMaster.Extensions.CommandLineUtils.ResponseFileHandling.html
    ResponseFileHandling = ResponseFileHandling.ParseArgsAsSpaceSeparated

)]
internal class EtlSubCommandTemplate
{


    /// <summary>
    /// The maximum number of items to process. If not specified, all items will be processed.
    /// </summary>
    [Option(Description = "The maximum number of items to process. If not specified, all items will be processed")]
    [Range(0, int.MaxValue, ErrorMessage = "Maximum item count cannot be less than 0.")]
    public int? MaxItemCount { get; set; }



    /// <summary>
    /// The number of items to skip before starting to process. This is useful for pagination or skipping initial items.
    /// If not specified, no items will be skipped.
    /// </summary>
    [Option(Description = "The number of items to skip before starting to process. If not specified, no items will be skipped")]
    [Range(0, int.MaxValue, ErrorMessage = "Skip item count cannot be less than 0.")]
    public int? SkipItemCount { get; set; }


    // TODO Add additional command options here



    /// <summary>
    /// This method is called when the command is executed.
    /// </summary>
    /// <returns>
    /// A value of 0 indicates success. A value greater than 0 indicates failure
    /// </returns>
    internal async Task<int> OnExecuteAsync
    (
#if (resilience)
        ResilienceOptions resilienceOptions,
#endif
        IConsole console,
        ILogger<EtlSubCommandTemplate> logger,
        CancellationToken cancellationToken
    )
    {
        logger.LogDebug("Starting {Command}", GetType().Name);

        try
        {
            // TODO: Validate the command options here if necessary

#if (resilience)
            // Polly validates the bound options while building the pipeline and throws a
            // ValidationException for out-of-range values (surfaced through the catch below).
            var pipeline = CreateResiliencePipeline(resilienceOptions, logger);

#endif
            // TODO Build the pipeline and run it. Uncomment and fill in the types
            // below. A Progress<Report> reporter surfaces item counts as it runs.
            // ExecuteEtlAsync forwards cancellationToken to all three stages through the
            // cancellable abstractions (IExtractWithProgressAndCancellationAsync,
            // ITransformWithCancellationAsync, ILoadWithCancellationAsync), which the
            // ExtractorBase / TransformerBase / LoaderBase classes implement, so Ctrl+C or
            // host shutdown stops a running pass. Observe the token in your own workers.
            //
            // To create the typed loggers below, add an `ILoggerFactory loggerFactory`
            // parameter to this method - McMaster injects it by type.
            //
            // var progress = new Progress<Report>(report =>
            // {
            //     logger.LogDebug("Current count: {Count}", report.CurrentItemCount);
            //     console.WriteLine($"Current count: {report.CurrentItemCount}");
            // });
            //
            // var extractor = new MyExtractor< , Report>(loggerFactory.CreateLogger<MyExtractor< , Report>>())
            // {
            //     MaximumItemCount = MaxItemCount ?? int.MaxValue,
            //     SkipItemCount = SkipItemCount ?? 0
            // };
            // var transformer = new MyTransformer< , , Report>(loggerFactory.CreateLogger<MyTransformer< , , Report>>());
            // var loader = new MyLoader< , Report>(loggerFactory.CreateLogger<MyLoader< , Report>>());
            //
#if (resilience)
            // await ExecuteEtlAsync(pipeline, extractor, transformer, loader, progress, cancellationToken);

            // Simulate doing work through the pipeline - remove once the ETL pipeline above is uncommented
            await pipeline.ExecuteAsync(static _ => ValueTask.CompletedTask, cancellationToken);
#else
            // await ExecuteEtlAsync(extractor, transformer, loader, progress, cancellationToken);

            await Task.Yield(); // Simulate doing work - remove once the ETL pipeline above is uncommented
#endif
            cancellationToken.ThrowIfCancellationRequested();

            logger.LogInformation("ETL process completed successfully.");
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

        logger.LogDebug("Completed {Command}", GetType().Name);

        return ExitCode.Success;
    }


#if (resilience)
    /// <summary>
    /// Builds the resilience pipeline from <paramref name="options"/>, outermost strategy
    /// first: the retry wraps the circuit breaker, which wraps the per-attempt timeout.
    /// </summary>
    internal static ResiliencePipeline CreateResiliencePipeline
    (
        ResilienceOptions options,
        ILogger logger
    )
    {
        return new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = options.MaxRetryAttempts,
                Delay = options.RetryDelay,
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                OnRetry = arguments =>
                {
                    logger.LogWarning
                    (
                        arguments.Outcome.Exception,
                        "Attempt {Attempt} failed; retrying in {Delay}",
                        arguments.AttemptNumber + 1,
                        arguments.RetryDelay
                    );
                    return default;
                }
            })
            .AddCircuitBreaker(new CircuitBreakerStrategyOptions
            {
                FailureRatio = options.CircuitBreakerFailureRatio,
                MinimumThroughput = options.CircuitBreakerMinimumThroughput,
                SamplingDuration = options.CircuitBreakerSamplingDuration,
                BreakDuration = options.CircuitBreakerBreakDuration
            })
            .AddTimeout(options.AttemptTimeout)
            .Build();
    }
#endif


    internal static Task ExecuteEtlAsync<TSource, TDestination, TProgress>
    (
        IExtractWithProgressAndCancellationAsync<TSource, TProgress> extractor,
        ITransformWithCancellationAsync<TSource, TDestination> transformer,
        ILoadWithCancellationAsync<TDestination> loader,
        IProgress<TProgress> reporter,
        CancellationToken cancellationToken
    ) where TDestination : notnull where TSource : notnull where TProgress : notnull
    {
        var items = extractor.ExtractAsync(reporter, cancellationToken);
        var transformedItems = transformer.TransformAsync(items, cancellationToken);
        return loader.LoadAsync(transformedItems, cancellationToken);
    }
#if (resilience)


    /// <summary>
    /// Runs the ETL through <paramref name="pipeline"/>. The abstractions are lazy - the
    /// extractor is only enumerated while the loader consumes it - so the whole
    /// extract, transform and load pass is one resilience operation: a retry re-runs it
    /// from the start. Make the loader idempotent (or resume with SkipItemCount), or move
    /// the pipeline inside your extractor/loader around the individual remote call when
    /// you need per-item retries. Each attempt receives the token Polly passes to the
    /// callback, which is canceled by the per-attempt timeout and by
    /// <paramref name="cancellationToken"/> (Ctrl+C / host shutdown), so a timed-out
    /// attempt stops before the retry starts the next pass.
    /// </summary>
    internal static async Task ExecuteEtlAsync<TSource, TDestination, TProgress>
    (
        ResiliencePipeline pipeline,
        IExtractWithProgressAndCancellationAsync<TSource, TProgress> extractor,
        ITransformWithCancellationAsync<TSource, TDestination> transformer,
        ILoadWithCancellationAsync<TDestination> loader,
        IProgress<TProgress> reporter,
        CancellationToken cancellationToken
    ) where TDestination : notnull where TSource : notnull where TProgress : notnull
    {
        await pipeline.ExecuteAsync
        (
            attemptToken => new ValueTask(ExecuteEtlAsync(extractor, transformer, loader, reporter, attemptToken)),
            cancellationToken
        );
    }
#endif
}
