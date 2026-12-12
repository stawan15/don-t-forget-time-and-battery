using System;
using DontForgetTimeAndBattery.Battery;

namespace BatteryProbe;

/// <summary>Quick manual check for the battery readers and the macOS parsers.
/// Run with: dotnet run --project tools/BatteryProbe</summary>
internal static class Program
{
    private static int _failures;

    private static void Main()
    {
        Console.WriteLine($"Platform: {Environment.OSVersion} / {System.Runtime.InteropServices.RuntimeInformation.OSDescription}");

        IBatteryReader reader = BatteryReaderFactory.Create();
        Console.WriteLine($"Reader:   {reader.PlatformId}");

        BatteryStatus status = reader.Read();
        Console.WriteLine(
            $"Live:     known={status.IsKnown}, hasBattery={status.HasBattery}, " +
            $"percent={status.Percent?.ToString() ?? "null"}, charging={status.IsCharging}, source={status.Source}"
        );
        Console.WriteLine();

        const string discharging =
            "Now drawing from 'Battery Power'\n" +
            " -InternalBattery-0 (id=4653155)\t85%; discharging; 4:12 remaining present: true\n";
        const string charging =
            "Now drawing from 'AC Power'\n" +
            " -InternalBattery-0 (id=4653155)\t42%; charging; (no estimate) present: true\n";
        const string charged =
            "Now drawing from 'AC Power'\n" +
            " -InternalBattery-0 (id=4653155)\t100%; charged; 0:00 remaining present: true\n";
        const string finishing =
            "Now drawing from 'AC Power'\n" +
            " -InternalBattery-0 (id=4653155)\t99%; finishing charge; 0:05 remaining present: true\n";
        const string desktop = "Now drawing from 'AC Power'\n";

        const string ioreg =
            "    | |   {\n" +
            "    | |     \"AppleRawMaxCapacity\" = 5000\n" +
            "    | |     \"CurrentCapacity\" = 3750\n" +
            "    | |     \"IsCharging\" = No\n" +
            "    | |     \"ExternalConnected\" = No\n" +
            "    | |   }\n";

        const string ioregPercentScale =
            "    | |   {\n" +
            "    | |     \"MaxCapacity\" = 100\n" +
            "    | |     \"CurrentCapacity\" = 87\n" +
            "    | |     \"IsCharging\" = Yes\n" +
            "    | |     \"ExternalConnected\" = Yes\n" +
            "    | |   }\n";

        Check("pmset discharging", MacBatteryReader.TryParsePmset(discharging, out BatteryStatus s1)
            && s1.Percent == 85 && !s1.IsCharging && s1.Source == PowerSource.Battery && s1.HasBattery);
        Check("pmset charging", MacBatteryReader.TryParsePmset(charging, out BatteryStatus s2)
            && s2.Percent == 42 && s2.IsCharging && s2.Source == PowerSource.Ac);
        Check("pmset charged", MacBatteryReader.TryParsePmset(charged, out BatteryStatus s3)
            && s3.Percent == 100 && s3.IsCharging);
        Check("pmset finishing charge", MacBatteryReader.TryParsePmset(finishing, out BatteryStatus s4)
            && s4.Percent == 99 && s4.IsCharging);
        Check("pmset desktop (no battery)", !MacBatteryReader.TryParsePmset(desktop, out _));
        Check("pmset empty output", !MacBatteryReader.TryParsePmset("", out _));

        Check("ioreg mAh", MacBatteryReader.TryParseIoreg(ioreg, out BatteryStatus i1)
            && i1.Percent == 75 && !i1.IsCharging && i1.Source == PowerSource.Battery);
        Check("ioreg percentage scale", MacBatteryReader.TryParseIoreg(ioregPercentScale, out BatteryStatus i2)
            && i2.Percent == 87 && i2.IsCharging && i2.Source == PowerSource.Ac);

        Console.WriteLine(_failures == 0 ? "All parser checks passed." : $"{_failures} check(s) FAILED.");
        Environment.ExitCode = _failures == 0 ? 0 : 1;
    }

    private static void Check(string name, bool condition)
    {
        Console.WriteLine($"  [{(condition ? "PASS" : "FAIL")}] {name}");
        if (!condition)
            _failures++;
    }
}
