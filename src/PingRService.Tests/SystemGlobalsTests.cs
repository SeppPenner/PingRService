// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SystemGlobalsTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="SystemGlobals" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace PingRService.Tests;

/// <summary>
/// A class to test the <see cref="SystemGlobals"/> class, which formats the numbers of the heartbeat line.
/// </summary>
[TestClass]
public class SystemGlobalsTests
{
    /// <summary>
    /// The culture that was active before the test.
    /// </summary>
    private CultureInfo originalCulture = CultureInfo.InvariantCulture;

    /// <summary>
    /// Pins the culture, because the formatting uses the current one.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this.originalCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    }

    /// <summary>
    /// Restores the culture of the test host.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        CultureInfo.CurrentCulture = this.originalCulture;
    }

    /// <summary>
    /// Checks whether small values are printed as plain bytes.
    /// </summary>
    [TestMethod]
    public void SmallValuesAreFormattedAsBytes()
    {
        Assert.AreEqual("0 bytes", SystemGlobals.GetValueWithUnitByteSize(0));
        Assert.AreEqual("512 bytes", SystemGlobals.GetValueWithUnitByteSize(512));
    }

    /// <summary>
    /// Checks the unit boundaries. The comparison is a greater than, so a value that is exactly one kilobyte is
    /// still printed in bytes and exactly one megabyte is still printed in kilobytes.
    /// </summary>
    [TestMethod]
    public void TheUnitBoundariesAreExclusive()
    {
        Assert.AreEqual("1024 bytes", SystemGlobals.GetValueWithUnitByteSize(1024));
        Assert.AreEqual("1024 kB", SystemGlobals.GetValueWithUnitByteSize(1024 * 1024));
        Assert.AreEqual("1024 MB", SystemGlobals.GetValueWithUnitByteSize(1024L * 1024 * 1024));
    }

    /// <summary>
    /// Checks whether the bigger units are used above their boundary and rounded to two decimals.
    /// </summary>
    [TestMethod]
    public void BiggerValuesAreFormattedWithTheMatchingUnit()
    {
        Assert.AreEqual("1.00 kB", SystemGlobals.GetValueWithUnitByteSize(1025));
        Assert.AreEqual("1.43 MB", SystemGlobals.GetValueWithUnitByteSize(1500000));
        Assert.AreEqual("2.00 GB", SystemGlobals.GetValueWithUnitByteSize(2147483649));
    }

    /// <summary>
    /// Checks whether the formatting follows the current culture. The heartbeat line therefore reads 1,43 MB on
    /// a German machine and 1.43 MB on an invariant one. Anything that parses the log has to expect both.
    /// </summary>
    [TestMethod]
    public void TheFormattingFollowsTheCurrentCulture()
    {
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");

        Assert.AreEqual("1,43 MB", SystemGlobals.GetValueWithUnitByteSize(1500000));
    }
}
