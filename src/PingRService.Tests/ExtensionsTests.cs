// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtensionsTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the extension methods of the service.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace PingRService.Tests;

/// <summary>
/// A class to test the extension methods of the service.
/// </summary>
[TestClass]
public class ExtensionsTests
{
    /// <summary>
    /// Checks whether a timestamp in the past counts as expired without a duration. This is the certificate
    /// expiry check of the service, which passes the NotAfter date of the certificate.
    /// </summary>
    [TestMethod]
    public void DateTimeInThePastIsExpired()
    {
        Assert.IsTrue(DateTime.Now.AddMinutes(-1).IsExpired());
    }

    /// <summary>
    /// Checks whether a timestamp in the future does not count as expired.
    /// </summary>
    [TestMethod]
    public void DateTimeInTheFutureIsNotExpired()
    {
        Assert.IsFalse(DateTime.Now.AddMinutes(1).IsExpired());
    }

    /// <summary>
    /// Checks whether the duration is added to the timestamp and not to the current time. A timestamp that is
    /// older than the duration is expired, a younger one is not.
    /// </summary>
    [TestMethod]
    public void DateTimeIsExpiredOnlyAfterTheDurationHasPassed()
    {
        Assert.IsFalse(DateTime.Now.AddMinutes(-5).IsExpired(TimeSpan.FromMinutes(10)));
        Assert.IsTrue(DateTime.Now.AddMinutes(-15).IsExpired(TimeSpan.FromMinutes(10)));
    }

    /// <summary>
    /// Checks whether a timestamp in the past counts as expired without a duration.
    /// </summary>
    [TestMethod]
    public void DateTimeOffsetInThePastIsExpired()
    {
        Assert.IsTrue(DateTimeOffset.Now.AddMinutes(-1).IsExpired());
    }

    /// <summary>
    /// Checks whether a timestamp in the future does not count as expired.
    /// </summary>
    [TestMethod]
    public void DateTimeOffsetInTheFutureIsNotExpired()
    {
        Assert.IsFalse(DateTimeOffset.Now.AddMinutes(1).IsExpired());
    }

    /// <summary>
    /// Checks whether the duration is added to the timestamp and not to the current time. This is the heartbeat
    /// and the certificate check interval of the service.
    /// </summary>
    [TestMethod]
    public void DateTimeOffsetIsExpiredOnlyAfterTheDurationHasPassed()
    {
        Assert.IsFalse(DateTimeOffset.Now.AddSeconds(-5).IsExpired(TimeSpan.FromSeconds(30)));
        Assert.IsTrue(DateTimeOffset.Now.AddSeconds(-45).IsExpired(TimeSpan.FromSeconds(30)));
    }

    /// <summary>
    /// Checks whether a null enumerable counts as empty.
    /// </summary>
    [TestMethod]
    public void IsEmptyOrNullReturnsTrueForNull()
    {
        List<DomainToCheck>? domainsToCheck = null;

        Assert.IsTrue(domainsToCheck.IsEmptyOrNull());
    }

    /// <summary>
    /// Checks whether an empty enumerable counts as empty. This is the check that rejects a configuration
    /// without any domain.
    /// </summary>
    [TestMethod]
    public void IsEmptyOrNullReturnsTrueForAnEmptyList()
    {
        Assert.IsTrue(new List<DomainToCheck>().IsEmptyOrNull());
    }

    /// <summary>
    /// Checks whether a filled enumerable does not count as empty.
    /// </summary>
    [TestMethod]
    public void IsEmptyOrNullReturnsFalseForAFilledList()
    {
        Assert.IsFalse(new List<DomainToCheck> { TestDataProvider.GetDomainToCheck() }.IsEmptyOrNull());
    }
}
