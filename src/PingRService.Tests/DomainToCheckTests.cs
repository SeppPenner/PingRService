// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DomainToCheckTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="DomainToCheck" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace PingRService.Tests;

/// <summary>
/// A class to test the <see cref="DomainToCheck"/> class.
/// </summary>
[TestClass]
public class DomainToCheckTests
{
    /// <summary>
    /// Checks whether the domain from the shipped appsettings.json is accepted.
    /// </summary>
    [TestMethod]
    public void IsValidReturnsTrueForTheSampleDomain()
    {
        var domainToCheck = TestDataProvider.GetDomainToCheck();

        Assert.IsTrue(domainToCheck.IsValid());
    }

    /// <summary>
    /// Checks whether a missing domain is rejected.
    /// </summary>
    [TestMethod]
    public void IsValidThrowsForAnEmptyDomain()
    {
        var domainToCheck = TestDataProvider.GetDomainToCheck();
        domainToCheck.Domain = "  ";

        var exception = Assert.ThrowsExactly<ConfigurationException>(() => domainToCheck.IsValid());
        Assert.AreEqual("The domain is empty.", exception.Message);
    }

    /// <summary>
    /// Checks whether a missing log message is rejected. It is the text that ends up in the Telegram alarm, an
    /// empty one would produce an alarm nobody can read.
    /// </summary>
    [TestMethod]
    public void IsValidThrowsForAnEmptyLogMessage()
    {
        var domainToCheck = TestDataProvider.GetDomainToCheck();
        domainToCheck.LogMessage = string.Empty;

        var exception = Assert.ThrowsExactly<ConfigurationException>(() => domainToCheck.IsValid());
        Assert.AreEqual("The log message is empty.", exception.Message);
    }

    /// <summary>
    /// Checks whether a missing instance key is rejected. The key travels as the DomainToken header and is the
    /// only thing the certificate callback can match a request against.
    /// </summary>
    [TestMethod]
    public void IsValidThrowsForAnEmptyInstanceKey()
    {
        var domainToCheck = TestDataProvider.GetDomainToCheck();
        domainToCheck.InstanceKey = string.Empty;

        var exception = Assert.ThrowsExactly<ConfigurationException>(() => domainToCheck.IsValid());
        Assert.AreEqual("The instance key is empty.", exception.Message);
    }

    /// <summary>
    /// Checks whether a certificate check without an interval is rejected. An interval of zero would mean a
    /// certificate check on every single request.
    /// </summary>
    [TestMethod]
    public void IsValidThrowsForACertificateCheckWithoutAnInterval()
    {
        var domainToCheck = TestDataProvider.GetDomainToCheck();
        domainToCheck.CertificateExpiryCheckInterval = TimeSpan.Zero;

        var exception = Assert.ThrowsExactly<ConfigurationException>(() => domainToCheck.IsValid());
        Assert.AreEqual("The certificate expiry check interval is not set.", exception.Message);
    }

    /// <summary>
    /// Checks whether the interval may stay unset as long as the certificate check is switched off, which is the
    /// case for every plain HTTP domain.
    /// </summary>
    [TestMethod]
    public void IsValidAllowsAMissingIntervalWithoutTheCertificateCheck()
    {
        var domainToCheck = TestDataProvider.GetDomainToCheck();
        domainToCheck.CheckCertificateExpiry = false;
        domainToCheck.CertificateExpiryCheckInterval = TimeSpan.Zero;

        Assert.IsTrue(domainToCheck.IsValid());
    }

    /// <summary>
    /// Checks whether a fresh domain is due for a certificate check right away. The service keeps the timestamp
    /// of the last check in this settings object, and the minimum value has to count as expired, otherwise the
    /// first certificate check would only happen after the first interval has passed.
    /// </summary>
    [TestMethod]
    public void LastCertificateExpiryCheckTimestampStartsExpired()
    {
        var domainToCheck = TestDataProvider.GetDomainToCheck();

        Assert.AreEqual(DateTimeOffset.MinValue, domainToCheck.LastCertificateExpiryCheckTimestamp);
        Assert.IsTrue(domainToCheck.LastCertificateExpiryCheckTimestamp.IsExpired(domainToCheck.CertificateExpiryCheckInterval));
    }
}
