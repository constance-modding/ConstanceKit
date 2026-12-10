using System;
using System.Collections.Generic;
using System.Linq;

namespace ConstanceKit.Manifests;

/// <summary>
/// A SemVer range in npm syntax: comparators (<c>&gt;=1.0.0</c>, <c>&lt;2.0.0</c>, <c>=1.2.3</c>,
/// exact <c>1.2.3</c>), caret (<c>^</c>) and tilde (<c>~</c>) ranges, x-ranges (<c>1.x</c>, <c>1.2</c>,
/// <c>*</c>), space-separated AND (<c>&gt;=1.0.0 &lt;2.0.0</c>) and <c>||</c> separated OR.
/// </summary>
public sealed class SemVersionRange : IEquatable<SemVersionRange>
{
    private readonly List<Comparator[]> _orClauses;

    private SemVersionRange(List<Comparator[]> orClauses) => _orClauses = orClauses;

    /// <summary>A range that matches every version.</summary>
    public static SemVersionRange Any { get; } = new(new List<Comparator[]> { Array.Empty<Comparator>() });

    /// <summary>True when this range matches every version (empty or <c>*</c>).</summary>
    public bool IsAny
    {
        get
        {
            foreach (Comparator[] clause in _orClauses)
            {
                if (clause.Length == 0)
                {
                    return true;
                }
                bool allAny = true;
                foreach (Comparator comparator in clause)
                {
                    if (!comparator.IsAny)
                    {
                        allAny = false;
                        break;
                    }
                }
                if (allAny)
                {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>
    /// Parses an npm-syntax range. Null, empty or whitespace text yields <see cref="Any"/>.
    /// </summary>
    /// <param name="text">The range text, e.g. <c>&gt;=1.0.0 &lt;2.0.0</c> or <c>^1.2 || ~2.0</c>.</param>
    /// <param name="result">The parsed range, or <see cref="Any"/> when <paramref name="text"/> is empty.</param>
    /// <returns>False when <paramref name="text"/> is not a valid range.</returns>
    public static bool TryParse(string? text, out SemVersionRange result)
    {
        result = Any;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        var orClauses = new List<Comparator[]>();
        foreach (string rawClause in text!.Split("||"))
        {
            string clause = rawClause.Trim();
            var comparators = new List<Comparator>();
            if (clause.Length > 0)
            {
                foreach (string token in clause.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (!TryParseComparator(token, out Comparator[] parsed))
                    {
                        return false;
                    }
                    comparators.AddRange(parsed);
                }
            }
            orClauses.Add(comparators.ToArray());
        }

        result = new SemVersionRange(orClauses);
        return true;
    }

    /// <summary>Parses an npm-syntax range, throwing on invalid input.</summary>
    /// <param name="text">The range text.</param>
    /// <exception cref="FormatException"><paramref name="text"/> is not a valid range.</exception>
    public static SemVersionRange Parse(string text)
    {
        if (!TryParse(text, out SemVersionRange result))
        {
            throw new FormatException($"'{text}' is not a valid SemVer range.");
        }
        return result;
    }

    /// <summary>True when <paramref name="version"/> satisfies this range.</summary>
    public bool Matches(SemVersion version)
    {
        foreach (Comparator[] clause in _orClauses)
        {
            if (clause.Length == 0)
            {
                return true;
            }

            bool allMatch = true;
            foreach (Comparator comparator in clause)
            {
                if (!comparator.Matches(version))
                {
                    allMatch = false;
                    break;
                }
            }
            if (allMatch)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Structural equality: same OR clauses with the same comparators.</summary>
    public bool Equals(SemVersionRange? other)
    {
        if (other is null || other._orClauses.Count != _orClauses.Count)
        {
            return false;
        }
        for (int i = 0; i < _orClauses.Count; i++)
        {
            if (other._orClauses[i].Length != _orClauses[i].Length)
            {
                return false;
            }
            for (int j = 0; j < _orClauses[i].Length; j++)
            {
                if (!other._orClauses[i][j].Equals(_orClauses[i][j]))
                {
                    return false;
                }
            }
        }
        return true;
    }

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is SemVersionRange other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => _orClauses.Count;

    /// <inheritdoc />
    public override string ToString() => string.Join(" || ", _orClauses.Select(clause =>
        clause.Length == 0 ? "*" : string.Join(" ", clause.Select(c => c.ToString()))));

    /// <summary>Structural equality.</summary>
    public static bool operator ==(SemVersionRange? left, SemVersionRange? right) => Equals(left, right);

    /// <summary>Structural inequality.</summary>
    public static bool operator !=(SemVersionRange? left, SemVersionRange? right) => !Equals(left, right);

    /// <summary>Parses a range from its text form, throwing on invalid input.</summary>
    public static implicit operator SemVersionRange(string text) => Parse(text);

    private static bool TryParseComparator(string token, out Comparator[] result)
    {
        result = Array.Empty<Comparator>();
        if (token.Length == 0)
        {
            return false;
        }

        if (token is "*" or "x" or "X")
        {
            result = new[] { new Comparator(ComparatorOp.Any, SemVersion.Zero) };
            return true;
        }

        char prefix = token[0];
        if (prefix is '^' or '~')
        {
            return TryParseExpandable(token, prefix, out result);
        }

        ComparatorOp op;
        string rest;
        if (token.StartsWith(">=", StringComparison.Ordinal))
        {
            op = ComparatorOp.GreaterThanOrEqual;
            rest = token[2..];
        }
        else if (token.StartsWith("<=", StringComparison.Ordinal))
        {
            op = ComparatorOp.LessThanOrEqual;
            rest = token[2..];
        }
        else if (token.StartsWith('>') || token.StartsWith('<'))
        {
            op = token[0] == '>' ? ComparatorOp.GreaterThan : ComparatorOp.LessThan;
            rest = token[1..];
        }
        else if (token.StartsWith('='))
        {
            op = ComparatorOp.Equal;
            rest = token[1..];
        }
        else
        {
            return TryParseBare(token, out result);
        }

        if (!SemVersion.TryParse(rest, out SemVersion version))
        {
            return false;
        }
        result = new[] { new Comparator(op, version) };
        return true;
    }

    private static bool TryParseBare(string token, out Comparator[] result)
    {
        result = Array.Empty<Comparator>();

        if (!TryParseParts(token, out VersionParts parts))
        {
            return false;
        }

        if (parts.ExplicitCount == 0)
        {
            result = new[] { new Comparator(ComparatorOp.Any, SemVersion.Zero) };
            return true;
        }

        if (parts.ExplicitCount == 3 && !parts.HasWildcard)
        {
            if (!SemVersion.TryParse(token, out SemVersion exact))
            {
                return false;
            }
            result = new[] { new Comparator(ComparatorOp.Equal, exact) };
            return true;
        }

        return TryBuildExpandable(parts, out result);
    }

    private static bool TryParseExpandable(string token, char prefix, out Comparator[] result)
    {
        result = Array.Empty<Comparator>();
        if (!TryParseParts(token[1..], out VersionParts parts))
        {
            return false;
        }
        if (parts.ExplicitCount == 0)
        {
            result = new[] { new Comparator(ComparatorOp.Any, SemVersion.Zero) };
            return true;
        }

        SemVersion lower = parts.ToVersion();
        SemVersion upper;
        if (prefix == '^')
        {
            if (parts.Major != 0)
            {
                upper = new SemVersion(parts.Major + 1, 0, 0);
            }
            else if (parts.Minor > 0)
            {
                upper = new SemVersion(0, parts.Minor + 1, 0);
            }
            else if (parts.Patch > 0)
            {
                upper = new SemVersion(0, 0, parts.Patch + 1);
            }
            else
            {
                upper = new SemVersion(0, 1, 0);
            }
        }
        else
        {
            upper = parts.Minor < 0
                ? new SemVersion(parts.Major + 1, 0, 0)
                : new SemVersion(parts.Major, parts.Minor + 1, 0);
        }

        result = new[]
        {
            new Comparator(ComparatorOp.GreaterThanOrEqual, lower),
            new Comparator(ComparatorOp.LessThan, upper),
        };
        return true;
    }

    private static bool TryBuildExpandable(VersionParts parts, out Comparator[] result)
    {
        result = Array.Empty<Comparator>();
        SemVersion lower = parts.ToVersion();
        SemVersion upper = parts.ExplicitCount switch
        {
            1 => new SemVersion(parts.Major + 1, 0, 0),
            2 => new SemVersion(parts.Major, parts.Minor + 1, 0),
            _ => new SemVersion(parts.Major, parts.Minor, parts.Patch + 1),
        };
        result = new[]
        {
            new Comparator(ComparatorOp.GreaterThanOrEqual, lower),
            new Comparator(ComparatorOp.LessThan, upper),
        };
        return true;
    }

    private static bool TryParseParts(string text, out VersionParts parts)
    {
        parts = default;
        text = text.Trim();
        if (text.Length == 0)
        {
            return false;
        }

        int dash = text.IndexOf('-');
        string core = dash >= 0 ? text[..dash] : text;
        string[] segments = core.Split('.');
        if (segments.Length is < 1 or > 3)
        {
            return false;
        }

        int major = 0;
        int minor = -1;
        int patch = -1;
        bool hasWildcard = false;
        int explicitCount = 0;

        for (int i = 0; i < segments.Length; i++)
        {
            string segment = segments[i];
            if (segment is "x" or "X" or "*")
            {
                hasWildcard = true;
                break;
            }
            if (!int.TryParse(segment, out int value) || value < 0)
            {
                return false;
            }

            switch (i)
            {
                case 0:
                    major = value;
                    break;
                case 1:
                    minor = value;
                    break;
                case 2:
                    patch = value;
                    break;
            }
            explicitCount = i + 1;
        }

        parts = new VersionParts(major, minor, patch, hasWildcard, explicitCount);
        return true;
    }

    private readonly struct VersionParts
    {
        public VersionParts(int major, int minor, int patch, bool hasWildcard, int explicitCount)
        {
            Major = major;
            Minor = minor;
            Patch = patch;
            HasWildcard = hasWildcard;
            ExplicitCount = explicitCount;
        }

        public int Major { get; }
        public int Minor { get; }
        public int Patch { get; }
        public bool HasWildcard { get; }
        public int ExplicitCount { get; }

        public SemVersion ToVersion() => new(Major, Minor < 0 ? 0 : Minor, Patch < 0 ? 0 : Patch);
    }

    private readonly struct Comparator : IEquatable<Comparator>
    {
        public Comparator(ComparatorOp op, SemVersion version)
        {
            Op = op;
            Version = version;
        }

        public ComparatorOp Op { get; }
        public SemVersion Version { get; }

        public bool IsAny => Op == ComparatorOp.Any;

        public bool Matches(SemVersion version)
        {
            if (Op == ComparatorOp.Any)
            {
                return true;
            }

            int comparison = version.CompareTo(Version);
            return Op switch
            {
                ComparatorOp.Equal => comparison == 0,
                ComparatorOp.GreaterThanOrEqual => comparison >= 0,
                ComparatorOp.GreaterThan => comparison > 0,
                ComparatorOp.LessThanOrEqual => comparison <= 0,
                ComparatorOp.LessThan => comparison < 0,
                _ => false,
            };
        }

        public bool Equals(Comparator other) => Op == other.Op && Version.Equals(other.Version);

        public override bool Equals(object? obj) => obj is Comparator other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Op, Version);

        public override string ToString() => Op switch
        {
            ComparatorOp.Any => "*",
            ComparatorOp.Equal => Version.ToString(),
            ComparatorOp.GreaterThanOrEqual => $">={Version}",
            ComparatorOp.GreaterThan => $">{Version}",
            ComparatorOp.LessThanOrEqual => $"<={Version}",
            ComparatorOp.LessThan => $"<{Version}",
            _ => Version.ToString(),
        };
    }

    private enum ComparatorOp
    {
        Any,
        Equal,
        GreaterThanOrEqual,
        GreaterThan,
        LessThanOrEqual,
        LessThan,
    }
}