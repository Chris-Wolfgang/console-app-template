using System.Reflection;
using McMaster.Extensions.CommandLineUtils;
using McMaster.Extensions.CommandLineUtils.Abstractions;
using McMaster.Extensions.CommandLineUtils.Conventions;

namespace ConsoleAppTemplate.Framework;

/// <summary>
/// Discovers every class in this assembly decorated with <see cref="CommandAttribute"/>
/// (other than the root <see cref="Program"/> class itself) and registers it as a
/// subcommand of the root application, so new commands (for example ones added with
/// <c>dotnet new cwsubcmd</c>) work without editing Program.cs.
/// </summary>
/// <remarks>
/// The subcommand name is taken from <see cref="CommandAttribute.Name"/> when set;
/// otherwise it is derived from the class name by removing a trailing "Command" and
/// lower-casing the remainder (SampleCommand becomes "sample"). A command class already
/// registered another way (for example via a [Subcommand] attribute on Program) is
/// skipped by type, so explicit and automatic registration can coexist; McMaster names
/// an explicit [Subcommand] in kebab-case (ImportDataCommand becomes "import-data"),
/// so a name check alone would miss it. Two different command classes that end up with
/// the same name stop startup with an <see cref="InvalidOperationException"/> instead of
/// one of them being dropped silently.
/// </remarks>
internal class AutoRegisterCommandsConvention : IConvention
{
    // The Register method is public (on this internal class) so the reflection
    // lookup below needs no accessibility bypass (S3011).
    private static readonly MethodInfo RegisterMethod = typeof(AutoRegisterCommandsConvention)
        .GetMethod(nameof(Register), BindingFlags.Public | BindingFlags.Static)!;



    public void Apply(ConventionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // Only apply to the root command; without this guard the convention would
        // re-run for every subcommand it registers and recurse forever.
        if (context.ModelType != typeof(Program))
        {
            return;
        }

        var commandTypes = typeof(Program).Assembly
            .GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type != typeof(Program))
            .Select(type => (Type: type, Attribute: type.GetCustomAttribute<CommandAttribute>()))
            .Where(candidate => candidate.Attribute is not null)
            .Select(candidate => (candidate.Type, Attribute: candidate.Attribute!));

        foreach (var (type, attribute) in commandTypes)
        {
            // An empty or whitespace Name on the attribute would register an
            // unusable command - fall back to the derived name instead.
            var name = string.IsNullOrWhiteSpace(attribute.Name)
                ? DeriveName(type.Name)
                : attribute.Name;

            if (context.Application.Commands.Any(c => c is IModelAccessor accessor && accessor.GetModelType() == type))
            {
                continue;
            }

            var clash = context.Application.Commands
                .FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));

            if (clash is not null)
            {
                var clashType = (clash as IModelAccessor)?.GetModelType().FullName ?? clash.Name;

                throw new InvalidOperationException
                (
                    $"Command class {type.FullName} cannot be registered as '{name}': {clashType} already uses that name. " +
                    "Give one of them a distinct Name in its [Command] attribute."
                );
            }

            RegisterMethod
                .MakeGenericMethod(type)
                .Invoke(null, [context.Application, name]);
        }
    }



    /// <summary>
    /// Derives the default subcommand name from a class name: a trailing "Command"
    /// is removed and the remainder is lower-cased, e.g. SampleCommand -> "sample".
    /// </summary>
    internal static string DeriveName(string typeName)
    {
        const string suffix = "Command";

        var trimmed = typeName.EndsWith(suffix, StringComparison.Ordinal) && typeName.Length > suffix.Length
            ? typeName[..^suffix.Length]
            : typeName;

        return trimmed.ToLowerInvariant();
    }



    public static void Register<TCommand>(CommandLineApplication application, string name) where TCommand : class
    {
        ArgumentNullException.ThrowIfNull(application);

        application.Command<TCommand>(name, _ => { });
    }
}
