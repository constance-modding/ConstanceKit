using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ConstanceKit.Manifests;

internal sealed class MiniJsonException : Exception
{
    public int Position { get; }

    public MiniJsonException(string message, int position)
        : base($"{message} (at position {position})")
    {
        Position = position;
    }
}

internal enum MiniJsonKind
{
    Null,
    Bool,
    Number,
    String,
    Array,
    Object,
}

internal sealed class MiniJsonValue
{
    private readonly List<string> _fieldOrder = new();
    private readonly Dictionary<string, MiniJsonValue> _fields = new(StringComparer.Ordinal);
    private readonly List<MiniJsonValue> _items = new();
    private readonly string? _text;
    private readonly double _number;
    private readonly bool _boolean;

    internal MiniJsonValue(MiniJsonKind kind)
    {
        Kind = kind;
    }

    private MiniJsonValue(MiniJsonKind kind, bool value)
        : this(kind)
    {
        _boolean = value;
    }

    private MiniJsonValue(MiniJsonKind kind, double value)
        : this(kind)
    {
        _number = value;
    }

    private MiniJsonValue(MiniJsonKind kind, string? value)
        : this(kind)
    {
        _text = value;
    }

    public MiniJsonKind Kind { get; }

    public bool IsNull => Kind == MiniJsonKind.Null;

    public IReadOnlyList<string> FieldNames => _fieldOrder;

    public IReadOnlyList<MiniJsonValue> Items => _items;

    public int Count => Kind == MiniJsonKind.Array ? _items.Count : _fields.Count;

    public MiniJsonValue? this[string name] => Kind == MiniJsonKind.Object && _fields.TryGetValue(name, out var value) ? value : null;

    public MiniJsonValue? this[int index] => Kind == MiniJsonKind.Array && index >= 0 && index < _items.Count ? _items[index] : null;

    public string? GetString(string name) => this[name] is { Kind: MiniJsonKind.String } value ? value._text : null;

    public bool TryGetString(string name, out string value)
    {
        if (this[name] is { Kind: MiniJsonKind.String } stringNode)
        {
            value = stringNode._text!;
            return true;
        }
        value = string.Empty;
        return false;
    }

    public double GetNumber(string name, double fallback = 0d) => this[name] is { Kind: MiniJsonKind.Number } value ? value._number : fallback;

    public bool GetBool(string name, bool fallback = false) => this[name] is { Kind: MiniJsonKind.Bool } value ? value._boolean : fallback;

    public string AsString() => Kind == MiniJsonKind.String ? _text ?? string.Empty : throw new InvalidOperationException($"Value is {Kind}, not a string.");

    public double AsNumber() => Kind == MiniJsonKind.Number ? _number : throw new InvalidOperationException($"Value is {Kind}, not a number.");

    public bool AsBoolean() => Kind == MiniJsonKind.Bool ? _boolean : throw new InvalidOperationException($"Value is {Kind}, not a bool.");

    public static MiniJsonValue Parse(string json) => new Parser(json).ParseDocument();

    internal static MiniJsonValue Null() => new(MiniJsonKind.Null);

    internal static MiniJsonValue Bool(bool value) => new(MiniJsonKind.Bool, value);

    internal static MiniJsonValue Number(double value) => new(MiniJsonKind.Number, value);

    internal static MiniJsonValue String(string value) => new(MiniJsonKind.String, value);

    internal void AddField(string name, MiniJsonValue value)
    {
        if (!_fields.ContainsKey(name))
        {
            _fieldOrder.Add(name);
        }
        _fields[name] = value;
    }

    internal void AddItem(MiniJsonValue value) => _items.Add(value);

    private sealed class Parser
    {
        private readonly string _json;
        private int _pos;

        internal Parser(string json)
        {
            _json = json ?? throw new ArgumentNullException(nameof(json));
        }

        internal MiniJsonValue ParseDocument()
        {
            SkipWhitespace();
            var value = ParseValue();
            SkipWhitespace();
            if (_pos != _json.Length)
            {
                throw Error("Unexpected trailing content");
            }
            return value;
        }

        private MiniJsonValue ParseValue()
        {
            SkipWhitespace();
            if (_pos >= _json.Length)
            {
                throw Error("Unexpected end of input");
            }
            char c = _json[_pos];
            switch (c)
            {
                case '{':
                    return ParseObject();
                case '[':
                    return ParseArray();
                case '"':
                    return MiniJsonValue.String(ParseString());
                case 't':
                    ExpectLiteral("true");
                    return MiniJsonValue.Bool(true);
                case 'f':
                    ExpectLiteral("false");
                    return MiniJsonValue.Bool(false);
                case 'n':
                    ExpectLiteral("null");
                    return MiniJsonValue.Null();
                default:
                    return ParseNumber();
            }
        }

        private MiniJsonValue ParseObject()
        {
            var start = _pos;
            _pos++;
            var result = new MiniJsonValue(MiniJsonKind.Object);
            SkipWhitespace();
            if (Peek() == '}')
            {
                _pos++;
                return result;
            }
            while (true)
            {
                SkipWhitespace();
                if (Peek() != '"')
                {
                    _pos = start;
                    throw Error("Expected a property name");
                }
                var name = ParseString();
                SkipWhitespace();
                if (Peek() != ':')
                {
                    _pos = start;
                    throw Error($"Expected ':' after property '{name}'");
                }
                _pos++;
                var value = ParseValue();
                result.AddField(name, value);
                SkipWhitespace();
                char c = Peek();
                if (c == ',')
                {
                    _pos++;
                    continue;
                }
                if (c == '}')
                {
                    _pos++;
                    return result;
                }
                _pos = start;
                throw Error("Expected ',' or '}' in object");
            }
        }

        private MiniJsonValue ParseArray()
        {
            var start = _pos;
            _pos++;
            var result = new MiniJsonValue(MiniJsonKind.Array);
            SkipWhitespace();
            if (Peek() == ']')
            {
                _pos++;
                return result;
            }
            while (true)
            {
                result.AddItem(ParseValue());
                SkipWhitespace();
                char c = Peek();
                if (c == ',')
                {
                    _pos++;
                    continue;
                }
                if (c == ']')
                {
                    _pos++;
                    return result;
                }
                _pos = start;
                throw Error("Expected ',' or ']' in array");
            }
        }

        private string ParseString()
        {
            _pos++;
            var builder = new StringBuilder();
            while (true)
            {
                if (_pos >= _json.Length)
                {
                    throw Error("Unterminated string");
                }
                char c = _json[_pos];
                if (c == '"')
                {
                    _pos++;
                    return builder.ToString();
                }
                if (c != '\\')
                {
                    builder.Append(c);
                    _pos++;
                    continue;
                }
                _pos++;
                if (_pos >= _json.Length)
                {
                    throw Error("Unterminated escape sequence");
                }
                char escape = _json[_pos];
                _pos++;
                switch (escape)
                {
                    case '"':
                    case '\\':
                    case '/':
                        builder.Append(escape);
                        break;
                    case 'b':
                        builder.Append('\b');
                        break;
                    case 'f':
                        builder.Append('\f');
                        break;
                    case 'n':
                        builder.Append('\n');
                        break;
                    case 'r':
                        builder.Append('\r');
                        break;
                    case 't':
                        builder.Append('\t');
                        break;
                    case 'u':
                        builder.Append(ParseUnicodeEscape());
                        break;
                    default:
                        throw Error($"Invalid escape sequence '\\{escape}'");
                }
            }
        }

        private string ParseUnicodeEscape()
        {
            if (_pos + 4 > _json.Length)
            {
                throw Error("Truncated \\u escape");
            }
            var hex = _json.Substring(_pos, 4);
            if (!ushort.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var codeUnit))
            {
                throw Error($"Invalid \\u escape '{hex}'");
            }
            _pos += 4;
            if (char.IsHighSurrogate((char)codeUnit) && _pos + 6 <= _json.Length
                && _json[_pos] == '\\' && _json[_pos + 1] == 'u'
                && ushort.TryParse(_json.Substring(_pos + 2, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var lowHex)
                && char.IsLowSurrogate((char)lowHex))
            {
                _pos += 6;
                return char.ConvertFromUtf32(char.ConvertToUtf32((char)codeUnit, (char)lowHex));
            }
            return ((char)codeUnit).ToString();
        }

        private MiniJsonValue ParseNumber()
        {
            var start = _pos;
            if (Peek() == '-' || Peek() == '+')
            {
                _pos++;
            }
            while (_pos < _json.Length && ((char.IsDigit(_json[_pos]) && _json[_pos] <= '9') || _json[_pos] is '.' or 'e' or 'E' or '+' or '-'))
            {
                _pos++;
            }
            var token = _json[start.._pos];
            if (token.Length == 0
                || !double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
            {
                _pos = start;
                throw Error("Invalid number");
            }
            return MiniJsonValue.Number(number);
        }

        private void ExpectLiteral(string literal)
        {
            if (_pos + literal.Length > _json.Length || string.CompareOrdinal(_json, _pos, literal, 0, literal.Length) != 0)
            {
                throw Error($"Expected '{literal}'");
            }
            _pos += literal.Length;
        }

        private char Peek() => _pos < _json.Length ? _json[_pos] : '\0';

        private void SkipWhitespace()
        {
            while (_pos < _json.Length && char.IsWhiteSpace(_json[_pos]))
            {
                _pos++;
            }
        }

        private MiniJsonException Error(string message) => new(message, _pos);
    }
}