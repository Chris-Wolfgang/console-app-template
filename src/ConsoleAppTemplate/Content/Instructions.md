# ConsoleAppTemplate  


## Description  

{description}


## Table of Contents  
1. [Description](#description)  
2. [TODOs / Checklist](#todos--checklist)  
3. [Project](#project)  
4. [Program.cs](#programcs)  
5. [Setup Config Files](#setup-config-files)  
6. [LaunchSettings.json](#launchsettingsjson)  
7. [Configuring Your App for Use with the Commandline](#configuring-your-app-for-use-with-the-commandline)  
8. [Console Colors](#console-colors)  
9. [Logging](#logging)  
10. [Containerizing Your App](#containerizing-your-app)  
11. [Credits](#credits)  


# TODOs / Checklist

There are a number of TODOs in the code. Some of them are things you will need to do immediately,  
for example, implementing "Your code here". Others are things that you should do before releasing  
your application, for example, adding descriptions to your application and sub commands. There are  
some things that you may never do, for example, changing or disabling response-file support.  

To view the list of TODOs, in Visual Studio, under the View menu, select Task List.  


## Project  

1. The project targets .NET 10 (`<TargetFramework>net10.0</TargetFramework>` in the project file).
   Change it there if you need a later version.
1. Set the version number in the project file. See [Semver.org](https://semver.org/) 
   for more information on semantic versioning.  You can set the version number by
   right clicking on the project and selecting `Edit Project File` and changing the 
   version number. 
1. Run package restore to get the latest packages. While the packages were updated 
   when this template was made, and periodically updated, it is still best to run 
   update before you get started



## Program.cs  

1. Add a name for the application  
1. Add a description of the application  
1. Determine if you are using sub commands or not and update the OnExecute method accordingly. See the Sub Commands section in this file for more information on this.
1. If you are not using sub commands, and using the OnExecute method with async code, consider changing the signature to `Task<int> OnExecuteAsync (...)`
1. Determine if you are using a single `AppSettings.json` file or one per environment. 
See [Setup Config Files](#setup-config-files) section in this file for more information on this.

>**Note**
>
>This template is designed so the application returns 0 on success and a value greater than 0 on failure.
This tells the operating system, or the application that launched this application, that the application has succeeded or failed. 
This is important for applications that are run as part of a pipeline or in a container. 
It is recommended that you follow this approach and use either int OnExecute or 
Task&lt;int&gt; OnExecuteAsync and return 0 if the command succeeds or a value greater than 0 if 
it fails. The template defines a class, `ExitCode` with predefined values including `Success` and `ApplicationError`
You can add additional values to this class.

The template wraps the contents of Main in a try/catch block which will catch any unhandled exceptions and log
them to any defined sinks, write the exception directly to the console and return `ExitCode.UnhandledException`.
A command line that cannot be used - an unrecognised command or argument, or a failed validation attribute such
as `[Required]` or `[Range]` - is not treated as a crash: the message goes to stderr and the app returns
`ExitCode.UsageError` (1).



## Setup Config Files

This template supports using a single AppSettings.json file for all environments or 
separate config files, one for each environment. 

### Single File (AppSettings.json) vs One File Per Environment (AppSettings.&lt;environment&gt;.json)
1. If using a single file for all environments 
	a. You will use the file named `AppSettings.json` in the root of your project. 
	a. You can safely delete the other json files, `AppSettings.*.json`, i.e. `AppSettings.Development.json`, `AppSettings.Production.json` etc.
	a. In the Program.cs file make sure `AddConfigurationFile` is called with `ConfigurationFileMethod.SingleFile`

1. If using one file per environment
	a. you can safely delete the file named `AppSettings.json` in the root of your project. 
	a. You will keep the other json files, `AppSettings.*.json`, i.e. `AppSettings.Development.json`, `AppSettings.Production.json` etc.
	a. Create a file named for each environment you want to use, i.e. `AppSettings.Test.json`, `AppSettings.Local.json` etc.
	a. Make sure each file is set to copy to output directory, by right clicking on the file and selecting Properties
	a. Make sure the environment variable `DOTNET_ENVIRONMENT` is set to the environment you want to use. 
	If the variable does not exist, is blank or contains a value for which you don't have a config file, an error will occur.
	a. In the Program.cs file make sure `AddConfigurationFile` is called with `ConfigurationFileMethod.OneFilePerEnvironment`

### Loading Settings Into Classes 

When loading settings from a config file, you can add an `IConfiguration` parameter to the OnExecute method and access the settings individually.

```csharp
Task<int> OnExecuteAsync(IConfiguration config)
{
	// Get the setting from the config file
	var setting = config["SettingName"];
	
	// Your code here

	return Task.FromResult(ExitCode.Success);
}
```

However, it is recommended that you group related settings into a section in the config file, create a class to hold all the values, and then setup the dependency injection to load the config file into the class
	
AppSettings.json
```json
{
	"Smtp": {
		"Host": "smtp.example.com",
		"Port": "25",
		"UserName": "user",
		"Password": "P4$$w0rd",
		"Timeout": 1000
	}
}
```
		
Class to store the SMTP settings from the config file
```csharp
internal class SmtpSettings
{
	public string Host { get; set; } = string.Empty;
	public int Port { get; set; }
	public string UserName { get; set; } = string.Empty;
	public string Password { get; set; } = string.Empty;
	public int Timeout { get; set; }
}	
```

Configuring dependency injection to load the settings from the config file into the SmtpSettings class so it can be used later. The template ships a
`BindConfigSection` helper (see `Framework/IServiceCollectionExtensions.cs`) that does the section lookup and throws a clear error when the section is missing — the same pattern `Program.cs` uses for `SampleConfiguration`:
```csharp
.ConfigureServices((_, collection) =>
{
    collection.BindConfigSection<SmtpSettings>("Smtp");
})
```

Using the SmtpSettings in the OnExecute method
```csharp
Task<int> OnExecuteAsync(SmtpSettings smtpSettings)
{

	var smtpClient = new SmtpClient(smtpSettings.Host, smtpSettings.Port)
	{
		Credentials = new NetworkCredential(smtpSettings.UserName, smtpSettings.Password),
		Timeout = smtpSettings.Timeout
	};

	// Your code here

	return Task.FromResult(ExitCode.Success);
}
```

### Configure Logging

The config file has several TODOs in it. You should review these and make sure they are set the way you want

TODOs in the file include
- [ ] Adding any connection string should your app need them. If it does not, you can remove the connection string section
- [ ] Adding or removing logging sinks. The template is configured to use the Console and File sinks, but you can remove either or both. For more details see the section on Logging in this document
- [ ] Review and change the minimum logging levels is desired
- [ ] Review and change the path to write log files
- [ ] Add your application's custom settings

## LaunchSettings.json

The launchSettings.json file is used to configure the application when running in Visual Studio. 
You can specify multiple configurations, and each configuration can have its own set of command line arguments.

The template ships four profiles in `Properties/launchSettings.json`:
1. `<no options>` runs the program with no arguments
1. `-?` runs the program with the `-?` option to display the help
1. `sample -?` runs the `sample` subcommand with the `-?` option to display the help for that subcommand
1. `sample` runs the `sample` subcommand with the arguments `AppSettings.json output.txt`

```json
{
	"profiles": {
		"<no options>": {
			"commandName": "Project",
			"commandLineArgs": ""
		},
		"-?": {
			"commandName": "Project",
			"commandLineArgs": "-?"
		},
		"sample -?": {
			"commandName": "Project",
			"commandLineArgs": "sample -?"
		},
		"sample": {
			"commandName": "Project",
			"commandLineArgs": "sample AppSettings.json output.txt"
		}
	}
}
```

You can select the profile you want to run in Visual Studio by selecting it from the dropdown list in the toolbar.
![Selecting lauchSetting profile](Assets/Running-Subcommands.png)


# Configuring Your App for Use with the Commandline 


This template uses the McMaster CommandLineUtils library to parse commandline arguments.


## Sub Commands
This template supports sub commands. A sub command is a command that is executed as part of another command. 
For example the dotnet.exe command has sub commands like `dotnet new`, `dotnet build`, `dotnet run` etc. In this case
new, build and run are sub commands of the dotnet command, each supports its own set of command line arguments 
and even other sub commands. 

To configure a sub command, you will need to do the following:
1. Create a class for the sub command in the Command folder
1. You can name the class whatever you want, but it is recommended to name it a verb followed by the word Command. i.e. ExportCommand, FormatCommand, etc.
1. Add the [Command] attribute to the class and set the Name and Description properties
1. That's it for wiring - commands are **registered automatically**. Every class in the
   assembly decorated with `[Command]` - except the root `Program` class, which is the
   application itself - is discovered at startup and added as a subcommand
   (see `Framework/AutoRegisterCommandsConvention.cs`). The subcommand name comes from the
   `[Command]` attribute's `Name` when set, otherwise from the class name with a trailing
   "Command" removed and lower-cased (ExportCommand becomes `export`). If you prefer
   explicit registration, remove the `AddConvention` call in Program.cs and add
   `[Subcommand(typeof(YourCommand))]` attributes to the Program class instead. Note that
   McMaster names an explicitly registered command without a `Name` in kebab-case
   (ImportDataCommand becomes `import-data`, not `importdata`), so set `Name` if you
   switch. You can also mix the two: a class listed in a `[Subcommand]` attribute is
   skipped by the automatic registration. Two command classes that end up with the same
   name stop the app at startup with an error naming both.
1. Add one of the following methods to the class
	a. void OnExecute
	a. int OnExecute
	a. Task OnExecuteAsync
	a. Task&lt;int&gt; OnExecuteAsync

>**Tip**
>
>Add a `CancellationToken` parameter to `OnExecuteAsync` and pass it to your async calls —
>McMaster automatically wires it to Ctrl+C / host shutdown so your command stops gracefully.
>See `Command/SampleCommand.cs` for the pattern, including catching `OperationCanceledException`
>and returning `ExitCode.Canceled`.

You can also scaffold a subcommand with the item templates: `dotnet new cwsubcmd` for a
plain command or `dotnet new cwsubcmdetl` for an ETL command. Both detect your project's
namespace automatically **as long as the project has been restored** (run `dotnet restore`
or build once first) — the namespace binds to the project's `RootNamespace` via MSBuild,
which is only available after restore. If you run the item template on a brand-new,
un-restored project, the class is generated with a placeholder namespace (`MyApp.Command`);
either restore first, or pass `--DefaultNamespaceFallback <YourRootNamespace>`.

1. Add properties to the class with the `[Argument]` and `[Option]` attributes the command line arguments to the class. 
	```csharp 
	internal class SampleCommand
	{
		[Argument(0, Description = "The name and path of the source file")]
		public required string SourcePath { get; set; }

		[Argument(1, Description = "The name and path of the destination file")]
		public required string DestinationPath { get; set; }

		[Option("-c|--count", Description = "The rows to parse.")]
		public int Count { get; set; }
	
		[Option("-v|--verbose", Description = "Enable verbose output.")]
		public bool Verbose { get; set; }

		public void OnExecute()
		{
			// Your code here
		}
	}

	```


## Response Files

This template supports using response files. A response file is a text file that contains command line arguments.
A response file allows users to save frequently used combinations of command line arguments in a file, and then use that file to run the application.
A user can create multiple response files for different purposes, and then use the appropriate response file when running the application.

To use one, pass its path prefixed with `@`: `myapp @args.rsp`. How the file is read is set by the
`ResponseFileHandling` value on each `[Command]` attribute, chosen at generation time with
`--response-file` (`LineSeparated`, the default: one argument per line; `SpaceSeparated`: all
arguments on one line; `Disabled`: no response file support). Change that value on a command to
change how its response files are parsed.
	

# Console Colors

The `Framework/ConsoleColors.cs` helper defines ANSI escape codes for coloring and styling
console output (foreground and background colors, bold, underline, etc.). Prefix any string
you write to the console with a color code and end it with `ConsoleColors.Reset`. For
example, using the `IConsole console` parameter that is injected into your command's
`OnExecuteAsync` method (`System.Console.WriteLine` works the same way):

```csharp
console.WriteLine($"{ConsoleColors.Foreground.Green}Success!{ConsoleColors.Reset}");
```

If you don't need colored output you can safely delete the file.


# Logging

This template is configured to use the [Serilog](https://serilog.net/) logging library.
Serilog is a logging library that allows you to log to multiple sinks, including the console, file, and other sinks.
Additional sinks can be found at [Serilog Site]( https://github.com/serilog/serilog/wiki/provided-sinks)

Logging is implemented so that it can be customized via the config file rather than through code.
This allows you to have different settings for different environments if you are using one file per environment. 
It also allows you to change the logging settings to provide more or less detail as situations arise, 
without the need to recompile the application.

However, you can use any logging library as long as it supports the Microsoft.Extensions.Logging library.
To use a different logging library, you will need to 
- [ ] Remove the Serilog packages 
- [ ] Remove the Serilog configuration from the config file
- [ ] Add the package for the logging library you want to use.
- [ ] Add the configuration for the logging library you want to use
- [ ] Update the Program.cs file to use the new logging library


Log settings are in the config file starting in the `Serilog` section. This section must be in the root level of the config file.

## Serilog Config Settings

### ``Using``

**Possible values**: The names of installed Serilog assemblies (sinks, enrichers, ...)

**Default value**: [ "Serilog.Sinks.Console", "Serilog.Sinks.File", "Serilog.Enrichers.Environment", "Serilog.Exceptions" ]

This section names the assemblies that Serilog.Settings.Configuration loads to find the sinks
and enrichers configured under `WriteTo` and `Enrich`. In a normal build it also discovers every
installed `Serilog*` package from the app's dependencies on its own, so `Using` mostly matters
where that discovery is not available (for example some single-file or trimmed publishes). Keep
an entry here for each sink or enricher package you add. A list of sinks can be found at
https://github.com/serilog/serilog/wiki/provided-sinks

> [!TIP]
> Removing an entry from this list does **not** disable the sink. To disable a sink, remove or
> comment out its entry in the `WriteTo` section.



### `MinimumLevel` 

**Possible values**: `Debug`, `Verbose`, `Information`, `Warning`, `Error` or `Fatal`
**Default value**: `Debug`

This section is used to specify the minimum level of logging that you want to see. 
This affects all sinks, and is the minimum level of logging that will be written to
the sinks. You can customize the minimum level for each sink, independently, 
but you can only raise the level, never lower it. 

For example, you can make the Console sink
`Warning` but have the minimum for all others as `Information`. 

#### `Override`

**Possible values**: Any valid namespace
**Default value**: `Microsoft` and `System`

This section is used to override the minimum level for a specific namespace or class.
The template is configured to override anything in the Microsoft and System namespaces 
and log only `Warning` and higher. This is to prevent the logs from being flooded with
information from the .Net libraries. You can remove this section if you want to see all 
logs from the .Net libraries. This might be useful in a dev environment, but it is not 
recommended in production.


### `WriteTo` 

This section is where you configure the sinks that you want to use. The template 
is configured to use the [Console.Sink](https://github.com/serilog/serilog-sinks-console?tab=readme-ov-file#readme)
and [File.Sink](https://github.com/serilog/serilog-sinks-file?tab=readme-ov-file#readme)
sinks, but you can remove either or both.

The exact configuration will depend on the sink you are using. The Console and File sinks
are configured for you as part of this template. 


> [!NOTE]
> The `WriteTo` section configures the individual sinks; each sink's package must be installed.
> List the package in `Using` too, so the sink is still found where automatic assembly
> discovery is not available. A sink with no entry in `WriteTo` is never used.


### `Enrich`

This section is used to add additional information to the logs. The exact configuration
will depend on the enrichers you are using. The template registers `FromLogContext`,
`WithExceptionDetails` (from [Serilog.Exceptions](https://github.com/RehanSaeed/Serilog.Exceptions),
structured exception detail) and `WithEnvironmentName` (from
[Serilog.Enrichers.Environment](https://github.com/serilog/serilog-enrichers-environment)),
with `WithMachineName` and `WithEnvironmentUserName` from the same package commented out
ready to enable. As with sinks, list each enricher's package in the `Using` section as
well, so it is still found where automatic assembly discovery is not available.

### `Properties`

Fixed properties attached to every log event. The template sets `Application` to the
project name; add any others you want on every event (an `Environment` tag, a
deployment slot, ...).





# Containerizing Your App

You do not need a Dockerfile to run this application as a container. The .NET SDK
builds an OCI image directly from the project:

```sh
dotnet publish -c Release /t:PublishContainer
```

>**Note**
>
>Publishing to the local container store requires a container engine (Docker or
>Podman) to be installed and running - without one, `PublishContainer` fails.
>Alternatively, push straight to a registry with `-p:ContainerRegistry=<registry>`,
>which needs no local engine.

The image is created in your local container store, named after the project, using a
`mcr.microsoft.com/dotnet/runtime` base image that matches your target framework.
Customize it with csproj properties as needed:

```xml
<PropertyGroup>
    <ContainerRepository>my-app</ContainerRepository>
    <ContainerImageTags>1.0.0;latest</ContainerImageTags>
    <ContainerBaseImage>mcr.microsoft.com/dotnet/runtime:10.0</ContainerBaseImage>
</PropertyGroup>
```

>**Note**
>
>The Serilog File sink writes to `logs/` relative to the working directory, and .NET 8+
>images run as the non-root `app` user, which may not be allowed to create that folder in
>the image's app directory. If it cannot, file logs are silently missing and the `health`
>command (with `--health-check`) reports the log directory as not writable. In a container,
>point the File sink's `path` at a writable volume, or remove the File sink and rely on
>the console sink (`docker logs`).

See [SDK container publishing](https://learn.microsoft.com/en-us/dotnet/core/containers/sdk-publish)
for all options. If your CI/CD pipeline requires an explicit Dockerfile instead, the standard
multi-stage .NET pattern is documented at
[Containerize a .NET app](https://learn.microsoft.com/en-us/dotnet/core/docker/build-container).


# Credits
This template uses the following libraries:

- McMaster CommandLineUtils https://natemcmaster.github.io/CommandLineUtils/
- Serilog https://serilog.net/
