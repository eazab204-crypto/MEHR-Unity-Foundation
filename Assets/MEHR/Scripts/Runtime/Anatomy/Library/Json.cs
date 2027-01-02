using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MEHR.Core.Anatomy.Library
{
    /// <summary>
    /// What a JSON node holds. The metadata validator needs the distinction between a missing
    /// field and a field that is present but null, which Unity's JsonUtility cannot express, so
    /// the library reads its records with this small parser instead.
    /// </summary>
    public enum JsonKind
    {
        Null = 0,
        Bool = 1,
        Number = 2,
        String = 3,
        Array = 4,
        Object = 5
    }

    /// <summary>One JSON node, with the line and column it started at, for actionable errors.</summary>
    public sealed class JsonValue
    {
        public JsonKind kind;
        public bool boolValue;
        public double numberValue;
        public string stringValue;
        public List<JsonValue> items;
        public List<string> keys;
        public int line;
        public int column;

        public bool IsNull { get { return kind == JsonKind.Null; } }
        public bool IsObject { get { return kind == JsonKind.Object; } }
        public bool IsArray { get { return kind == JsonKind.Array; } }
        public bool IsString { get { return kind == JsonKind.String; } }
        public bool IsNumber { get { return kind == JsonKind.Number; } }
        public bool IsBool { get { return kind == JsonKind.Bool; } }

        public static JsonValue NewNull(int line, int column)
        {
            JsonValue value = new JsonValue();
            value.kind = JsonKind.Null;
            value.line = line;
            value.column = column;
            return value;
        }

        public static JsonValue NewObject(int line, int column)
        {
            JsonValue value = NewNull(line, column);
            value.kind = JsonKind.Object;
            value.items = new List<JsonValue>();
            value.keys = new List<string>();
            return value;
        }

        public static JsonValue NewArray(int line, int column)
        {
            JsonValue value = NewNull(line, column);
            value.kind = JsonKind.Array;
            value.items = new List<JsonValue>();
            return value;
        }

        public static JsonValue NewString(string text)
        {
            JsonValue value = NewNull(0, 0);
            value.kind = JsonKind.String;
            value.stringValue = text;
            return value;
        }

        public static JsonValue NewNumber(double number)
        {
            JsonValue value = NewNull(0, 0);
            value.kind = JsonKind.Number;
            value.numberValue = number;
            return value;
        }

        public static JsonValue NewBool(bool flag)
        {
            JsonValue value = NewNull(0, 0);
            value.kind = JsonKind.Bool;
            value.boolValue = flag;
            return value;
        }

        public void Add(string key, JsonValue value)
        {
            if (kind != JsonKind.Object)
            {
                throw new InvalidOperationException("Add(key, value) is only valid on an object node.");
            }

            keys.Add(key);
            items.Add(value);
        }

        public void Add(JsonValue value)
        {
            if (kind != JsonKind.Array)
            {
                throw new InvalidOperationException("Add(value) is only valid on an array node.");
            }

            items.Add(value);
        }

        /// <summary>Looks a member up by exact name. Returns false when the object has no such member.</summary>
        public bool TryGet(string key, out JsonValue value)
        {
            value = null;
            if (kind != JsonKind.Object || keys == null)
            {
                return false;
            }

            for (int i = 0; i < keys.Count; i++)
            {
                if (string.Equals(keys[i], key, StringComparison.Ordinal))
                {
                    value = items[i];
                    return true;
                }
            }

            return false;
        }

        /// <summary>A member that is present and not null. Absent and null both return false.</summary>
        public bool TryGetValue(string key, out JsonValue value)
        {
            return TryGet(key, out value) && value != null && value.kind != JsonKind.Null;
        }

        public int Count
        {
            get { return items == null ? 0 : items.Count; }
        }

        public JsonValue this[int index]
        {
            get { return items[index]; }
        }

        /// <summary>The node as text for reports, without inventing a value for null.</summary>
        public string AsReportText()
        {
            switch (kind)
            {
                case JsonKind.Null:
                    return "null";
                case JsonKind.Bool:
                    return boolValue ? "true" : "false";
                case JsonKind.Number:
                    return numberValue.ToString("R", CultureInfo.InvariantCulture);
                case JsonKind.String:
                    return stringValue == null ? "null" : stringValue;
                case JsonKind.Array:
                    return "array[" + Count + "]";
                case JsonKind.Object:
                    return "object{" + Count + "}";
                default:
                    return "unknown";
            }
        }
    }

    /// <summary>A malformed document, with the position that broke it.</summary>
    public sealed class JsonParseException : Exception
    {
        public readonly int line;
        public readonly int column;

        public JsonParseException(string message, int line, int column)
            : base(message + " (line " + line.ToString(CultureInfo.InvariantCulture)
                   + ", column " + column.ToString(CultureInfo.InvariantCulture) + ")")
        {
            this.line = line;
            this.column = column;
        }
    }

    /// <summary>
    /// Strict RFC 8259 reader. It rejects what a validator must reject rather than repairing it:
    /// trailing commas, comments, duplicate member names, unterminated strings and bare values.
    /// </summary>
    public static class JsonParser
    {
        public static JsonValue Parse(string text)
        {
            if (text == null)
            {
                throw new JsonParseException("the document is null", 1, 1);
            }

            Cursor cursor = new Cursor(text);
            cursor.SkipWhitespace();
            JsonValue root = ReadValue(cursor);
            cursor.SkipWhitespace();
            if (!cursor.AtEnd)
            {
                throw cursor.Error("unexpected content after the top-level value");
            }

            return root;
        }

        private sealed class Cursor
        {
            private readonly string text;
            private int index;
            private int line;
            private int column;

            public Cursor(string text)
            {
                this.text = text;
                this.index = 0;
                this.line = 1;
                this.column = 1;
            }

            public bool AtEnd { get { return index >= text.Length; } }
            public int Line { get { return line; } }
            public int Column { get { return column; } }

            public JsonParseException Error(string message)
            {
                return new JsonParseException(message, line, column);
            }

            public char Peek()
            {
                return index < text.Length ? text[index] : '\0';
            }

            public char Read()
            {
                char c = text[index];
                index++;
                if (c == '\n')
                {
                    line++;
                    column = 1;
                }
                else
                {
                    column++;
                }

                return c;
            }

            public void Expect(char expected)
            {
                if (AtEnd)
                {
                    throw Error("expected '" + expected + "' but the document ended");
                }

                char actual = Read();
                if (actual != expected)
                {
                    throw Error("expected '" + expected + "' but found '" + actual + "'");
                }
            }

            public void SkipWhitespace()
            {
                while (!AtEnd)
                {
                    char c = Peek();
                    if (c == ' ' || c == '\t' || c == '\r' || c == '\n')
                    {
                        Read();
                        continue;
                    }

                    return;
                }
            }
        }

        private static JsonValue ReadValue(Cursor cursor)
        {
            cursor.SkipWhitespace();
            if (cursor.AtEnd)
            {
                throw cursor.Error("expected a value but the document ended");
            }

            int line = cursor.Line;
            int column = cursor.Column;
            char c = cursor.Peek();

            if (c == '{')
            {
                return ReadObject(cursor, line, column);
            }

            if (c == '[')
            {
                return ReadArray(cursor, line, column);
            }

            if (c == '"')
            {
                JsonValue text = JsonValue.NewString(ReadString(cursor));
                text.line = line;
                text.column = column;
                return text;
            }

            if (c == 't' || c == 'f')
            {
                bool flag = ReadKeyword(cursor, c == 't' ? "true" : "false");
                JsonValue boolean = JsonValue.NewBool(flag);
                boolean.line = line;
                boolean.column = column;
                return boolean;
            }

            if (c == 'n')
            {
                ReadKeyword(cursor, "null");
                return JsonValue.NewNull(line, column);
            }

            if (c == '-' || (c >= '0' && c <= '9'))
            {
                JsonValue number = JsonValue.NewNumber(ReadNumber(cursor));
                number.line = line;
                number.column = column;
                return number;
            }

            throw cursor.Error("unexpected character '" + c + "'");
        }

        private static JsonValue ReadObject(Cursor cursor, int line, int column)
        {
            JsonValue node = JsonValue.NewObject(line, column);
            cursor.Expect('{');
            cursor.SkipWhitespace();
            if (cursor.Peek() == '}')
            {
                cursor.Read();
                return node;
            }

            while (true)
            {
                cursor.SkipWhitespace();
                if (cursor.Peek() != '"')
                {
                    throw cursor.Error("expected a member name in double quotes");
                }

                string key = ReadString(cursor);
                for (int i = 0; i < node.keys.Count; i++)
                {
                    if (string.Equals(node.keys[i], key, StringComparison.Ordinal))
                    {
                        throw cursor.Error("duplicate member name '" + key + "'");
                    }
                }

                cursor.SkipWhitespace();
                cursor.Expect(':');
                JsonValue member = ReadValue(cursor);
                node.Add(key, member);

                cursor.SkipWhitespace();
                char next = cursor.Peek();
                if (next == ',')
                {
                    cursor.Read();
                    continue;
                }

                if (next == '}')
                {
                    cursor.Read();
                    return node;
                }

                throw cursor.Error("expected ',' or '}' in the object");
            }
        }

        private static JsonValue ReadArray(Cursor cursor, int line, int column)
        {
            JsonValue node = JsonValue.NewArray(line, column);
            cursor.Expect('[');
            cursor.SkipWhitespace();
            if (cursor.Peek() == ']')
            {
                cursor.Read();
                return node;
            }

            while (true)
            {
                node.Add(ReadValue(cursor));
                cursor.SkipWhitespace();
                char next = cursor.Peek();
                if (next == ',')
                {
                    cursor.Read();
                    continue;
                }

                if (next == ']')
                {
                    cursor.Read();
                    return node;
                }

                throw cursor.Error("expected ',' or ']' in the array");
            }
        }

        private static bool ReadKeyword(Cursor cursor, string keyword)
        {
            for (int i = 0; i < keyword.Length; i++)
            {
                if (cursor.AtEnd || cursor.Read() != keyword[i])
                {
                    throw cursor.Error("expected '" + keyword + "'");
                }
            }

            return keyword == "true";
        }

        private static double ReadNumber(Cursor cursor)
        {
            StringBuilder builder = new StringBuilder();
            if (cursor.Peek() == '-')
            {
                builder.Append(cursor.Read());
            }

            if (cursor.Peek() == '0')
            {
                builder.Append(cursor.Read());
            }
            else if (cursor.Peek() >= '1' && cursor.Peek() <= '9')
            {
                while (!cursor.AtEnd && cursor.Peek() >= '0' && cursor.Peek() <= '9')
                {
                    builder.Append(cursor.Read());
                }
            }
            else
            {
                throw cursor.Error("expected a digit in the number");
            }

            if (!cursor.AtEnd && cursor.Peek() == '.')
            {
                builder.Append(cursor.Read());
                int digits = 0;
                while (!cursor.AtEnd && cursor.Peek() >= '0' && cursor.Peek() <= '9')
                {
                    builder.Append(cursor.Read());
                    digits++;
                }

                if (digits == 0)
                {
                    throw cursor.Error("expected a digit after the decimal point");
                }
            }

            if (!cursor.AtEnd && (cursor.Peek() == 'e' || cursor.Peek() == 'E'))
            {
                builder.Append(cursor.Read());
                if (!cursor.AtEnd && (cursor.Peek() == '+' || cursor.Peek() == '-'))
                {
                    builder.Append(cursor.Read());
                }

                int digits = 0;
                while (!cursor.AtEnd && cursor.Peek() >= '0' && cursor.Peek() <= '9')
                {
                    builder.Append(cursor.Read());
                    digits++;
                }

                if (digits == 0)
                {
                    throw cursor.Error("expected a digit in the exponent");
                }
            }

            double parsed;
            if (!double.TryParse(builder.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
            {
                throw cursor.Error("the number could not be read");
            }

            return parsed;
        }

        private static string ReadString(Cursor cursor)
        {
            cursor.Expect('"');
            StringBuilder builder = new StringBuilder();
            while (true)
            {
                if (cursor.AtEnd)
                {
                    throw cursor.Error("the string is not terminated");
                }

                char c = cursor.Read();
                if (c == '"')
                {
                    return builder.ToString();
                }

                if (c == '\\')
                {
                    if (cursor.AtEnd)
                    {
                        throw cursor.Error("the string ends inside an escape");
                    }

                    char escape = cursor.Read();
                    switch (escape)
                    {
                        case '"': builder.Append('"'); break;
                        case '\\': builder.Append('\\'); break;
                        case '/': builder.Append('/'); break;
                        case 'b': builder.Append('\b'); break;
                        case 'f': builder.Append('\f'); break;
                        case 'n': builder.Append('\n'); break;
                        case 'r': builder.Append('\r'); break;
                        case 't': builder.Append('\t'); break;
                        case 'u':
                            builder.Append(ReadUnicodeEscape(cursor));
                            break;
                        default:
                            throw cursor.Error("unknown escape '\\" + escape + "'");
                    }

                    continue;
                }

                if (c < ' ')
                {
                    throw cursor.Error("a control character appears inside a string");
                }

                builder.Append(c);
            }
        }

        private static char ReadUnicodeEscape(Cursor cursor)
        {
            int value = 0;
            for (int i = 0; i < 4; i++)
            {
                if (cursor.AtEnd)
                {
                    throw cursor.Error("the \\u escape is short");
                }

                char c = cursor.Read();
                int digit;
                if (c >= '0' && c <= '9')
                {
                    digit = c - '0';
                }
                else if (c >= 'a' && c <= 'f')
                {
                    digit = 10 + (c - 'a');
                }
                else if (c >= 'A' && c <= 'F')
                {
                    digit = 10 + (c - 'A');
                }
                else
                {
                    throw cursor.Error("the \\u escape is not hexadecimal");
                }

                value = (value * 16) + digit;
            }

            return (char)value;
        }
    }

    /// <summary>
    /// Deterministic writer: two-space indent, LF newlines, members in the order they were added.
    /// The generated index is compared across runs, so the byte output must not vary.
    /// </summary>
    public static class JsonWriter
    {
        public static string Write(JsonValue value)
        {
            StringBuilder builder = new StringBuilder();
            WriteValue(builder, value, 0);
            builder.Append('\n');
            return builder.ToString();
        }

        private static void WriteValue(StringBuilder builder, JsonValue value, int depth)
        {
            if (value == null)
            {
                builder.Append("null");
                return;
            }

            switch (value.kind)
            {
                case JsonKind.Null:
                    builder.Append("null");
                    return;
                case JsonKind.Bool:
                    builder.Append(value.boolValue ? "true" : "false");
                    return;
                case JsonKind.Number:
                    builder.Append(FormatNumber(value.numberValue));
                    return;
                case JsonKind.String:
                    WriteString(builder, value.stringValue);
                    return;
                case JsonKind.Array:
                    WriteArray(builder, value, depth);
                    return;
                case JsonKind.Object:
                    WriteObject(builder, value, depth);
                    return;
                default:
                    builder.Append("null");
                    return;
            }
        }

        private static string FormatNumber(double number)
        {
            if (Math.Abs(number - Math.Round(number)) < 0.0000001 && Math.Abs(number) < 1e15)
            {
                return ((long)Math.Round(number)).ToString(CultureInfo.InvariantCulture);
            }

            return number.ToString("R", CultureInfo.InvariantCulture);
        }

        private static void WriteArray(StringBuilder builder, JsonValue value, int depth)
        {
            if (value.Count == 0)
            {
                builder.Append("[]");
                return;
            }

            builder.Append("[\n");
            for (int i = 0; i < value.Count; i++)
            {
                Indent(builder, depth + 1);
                WriteValue(builder, value.items[i], depth + 1);
                if (i < value.Count - 1)
                {
                    builder.Append(',');
                }

                builder.Append('\n');
            }

            Indent(builder, depth);
            builder.Append(']');
        }

        private static void WriteObject(StringBuilder builder, JsonValue value, int depth)
        {
            if (value.Count == 0)
            {
                builder.Append("{}");
                return;
            }

            builder.Append("{\n");
            for (int i = 0; i < value.Count; i++)
            {
                Indent(builder, depth + 1);
                WriteString(builder, value.keys[i]);
                builder.Append(": ");
                WriteValue(builder, value.items[i], depth + 1);
                if (i < value.Count - 1)
                {
                    builder.Append(',');
                }

                builder.Append('\n');
            }

            Indent(builder, depth);
            builder.Append('}');
        }

        private static void Indent(StringBuilder builder, int depth)
        {
            for (int i = 0; i < depth; i++)
            {
                builder.Append("  ");
            }
        }

        private static void WriteString(StringBuilder builder, string text)
        {
            builder.Append('"');
            if (text != null)
            {
                for (int i = 0; i < text.Length; i++)
                {
                    char c = text[i];
                    switch (c)
                    {
                        case '"': builder.Append("\\\""); break;
                        case '\\': builder.Append("\\\\"); break;
                        case '\b': builder.Append("\\b"); break;
                        case '\f': builder.Append("\\f"); break;
                        case '\n': builder.Append("\\n"); break;
                        case '\r': builder.Append("\\r"); break;
                        case '\t': builder.Append("\\t"); break;
                        default:
                            if (c < ' ')
                            {
                                builder.Append("\\u");
                                builder.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                            }
                            else
                            {
                                builder.Append(c);
                            }

                            break;
                    }
                }
            }

            builder.Append('"');
        }
    }
}
