using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Stuff.Format
{
    [Flags]
    public enum StuffItemType
    {
        None,
        Append,
        Include
    }

    public class StuffItem
    {
        public readonly StuffFile File;
        public readonly StuffItemType Type;
        public readonly int LineNumber;
        public readonly string Key;
        public readonly string Value;
        public StuffItem Next;

        public StuffItem(StuffFile file, StuffItemType type, int line, string key, string value)
        {
            File = file;
            Type = type;
            LineNumber = line;
            Key = key;
            Value = value;
        }

        public override string ToString()
        {
            if (Next == null)
                return Value;

            var values = new List<string>();
            for (var item = this; item != null; item = item.Next)
                values.Add(item.Value);

            return string.Join("\n", values);
        }
    }

    public class StuffMap : Dictionary<string, StuffItem>
    {
        public readonly HashSet<string> Files = new HashSet<string>();

        public Dictionary<string, string> Flatten()
        {
            var map = new Dictionary<string, string>();
            foreach (var e in this)
                map[e.Key] = e.Value.ToString();

            return map;
        }
    }

    public class StuffFile : List<StuffItem>
    {
        public static readonly Dictionary<string, bool> DefaultConstants = new Dictionary<string, bool>
        {
            { "WINDOWS", PlatformDetection.IsWindows },
            { "WIN32", PlatformDetection.IsWindows },
            { "OSX", PlatformDetection.IsMac },
            { "DARWIN", PlatformDetection.IsMac },
            { "MAC", PlatformDetection.IsMac },
            { "LINUX", PlatformDetection.IsLinux },
            { "UNIX", !PlatformDetection.IsWindows },
            { "ARM", PlatformDetection.IsArm },
            { "X86", !PlatformDetection.IsArm && IntPtr.Size == 4 },
            { "X64", !PlatformDetection.IsArm && IntPtr.Size == 8 },
        };

        public static IEnumerable<string> DefaultDefines
        {
            get { return DefaultConstants.Where(x => x.Value).Select(x => x.Key); }
        }

        public static Dictionary<string, string> Load(string filename, StuffFlags flags = 0, IEnumerable<string> optionalDefines = null)
        {
            return Parse(filename, File.ReadAllText(filename), File.ReadAllText, flags, optionalDefines);
        }

        public static Dictionary<string, string> Parse(string filename, string stuff, Func<string, string> includeResolver = null, StuffFlags flags = 0, IEnumerable<string> optionalDefines = null)
        {
            var file = new StuffFile(
                filename,
                flags.HasFlag(StuffFlags.AcceptAll)
                    ? null
                    : new HashSet<string>(
                        (optionalDefines ?? DefaultDefines)
                            .Select(x => x.ToUpper())));

            file.Parse(stuff, flags.HasFlag(StuffFlags.Print));
            var result = file.Flatten(includeResolver).Flatten();

            // Workaround to avoid side-effect when StuffFlags.AcceptAll is set
            if (flags.HasFlag(StuffFlags.AcceptAll))
                foreach (var e in Parse(filename, stuff, includeResolver, 0, optionalDefines))
                    result[e.Key] = e.Value;

            if (flags.HasFlag(StuffFlags.Print))
                Console.WriteLine(result.StringifyStuff());

            return result;
        }

        public readonly string Filename;
        public readonly string ParentDirectory;
        public readonly HashSet<string> Defines;

        public StuffFile(string filename, HashSet<string> defines)
        {
            Filename = filename;
            ParentDirectory = Path.GetDirectoryName(filename);
            Defines = defines;
        }

        public void Parse(string stuff, bool printTokens = false)
        {
            var parser = new Parser(this, stuff);

            if (printTokens)
            {
                Console.WriteLine(string.Join(" ", Defines));
                foreach (var token in parser)
                    Console.WriteLine(
                        Filename.Relative() +
                        "(" + token.LineNumber + "." + token.LinePosition +
                        ") <" + token.Type + "> " + token);
            }

            Clear();
            parser.Parse();
        }

        public StuffMap Flatten(Func<string, string> includeResolver = null)
        {
            var map = new StuffMap();
            Flatten(map, this, includeResolver);
            return map;
        }

        static void Flatten(StuffMap map, StuffFile file, Func<string, string> includeResolver = null)
        {
            map.Files.Add(file.Filename);

            foreach (var item in file)
            {
                try
                {
                    switch (item.Type)
                    {
                        case StuffItemType.Include:
                        {
                            var filename = Path.GetFullPath(
                                            Path.Combine(file.ParentDirectory,
                                                item.Value.Replace('/', Path.DirectorySeparatorChar)));

                            if (map.Files.Contains(filename))
                                throw new InvalidOperationException("Circular include");
                            if (includeResolver == null)
                                throw new NotSupportedException("'include' is not supported because an 'includeResolver' was not provided");

                            var includeFile = new StuffFile(filename, file.Defines);
                            includeFile.Parse(includeResolver(filename));
                            Flatten(map, includeFile, includeResolver);
                            break;
                        }
                        case StuffItemType.Append:
                        {
                            StuffItem value;
                            if (map.TryGetValue(item.Key, out value))
                                value.Next = item;
                            else
                                map[item.Key] = item;
                            break;
                        }
                        default:
                            map[item.Key] = item;
                            break;
                    }
                }
                catch (Exception e)
                {
                    throw new FormatException(file.Filename.Relative() + "(" + item.LineNumber + "): " + e.Message, e);
                }
            }
        }

        public void Add(string key, string value, int lineNumber, StuffItemType type)
        {
            Add(new StuffItem(this, type, lineNumber, key, value));
        }

        public override int GetHashCode()
        {
            return Filename.GetHashCode();
        }

        public override bool Equals(object o)
        {
            return Filename == (o ?? "").ToString();
        }

        public override string ToString()
        {
            return Filename;
        }
    }

    class Parser : List<Token>
    {
        readonly StuffFile _file;
        readonly bool _unexpectedEof;
        int _index;

        internal Parser(StuffFile file, string stuff)
        {
            _file = file;
            Lexer.Tokenize(stuff, this, out _unexpectedEof);
        }

        internal void Parse()
        {
            var isObject = TryParse('{');
            ParseRoot(true, "");

            if (isObject)
                Parse('}', "Expected '}' to end object");
            if (!IsEndOfFile)
                throw SyntaxError(Peek(), "Expected string or 'if'");
            if (_unexpectedEof)
                throw SyntaxError(Peek(), "Unexpected <EOF>");
        }

        void ParseRoot(bool cond, string prefix)
        {
            while (_index < Count)
                if (!TryParseKeyValues(cond, prefix) &&
                    !TryParseIfElse(cond, prefix) &&
                    !TryParseInclude(cond, prefix))
                    break;
        }

        bool TryParseKeyValues(bool cond, string prefix)
        {
            for (; ; )
            {
                Token token;
                if (!TryParse(TokenType.String, out token))
                    return false;

                var key = prefix + token.String;
                var type = StuffItemType.None;

                if (TryParse(TokenType.Append, out token))
                    type = StuffItemType.Append;
                else
                    Parse(':', "Expected ':' or '+=' after key");

                if (type == StuffItemType.None && TryParse('{'))
                {
                    ParseRoot(cond, key + ".");
                    Parse('}', "Expected '}' to end object");
                }
                else
                {
                    var line = Peek().LineNumber;
                    var value = ParseValue();

                    if (!TryParseSameLineIf() || ParseExpression())
                        _file.Add(key, value, line, type);
                }

                // Newline, comma or right curly brace
                if (!TryParse(',') && Peek().Punctuation != '}')
                    ParseEndOfLine("Expected newline or ',' to end key/value");
            }
        }

        bool TryParseIfElse(bool parentCond, string prefix)
        {
            Token token;
            if (!TryParse(TokenType.If, out token))
                return false;

            var cond = ParseExpression();
            Parse('{', "Expected '{' after if EXPRESSION");
            ParseRoot(parentCond && cond || _file.Defines == null, prefix);
            Parse('}', "Expected '}' to end if block");

            if (TryParse(TokenType.Else, out token))
            {
                if (TryParseIfElse(parentCond && !cond, prefix))
                    return true;

                Parse('{', "Expected '{' after else");
                ParseRoot(parentCond && !cond || _file.Defines == null, prefix);
                Parse('}', "Expected '}' to end else block");
            }

            return true;
        }

        bool TryParseInclude(bool parentCond, string prefix)
        {
            Token token;
            if (!TryParse(TokenType.Include, out token))
                return false;

            if (!string.IsNullOrEmpty(prefix))
                throw SyntaxError(token, "Include not supported in object");

            if (!TryParse(TokenType.String, out token))
                throw SyntaxError(token, "Expected a filename to include");

            if (parentCond || _file.Defines == null)
                _file.Add(null, token.String, token.LineNumber, StuffItemType.Include);

            ParseEndOfLine("Expected newline to end include");
            return true;
        }

        enum Precedence
        {
            Or = 1,
            And,
            Not
        }

        bool ParseExpression(Precedence prec = 0)
        {
            var result = ParsePrimary();

            for (; ; )
            {
                switch (Peek().Type)
                {
                    case TokenType.And:
                        if (prec > Precedence.And)
                            return result;
                        Read();
                        result = ParseExpression(Precedence.And) && result;
                        continue;
                    case TokenType.Or:
                        if (prec > Precedence.Or)
                            return result;
                        Read();
                        result = ParseExpression(Precedence.Or) || result;
                        continue;
                }

                return result;
            }
        }

        bool ParsePrimary()
        {
            var token = Read();

            switch (token.Type)
            {
                case TokenType.String:
                {
                    if (!token.String.IsIdentifier())
                        throw SyntaxError(token, "Expected identifier");

                    return _file.Defines == null || _file.Defines.Contains(token.String.ToUpper());
                }
                case TokenType.Punctuation:
                {
                    switch (token.Punctuation)
                    {
                        case '!':
                            return !ParseExpression(Precedence.Not);
                        case '(':
                        {
                            var result = ParseExpression();
                            Parse(')', "Expected ')' to end sub expression");
                            return result;
                        }
                    }
                    break;
                }
            }

            throw SyntaxError(token, "Expected conditional expression");
        }

        string ParseValue()
        {
            string result;
            if (TryParseValue(out result))
                return result;

            throw SyntaxError(Peek(), "Expected string or '[' to specify value");
        }

        bool TryParseValue(out string result)
        {
            Token token;
            if (TryParse(TokenType.String, out token))
            {
                result = token.String;
                return true;
            }
            else if (TryParse(TokenType.Null, out token))
            {
                result = null;
                return true;
            }
            else if (TryParse('['))
            {
                var items = new List<string>();
                while (TryParseValue(out result))
                {
                    if (!TryParseSameLineIf() || ParseExpression())
                        items.Add(result);
                    // Optional comma in arrays
                    TryParse(',');
                }

                Parse(']', "Expected ']' to end array");
                result = string.Join("\n", items);
                return true;
            }

            result = null;
            return false;
        }

        void Parse(char p, string error)
        {
            if (!TryParse(p))
                throw SyntaxError(Peek(), error);
        }

        bool TryParse(char p)
        {
            var token = Peek();
            if (token.Punctuation != p)
                return false;

            _index++;
            return true;
        }

        bool TryParse(TokenType type, out Token token)
        {
            token = Peek();
            if (token.Type != type)
                return false;

            _index++;
            return true;
        }

        bool TryParseSameLineIf()
        {
            Token token;
            return !IsEndOfFile &&
                this[_index].LineNumber == this[_index - 1].LineNumber &&
                TryParse(TokenType.If, out token);
        }

        void ParseEndOfLine(string error)
        {
            if (!IsEndOfFile && this[_index].LineNumber <= this[_index - 1].LineNumber)
                throw SyntaxError(this[_index], error);
        }

        bool IsEndOfFile
        {
            get { return _index >= Count; }
        }

        Token Peek()
        {
            return _index < Count
                ? this[_index]
                : Read();
        }

        Token Read()
        {
            if (_index < Count)
                return this[_index++];

            return new Token(_index > 0 ? this[_index - 1].LineNumber + 1 : 1, 1)
            {
                Type = 0,
                String = "<EOF>",
                Punctuation = '\0'
            };
        }

        FormatException SyntaxError(Token token, string message)
        {
            return new FormatException(_file.Filename.Relative() + "(" + token.LineNumber + "." + token.LinePosition + "): " + message + " (" + token + ")");
        }
    }
}
