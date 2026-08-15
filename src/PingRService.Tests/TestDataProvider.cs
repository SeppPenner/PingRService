// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestDataProvider.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class that provides the test data used by all test classes.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace PingRService.Tests;

/// <summary>
/// A class that provides the test data used by all test classes. The values are the ones from the
/// appsettings.json of the service, so that a test failure means the shipped sample configuration is
/// broken as well.
/// </summary>
public static class TestDataProvider
{
    /// <summary>
    /// Gets a valid domain to check.
    /// </summary>
    /// <returns>A valid <see cref="DomainToCheck"/>.</returns>
    public static DomainToCheck GetDomainToCheck()
    {
        return new DomainToCheck
        {
            Domain = "https://www.google.com",
            LogMessage = "Google is down.",
            InstanceKey = "Google",
            CheckCertificateExpiry = true,
            CertificateExpiryCheckInterval = TimeSpan.FromHours(1)
        };
    }

    /// <summary>
    /// Gets a valid configuration.
    /// </summary>
    /// <returns>A valid <see cref="PingRConfiguration"/>.</returns>
    public static PingRConfiguration GetConfiguration()
    {
        return new PingRConfiguration
        {
            ServiceDelayInMilliSeconds = 30000,
            HeartbeatIntervalInMilliSeconds = 30000,
            DomainsToCheck = [GetDomainToCheck()],
            TelegramBotToken = "111111111:AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA",
            TelegramChatId = "2222222",
            HttpUrl = "http://0.0.0.0:5001"
        };
    }
}
