// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PingRConfigurationTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="PingRConfiguration" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace PingRService.Tests;

/// <summary>
/// A class to test the <see cref="PingRConfiguration"/> class.
/// </summary>
[TestClass]
public class PingRConfigurationTests
{
    /// <summary>
    /// Checks whether the configuration from the shipped appsettings.json is accepted.
    /// </summary>
    [TestMethod]
    public void IsValidReturnsTrueForTheSampleConfiguration()
    {
        var configuration = TestDataProvider.GetConfiguration();

        Assert.IsTrue(configuration.IsValid());
    }

    /// <summary>
    /// Checks whether an empty domain list is rejected. Without this check the service would run its loop
    /// forever without ever doing anything.
    /// </summary>
    [TestMethod]
    public void IsValidThrowsForAnEmptyDomainList()
    {
        var configuration = TestDataProvider.GetConfiguration();
        configuration.DomainsToCheck = [];

        var exception = Assert.ThrowsExactly<ConfigurationException>(() => configuration.IsValid());
        Assert.AreEqual("The domains to check are empty.", exception.Message);
    }

    /// <summary>
    /// Checks whether an invalid domain in the list is reported by the domain itself. The message comes from
    /// <see cref="DomainToCheck.IsValid"/>, not from the outer check, because that one throws before the outer
    /// condition can evaluate to false.
    /// </summary>
    [TestMethod]
    public void IsValidThrowsForAnInvalidDomainInTheList()
    {
        var configuration = TestDataProvider.GetConfiguration();
        configuration.DomainsToCheck = [new DomainToCheck()];

        var exception = Assert.ThrowsExactly<ConfigurationException>(() => configuration.IsValid());
        Assert.AreEqual("The domain is empty.", exception.Message);
    }

    /// <summary>
    /// Checks whether a service delay of zero or less is rejected.
    /// </summary>
    /// <param name="serviceDelay">The service delay to test.</param>
    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void IsValidThrowsForAnInvalidServiceDelay(int serviceDelay)
    {
        var configuration = TestDataProvider.GetConfiguration();
        configuration.ServiceDelayInMilliSeconds = serviceDelay;

        var exception = Assert.ThrowsExactly<ConfigurationException>(() => configuration.IsValid());
        Assert.AreEqual("The service delay is invalid.", exception.Message);
    }

    /// <summary>
    /// Checks whether a heartbeat interval of zero or less is rejected.
    /// </summary>
    /// <param name="heartbeatInterval">The heartbeat interval to test.</param>
    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void IsValidThrowsForAnInvalidHeartbeatInterval(int heartbeatInterval)
    {
        var configuration = TestDataProvider.GetConfiguration();
        configuration.HeartbeatIntervalInMilliSeconds = heartbeatInterval;

        var exception = Assert.ThrowsExactly<ConfigurationException>(() => configuration.IsValid());
        Assert.AreEqual("The heartbeat interval is invalid.", exception.Message);
    }

    /// <summary>
    /// Checks whether a missing Telegram bot token is rejected. The service has no other alarm channel, so
    /// starting without it would mean silent monitoring.
    /// </summary>
    [TestMethod]
    public void IsValidThrowsForAMissingTelegramBotToken()
    {
        var configuration = TestDataProvider.GetConfiguration();
        configuration.TelegramBotToken = "  ";

        var exception = Assert.ThrowsExactly<ConfigurationException>(() => configuration.IsValid());
        Assert.AreEqual("The Telegram bot token is not set.", exception.Message);
    }

    /// <summary>
    /// Checks whether a missing Telegram chat identifier is rejected.
    /// </summary>
    [TestMethod]
    public void IsValidThrowsForAMissingTelegramChatId()
    {
        var configuration = TestDataProvider.GetConfiguration();
        configuration.TelegramChatId = string.Empty;

        var exception = Assert.ThrowsExactly<ConfigurationException>(() => configuration.IsValid());
        Assert.AreEqual("The Telegram chat identifier is not set.", exception.Message);
    }

    /// <summary>
    /// Checks whether the HTTP url is turned into the endpoint Kestrel is bound to.
    /// </summary>
    [TestMethod]
    public void HttpEndPointIsParsedFromTheHttpUrl()
    {
        var configuration = TestDataProvider.GetConfiguration();

        var endPoint = configuration.HttpEndPoint;

        Assert.AreEqual(IPAddress.Any, endPoint.Address);
        Assert.AreEqual(5001, endPoint.Port);
    }

    /// <summary>
    /// Checks whether the default of the HTTP url is the port the Dockerfiles announce.
    /// </summary>
    [TestMethod]
    public void HttpEndPointDefaultsToPort5000()
    {
        var configuration = new PingRConfiguration();

        Assert.AreEqual(5000, configuration.HttpEndPoint.Port);
    }

    /// <summary>
    /// Checks whether urls that the hand written parser cannot handle are rejected instead of silently falling
    /// back to a default. Host names never work, only literal addresses, and a trailing slash breaks the port.
    /// </summary>
    /// <param name="httpUrl">The HTTP url to test.</param>
    [TestMethod]
    [DataRow("http://localhost:5000")]
    [DataRow("http://0.0.0.0:5001/")]
    [DataRow("http://0.0.0.0")]
    [DataRow("0.0.0.0:5001")]
    [DataRow("http://[::1]:5000")]
    [DataRow("")]
    public void HttpEndPointThrowsForAnUnsupportedUrl(string httpUrl)
    {
        var configuration = TestDataProvider.GetConfiguration();
        configuration.HttpUrl = httpUrl;

        var exception = Assert.ThrowsExactly<ConfigurationException>(() => configuration.HttpEndPoint);
        Assert.AreEqual("Url for Http endpoint is invalid.", exception.Message);
    }

    /// <summary>
    /// Checks whether a loopback address is accepted, which is what a local run uses to stay off the network.
    /// </summary>
    [TestMethod]
    public void HttpEndPointAcceptsALoopbackAddress()
    {
        var configuration = TestDataProvider.GetConfiguration();
        configuration.HttpUrl = "http://127.0.0.1:5099";

        var endPoint = configuration.HttpEndPoint;

        Assert.AreEqual(IPAddress.Loopback, endPoint.Address);
        Assert.AreEqual(5099, endPoint.Port);
    }
}
