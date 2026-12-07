using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Legacy.Tests;

// Golden master: the printed quote for each scenario must match tests/Legacy.Tests/approved/<name>.txt exactly.
// On a mismatch the test writes <name>.received.txt next to it; review it, and only if the change is intended,
// replace the approved file with it.
[Collection("RentalPricer static state")]
public class GoldenMasterTests
{
    public static TheoryData<Scenario> Cases()
    {
        var data = new TheoryData<Scenario>();
        foreach (var s in Scenario.All()) data.Add(s);
        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Quote_matches_the_approved_output(Scenario s)
    {
        var actual = Run(s);

        var dir = ApprovedDir();
        Directory.CreateDirectory(dir);
        var approvedPath = Path.Combine(dir, s.Name + ".txt");
        var receivedPath = Path.Combine(dir, s.Name + ".received.txt");
        var approved = File.Exists(approvedPath) ? File.ReadAllText(approvedPath).ReplaceLineEndings("\n") : null;
        if (approved != actual)
        {
            File.WriteAllText(receivedPath, actual);
            Assert.Fail($"Output for '{s.Name}' differs from {approvedPath}. Received output written to {receivedPath}.");
        }
        if (File.Exists(receivedPath)) File.Delete(receivedPath);
    }

    // The quote number comes from a static counter, so it depends on test order: mask it.
    internal static string Run(Scenario s)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            var text = new RentalPricer().Quote(s.Tier, s.Items, s.Start, s.End, s.Returned, s.Coupon, s.Points,
                s.UsePoints, s.MemberSince, s.MemberExpires);
            return Regex.Replace(text, @"^Quote #\d+$", "Quote #N", RegexOptions.Multiline);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    private static string ApprovedDir([CallerFilePath] string thisFile = "") =>
        Path.Combine(Path.GetDirectoryName(thisFile)!, "approved");
}
