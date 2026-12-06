using System.Text;
using System.Text.RegularExpressions;

namespace DurtyCarsTool.Core.Services;

public static partial class NameUtils
{
    private static readonly string[] BikeTokens =
    {
        "bike", "moto", "bati", "akuma", "sanchez", "ruffian", "pcj", "vader",
        "faggio", "nemesis", "hexer", "daemon", "bagger", "lectro", "manchez",
        "bf400", "enduro", "shotaro", "oppressor", "deathbike", "double",
        "carbonrs", "cliffhanger", "hakuchou", "innovation", "nightblade",
        "ratbike", "sovereign", "stryder", "wolfsbane", "zombie", "chimera",
        "avarus", "esskey", "defiler", "diablous", "fcr", "gargoyle", "sanctus",
        "vindicator", "vortex"
    };

    [GeneratedRegex("^[a-z0-9_]{1,32}$")]
    private static partial Regex SpawnCodeRegex();

    [GeneratedRegex("^[A-Za-z0-9_-]{1,64}$")]
    private static partial Regex ResourceNameRegex();

    public static string SanitizeSpawnCode(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var lowered = input.Trim().ToLowerInvariant().Replace(' ', '_');
        var builder = new StringBuilder(lowered.Length);
        var lastUnderscore = false;

        foreach (var c in lowered)
        {
            var valid = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_';
            if (!valid)
            {
                continue;
            }

            if (c == '_')
            {
                if (lastUnderscore || builder.Length == 0)
                {
                    continue;
                }

                lastUnderscore = true;
            }
            else
            {
                lastUnderscore = false;
            }

            builder.Append(c);
        }

        return builder.ToString().TrimEnd('_');
    }

    public static string SanitizeResourceName(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var trimmed = input.Trim().Replace(' ', '_');
        var builder = new StringBuilder(trimmed.Length);
        foreach (var c in trimmed)
        {
            var valid = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')
                || (c >= '0' && c <= '9') || c == '_' || c == '-';
            if (valid)
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }

    public static bool IsValidSpawnCode(string? value) =>
        !string.IsNullOrWhiteSpace(value) && SpawnCodeRegex().IsMatch(value);

    public static bool IsValidResourceName(string? value) =>
        !string.IsNullOrWhiteSpace(value) && ResourceNameRegex().IsMatch(value);

    public static string Humanize(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return "Vehículo";
        }

        var words = code.Replace('-', '_').Replace('+', '_')
            .Split('_', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var builder = new StringBuilder();
        foreach (var word in words)
        {
            if (builder.Length > 0)
            {
                builder.Append(' ');
            }

            builder.Append(char.ToUpperInvariant(word[0]));
            if (word.Length > 1)
            {
                builder.Append(word[1..]);
            }
        }

        return builder.Length == 0 ? code : builder.ToString();
    }

    public static string GxtKey(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return "DURTY";
        }

        var builder = new StringBuilder();
        foreach (var c in input.Trim().ToUpperInvariant())
        {
            if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_')
            {
                builder.Append(c);
            }
        }

        return builder.Length == 0 ? "DURTY" : builder.ToString();
    }

    public static string EscapeXml(string? value) =>
        System.Security.SecurityElement.Escape(value ?? string.Empty) ?? string.Empty;

    public static string EscapeLua(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\r", string.Empty).Replace("\n", "\\n");
    }

    public static string DefaultAudioForType(string vehicleType, string? spawnCode = null)
    {
        var code = spawnCode?.ToLowerInvariant() ?? string.Empty;

        if (vehicleType == "VEHICLE_TYPE_BIKE")
        {
            if (IsPoliceBike(code))
            {
                return "POLICEB";
            }

            if (IsDirtBike(code))
            {
                return "BF400";
            }

            if (IsScooter(code))
            {
                return "FAGGIO";
            }

            return "BATI";
        }

        if (vehicleType == "VEHICLE_TYPE_CAR")
        {
            if (code.Contains("police", StringComparison.Ordinal))
            {
                return "POLICE";
            }

            if (code.Contains("ambulance", StringComparison.Ordinal))
            {
                return "AMBULANCE";
            }

            if (code.Contains("fire", StringComparison.Ordinal))
            {
                return "FIRETRUK";
            }

            if (code.Contains("taxi", StringComparison.Ordinal))
            {
                return "TAXI";
            }

            if (code.Contains("bus", StringComparison.Ordinal))
            {
                return "BUS";
            }
        }

        return vehicleType switch
        {
            "VEHICLE_TYPE_BICYCLE" => "BMX",
            "VEHICLE_TYPE_QUADBIKE" => "BLAZER",
            "VEHICLE_TYPE_BOAT" => "DINGHY",
            "VEHICLE_TYPE_HELI" => "MAVERICK",
            "VEHICLE_TYPE_PLANE" => "DODO",
            "VEHICLE_TYPE_TRAIN" => "FREIGHT",
            "VEHICLE_TYPE_SUBMARINE" => "SUBMERSIBLE",
            "VEHICLE_TYPE_BLIMP" => "BLIMP",
            "VEHICLE_TYPE_AUTOGYRO" => "MAVERICK",
            "VEHICLE_TYPE_TRAILER" => "TRAILER",
            _ => "ADDER"
        };
    }

    public static string DefaultLayoutForType(string vehicleType, string? spawnCode = null)
    {
        if (vehicleType != "VEHICLE_TYPE_BIKE")
        {
            return "LAYOUT_STANDARD";
        }

        if (IsDirtBike(spawnCode))
        {
            return "LAYOUT_BIKE_DIRT";
        }

        return IsScooter(spawnCode) ? "LAYOUT_BIKE_SCOOTER" : "LAYOUT_BIKE_SPORT";
    }

    public static bool IsDirtBike(string? spawnCode)
    {
        var code = spawnCode?.ToLowerInvariant() ?? string.Empty;
        return ContainsAny(code, "dirt", "enduro", "sanchez", "bf400", "manchez", "policeb2",
            "yz450", "crf450", "rmz450", "kx450", "motocross", "exc");
    }

    public static bool IsScooter(string? spawnCode)
    {
        var code = spawnCode?.ToLowerInvariant() ?? string.Empty;
        return ContainsAny(code, "faggio", "scooter", "vespa", "moped");
    }

    public static bool IsPoliceBike(string? spawnCode)
    {
        var code = spawnCode?.ToLowerInvariant() ?? string.Empty;
        if (code.Contains("policebike", StringComparison.Ordinal))
        {
            return true;
        }

        const string prefix = "policeb";
        if (!code.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var suffix = code[prefix.Length..];
        return suffix.Length == 0 || suffix.All(char.IsDigit);
    }

    public static string DefaultClassForType(string vehicleType) => vehicleType switch
    {
        "VEHICLE_TYPE_BIKE" => "VC_MOTORCYCLE",
        "VEHICLE_TYPE_BICYCLE" => "VC_CYCLE",
        "VEHICLE_TYPE_BOAT" => "VC_BOAT",
        "VEHICLE_TYPE_HELI" => "VC_HELICOPTER",
        "VEHICLE_TYPE_PLANE" => "VC_PLANE",
        "VEHICLE_TYPE_TRAIN" => "VC_TRAIN",
        "VEHICLE_TYPE_QUADBIKE" => "VC_OFF_ROAD",
        "VEHICLE_TYPE_TRAILER" => "VC_TRAILER",
        "VEHICLE_TYPE_SUBMARINE" => "VC_BOAT",
        _ => "VC_SPORT"
    };

    public static string GuessVehicleType(string spawnCode)
    {
        var code = spawnCode.ToLowerInvariant();
        if (ContainsAny(code, "bicycle", "bmx", "tribike", "fixter", "scorcher"))
        {
            return "VEHICLE_TYPE_BICYCLE";
        }

        if (ContainsAny(code, "quadbike", "quad", "blazer"))
        {
            return "VEHICLE_TYPE_QUADBIKE";
        }

        if (IsPoliceBike(code) || ContainsAny(code, BikeTokens))
        {
            return "VEHICLE_TYPE_BIKE";
        }

        if (ContainsAny(code, "boat", "dinghy", "jetmax", "marquis", "speeder", "toro", "tug"))
        {
            return "VEHICLE_TYPE_BOAT";
        }

        if (ContainsAny(code, "heli", "copter", "maverick", "buzzard", "polmav"))
        {
            return "VEHICLE_TYPE_HELI";
        }

        if (ContainsAny(code, "plane", "jet", "dodo", "luxor", "shamal", "titan"))
        {
            return "VEHICLE_TYPE_PLANE";
        }

        return "VEHICLE_TYPE_CAR";
    }

    public static string GuessVehicleClass(string spawnCode, string vehicleType)
    {
        var code = spawnCode.ToLowerInvariant();
        if (ContainsAny(code, "police", "sheriff", "fbi", "swat", "ems", "ambulance", "fire", "lspd", "bcso", "sasp"))
        {
            return "VC_EMERGENCY";
        }

        if (code.Contains("taxi", StringComparison.Ordinal))
        {
            return "VC_SERVICE";
        }

        if (ContainsAny(code, "truck", "phantom", "hauler", "packer"))
        {
            return "VC_COMMERCIAL";
        }

        if (code.Contains("van", StringComparison.Ordinal))
        {
            return "VC_VAN";
        }

        return DefaultClassForType(vehicleType);
    }

    private static bool ContainsAny(string value, params string[] needles) =>
        needles.Any(n => value.Contains(n, StringComparison.Ordinal));
}
