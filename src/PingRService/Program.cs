// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Program.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The program class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace PingRService;

/// <summary>
/// The program class.
/// </summary>
public static class Program
{
    /// <summary>
    /// Gets the service assembly name.
    /// </summary>
    private static AssemblyName? ServiceAssemblyName => Assembly.GetEntryAssembly()?.GetName();

    /// <summary>
    /// Gets the service version.
    /// </summary>
    private static Version ServiceVersion => ServiceAssemblyName?.Version ?? new Version();

    /// <summary>
    /// Gets the directory the executable lives in. This is deliberately not the current working directory, which
    /// is the system directory when the service is started as a Windows service, so that the settings files next
    /// to the executable are found in every hosting scenario.
    /// </summary>
    private static string CurrentLocation => Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);

    /// <summary>
    /// Gets or sets the PingR service configuration.
    /// </summary>
    private static PingRConfiguration Configuration { get; set; } = new();

    /// <summary>
    /// Gets the environment name.
    /// </summary>
    private static string EnvironmentName
    {
        get
        {
            var env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? string.Empty;

            if (string.IsNullOrWhiteSpace(env))
            {
                env = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? string.Empty;
            }

            return env;
        }
    }

    /// <summary>
    /// Gets or sets the service name.
    /// </summary>
    public static string ServiceName { get; set; } = ServiceAssemblyName?.Name ?? "---";

    /// <summary>
    /// The main method.
    /// </summary>
    /// <param name="args">Some arguments.</param>
    /// <returns>The result code.</returns>
    public static async Task<int> Main(string[] args)
    {
        ReadConfiguration();
        SetupLogging();

        try
        {
            Log.Information("Starting {ServiceName}, Version {Version}", ServiceName, ServiceVersion);
            await CreateHostBuilder(args, CurrentLocation).Build().RunAsync();
        }
        catch(Exception exc)
        {
            Log.Fatal(exc, "Host terminated unexpectedly.");
            return 1;
        }
        finally
        {
            Log.CloseAndFlush();
        }

        return 0;
    }

    /// <summary>
    /// Creates the host builder.
    /// </summary>
    /// <param name="args">The arguments.</param>
    /// <param name="currentLocation">The current assembly location.</param>
    /// <returns>A new <see cref="IHostBuilder"/>.</returns>
    private static IHostBuilder CreateHostBuilder(string[] args, string currentLocation)
    {
        return Host.CreateDefaultBuilder(args).ConfigureWebHostDefaults(
            webBuilder =>
            {
                webBuilder.UseContentRoot(currentLocation);
                webBuilder.UseStartup<Startup>();
                webBuilder.ConfigureKestrel(
                    options =>
                    {
                        options.Listen(Configuration.HttpEndPoint);
                    });
            })
            .UseSerilog()
            .UseWindowsService()
            .UseSystemd();
    }

    /// <summary>
    /// Reads the configuration.
    /// </summary>
    private static void ReadConfiguration()
    {
        var configurationBuilder = new ConfigurationBuilder();
        configurationBuilder.SetBasePath(CurrentLocation);
        configurationBuilder.AddJsonFile("appsettings.json", false, true);

        if (!string.IsNullOrWhiteSpace(EnvironmentName))
        {
            var appsettingsFileName = $"appsettings.{EnvironmentName}.json";

            if (File.Exists(Path.Combine(CurrentLocation, appsettingsFileName)))
            {
                configurationBuilder.AddJsonFile(appsettingsFileName, false, true);
            }
        }

        var configuration = configurationBuilder.Build();
        configuration.Bind(ServiceName, Configuration);

        if (!Configuration.IsValid())
        {
            throw new InvalidOperationException("The configuration is invalid!");
        }
    }

    /// <summary>
    /// Sets up the logging.
    /// </summary>
    private static void SetupLogging()
    {
        // The logger type is the property that LoggerConfig enriches the events with, the template has to name it
        // exactly like that, otherwise the column stays empty for every single line.
        const string customTemplate = "{Timestamp:dd.MM.yy HH:mm:ss.fff}\t[{Level:u3}]\t{LoggerType}\t{Message}{NewLine}{Exception}";

        var loggerConfiguration = new LoggerConfiguration()
            .Enrich.FromLogContext()
            .Enrich.WithExceptionDetails()
            .Enrich.WithMachineName()
            .WriteTo.Console(outputTemplate: customTemplate)
            .WriteTo.Telegram(Configuration.TelegramBotToken, Configuration.TelegramChatId, restrictedToMinimumLevel: LogEventLevel.Warning);

        if (EnvironmentName != "Development")
        {
            loggerConfiguration
                .MinimumLevel.Information();
        }

        Log.Logger = loggerConfiguration.CreateLogger();
    }
}
