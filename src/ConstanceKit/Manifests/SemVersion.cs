using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace ConstanceKit.Manifests;

/// <summary>
/// A SemVer 2.0 version: <c>major.minor.patch</c> with optional pre-release and build metadata.
/// Comparison follows the SemVer 2.0 precedence rules; build metadata is ignored in comparisons.
/// </summary>
public readonly struct SemVersion : IEquatable<SemVersion>, IComparable<SemVersion>, IComparable
{
    private static readonly Regex FourPartPattern = new(@"^\s*v?(\d+)\.(\d+)\.(\d+)\.(\d+)\s*$", RegexOptions.CultureInvariant);
    private static readonly Regex TwoPartPattern = new(@"^\s*(\d+)\.(\d+)\s*$", RegexOptions.CultureInvariant);

    /// <summary>The version <c>0.0.0</c>.</summary>
    public static readonly SemVersion Zero = new(0, 0, 0);

    /// <summary>The major version component.</summary>
    public int Major { get; }

    /// <summary>The minor version component.</summary>
    public int Minor { get; }

    /// <summary>The patch version component.</summary>
    public int Patch { get; }

    /// <summary>The pre-release identifier, or null when absent.</summary>
    public string? PreRelease { get; }

    /// <summary>The build metadata, or null when absent. Ignored in comparisons.</summary>
    public string? BuildMetadata { get; }

    /// <summary>
    /// Creates a version. Components must be non-negative; empty pre-release and build metadata
    /// strings are normalized to null.
    /// </summary>
    /// <param name="major">Major component.</param>
    /// <param name="minor">Minor component.</param>
    /// <param name="patch">Patch component.</param>
    /// <param name="preRelease">Optional pre-release identifier.</param>
    /// <param name="buildMetadata">Optional build metadata.</param>
    public SemVersion(int major, int minor, int patch, string? preRelease = null, string? buildMetadata = null)
    {
        if (major < 0 || minor < 0 || patch < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(major), "Version components must be non-negative.");
        }
        Major = major;
        Minor = minor;
        Patch = patch;
        PreRelease = NormalizeOptional(preRelease);
        BuildMetadata = NormalizeOptional(buildMetadata);
    }

    /// <summary>
    /// Parses a strict SemVer 2.0 string (<c>major.minor.patch</c> with optional <c>-pre</c> and
    /// <c>+build</c>, an optional leading <c>v</c>). Returns false on any other input.
    /// </summary>
    public static bool TryParse(string? text, out SemVersion result)
    {
        result = Zero;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }
        text = text.Trim();
        if (text[0] is 'v' or 'V')
        {
            text = text[1..];
        }
        int plusIndex = text.IndexOf('+');
        string? build = null;
        if (plusIndex >= 0)
        {
            build = text[(plusIndex + 1)..];
            text = text[..plusIndex];
            if (build.Length == 0)
            {
                return false;
            }
        }
        int minusIndex = text.IndexOf('-');
        string? preRelease = null;
        if (minusIndex >= 0)
        {
            preRelease = text[(minusIndex + 1)..];
            text = text[..minusIndex];
            if (preRelease.Length == 0)
            {
                return false;
            }
        }
        string[] parts = text.Split('.');
        if (parts.Length != 3)
        {
            return false;
        }
        int major, minor = 0, patch = 0;
        if (!int.TryParse(parts[0], out major) || major < 0)
        {
            return false;
        }
        if (!int.TryParse(parts[1], out minor) || minor < 0)
        {
            return false;
        }
        if (!int.TryParse(parts[2], out patch) || patch < 0)
        {
            return false;
        }
        if (preRelease is not null && !IsValidDotSeparatedIdentifier(preRelease))
        {
            return false;
        }
        if (build is not null && !IsValidDotSeparatedIdentifier(build))
        {
            return false;
        }
        result = new SemVersion(major, minor, patch, preRelease, build);
        return true;
    }

    /// <summary>
    /// Parses a game version string such as the game's own <c>Application.version</c>. Tries strict
    /// SemVer first; then <c>a.b.c.d</c>, where the fourth part becomes build metadata (the game's
    /// <c>1.1.3.11845</c> normalizes to <c>1.1.3+11845</c>); then <c>a.b</c>, where the patch
    /// defaults to 0. Build metadata is ignored in comparisons.
    /// </summary>
    public static bool TryParseGameVersion(string? text, out SemVersion result)
    {
        result = Zero;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }
        if (TryParse(text, out result))
        {
            return true;
        }

        Match four = FourPartPattern.Match(text);
        if (four.Success
            && int.TryParse(four.Groups[1].Value, out int major)
            && int.TryParse(four.Groups[2].Value, out int minor)
            && int.TryParse(four.Groups[3].Value, out int patch))
        {
            result = new SemVersion(major, minor, patch, null, four.Groups[4].Value);
            return true;
        }

        Match two = TwoPartPattern.Match(text);
        if (two.Success
            && int.TryParse(two.Groups[1].Value, out major)
            && int.TryParse(two.Groups[2].Value, out minor))
        {
            result = new SemVersion(major, minor, 0);
            return true;
        }

        return false;
    }

    /// <summary>Parses a strict SemVer 2.0 string; throws <see cref="FormatException"/> on invalid input.</summary>
    public static SemVersion Parse(string text)
    {
        if (!TryParse(text, out var result))
        {
            throw new FormatException($"'{text}' is not a valid SemVer 2.0 version.");
        }
        return result;
    }

    /// <summary>
    /// SemVer precedence comparison (build metadata is ignored). Pre-release versions rank lower
    /// than their release counterpart.
    /// </summary>
    public int CompareTo(SemVersion other)
    {
        int result = Major.CompareTo(other.Major);
        if (result != 0)
        {
            return result;
        }
        result = Minor.CompareTo(other.Minor);
        if (result != 0)
        {
            return result;
        }
        result = Patch.CompareTo(other.Patch);
        if (result != 0)
        {
            return result;
        }
        return ComparePreRelease(PreRelease, other.PreRelease);
    }

    /// <summary>Compares with another <see cref="SemVersion"/>; throws on any other type.</summary>
    public int CompareTo(object? obj) => obj is SemVersion other ? CompareTo(other) : throw new ArgumentException($"Cannot compare a SemVersion with {obj?.GetType().Name}.", nameof(obj));

    /// <summary>SemVer precedence equality (build metadata is ignored).</summary>
    public bool Equals(SemVersion other) => CompareTo(other) == 0;

    /// <summary>True when <paramref name="obj"/> is a <see cref="SemVersion"/> equal by precedence.</summary>
    public override bool Equals(object? obj) => obj is SemVersion other && Equals(other);

    /// <summary>Hash code of the version components and pre-release identifier.</summary>
    public override int GetHashCode() => HashCode.Combine(Major, Minor, Patch, PreRelease, BuildMetadata);

    /// <summary>The canonical <c>major.minor.patch[-pre][+build]</c> rendering.</summary>
    public override string ToString()
    {
        var builder = new StringBuilder();
        builder.Append(Major).Append('.').Append(Minor).Append('.').Append(Patch);
        if (PreRelease is not null)
        {
            builder.Append('-').Append(PreRelease);
        }
        if (BuildMetadata is not null)
        {
            builder.Append('+').Append(BuildMetadata);
        }
        return builder.ToString();
    }

    /// <summary>Precedence equality operator.</summary>
    public static bool operator ==(SemVersion left, SemVersion right) => left.Equals(right);

    /// <summary>Precedence inequality operator.</summary>
    public static bool operator !=(SemVersion left, SemVersion right) => !left.Equals(right);

    /// <summary>Precedence less-than operator.</summary>
    public static bool operator <(SemVersion left, SemVersion right) => left.CompareTo(right) < 0;

    /// <summary>Precedence less-than-or-equal operator.</summary>
    public static bool operator <=(SemVersion left, SemVersion right) => left.CompareTo(right) <= 0;

    /// <summary>Precedence greater-than operator.</summary>
    public static bool operator >(SemVersion left, SemVersion right) => left.CompareTo(right) > 0;

    /// <summary>Precedence greater-than-or-equal operator.</summary>
    public static bool operator >=(SemVersion left, SemVersion right) => left.CompareTo(right) >= 0;

    private static int ComparePreRelease(string? left, string? right)
    {
        if (left is null && right is null)
        {
            return 0;
        }
        if (left is null)
        {
            return 1;
        }
        if (right is null)
        {
            return -1;
        }
        string[] leftParts = left.Split('.');
        string[] rightParts = right.Split('.');
        int shared = Math.Min(leftParts.Length, rightParts.Length);
        for (int i = 0; i < shared; i++)
        {
            int result = ComparePreReleaseIdentifier(leftParts[i], rightParts[i]);
            if (result != 0)
            {
                return result;
            }
        }
        return leftParts.Length.CompareTo(rightParts.Length);
    }

    private static int ComparePreReleaseIdentifier(string left, string right)
    {
        bool leftNumeric = int.TryParse(left, out var leftNumber);
        bool rightNumeric = int.TryParse(right, out var rightNumber);
        if (leftNumeric && rightNumeric)
        {
            return leftNumber.CompareTo(rightNumber);
        }
        if (leftNumeric)
        {
            return -1;
        }
        if (rightNumeric)
        {
            return 1;
        }
        return string.CompareOrdinal(left, right);
    }

    private static bool IsValidDotSeparatedIdentifier(string text)
    {
        foreach (string part in text.Split('.'))
        {
            if (part.Length == 0)
            {
                return false;
            }
            foreach (char c in part)
            {
                if (!char.IsLetterOrDigit(c) && c != '-')
                {
                    return false;
                }
            }
        }
        return true;
    }

    private static string? NormalizeOptional(string? value) => string.IsNullOrEmpty(value) ? null : value;
}
