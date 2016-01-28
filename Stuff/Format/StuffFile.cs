using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Stuff.Format
{
    public class StuffFile : Dictionary<string, string>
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
            return Parse(filename, File.ReadAllText(filename), flags, optionalDefines);
        }

        public static Dictionary<string, string> Parse(string filename, string stuff, StuffFlags flags = 0, IEnumerable<string> optionalDefines = null)
        {
            var result = new StuffFile(filename, stuff,
                flags.HasFlag(StuffFlags.AcceptAll)
                    ? null
                    : optionalDefines ?? DefaultDefines);

            if (flags.HasFlag(StuffFlags.Print))
                result.PrintTokens();

            result.Parse();

            // Workaround to avoid side-effect when StuffFlags.AcceptAll is set
            if (flags.HasFlag(StuffFlags.AcceptAll))
                foreach (var e in Parse(filename, stuff, 0, optionalDefines ?? DefaultConstants.Where(x => x.Value).Select(x => x.Key)))
                    result[e.Key] = e.Value;

            if (flags.HasFlag(StuffFlags.Print))
                result.PrintResult();

            return result;
        }

        readonly string _filename;
        readonly List<Token> _tokens;
        readonly HashSet<string> _vars;
        readonly bool _unexpectedEof;
        int _index;

        StuffFile(string filename, string stuff, IEnumerable<string> vars)
        {
            _filename = filename;
            _tokens = Lexer.Tokenize(stuff, out _unexpectedEof);
            _vars = vars != null
                ? new HashSet<string>(vars.Select(x => x.ToUpper()))
                : null;
        }

        void PrintTokens()
        {
            Console.WriteLine(string.Join(" ", _vars));

            foreach (var token in _tokens)
                Console.WriteLine(_filename + "(" + token.LineNumber + "." + token.LinePosition + ") <" + token.Type + "> " + token);
        }

        void PrintResult()
        {
            Console.WriteLine(this.StringifyStuff());
        }

        void Parse()
        {
            var isObject = TryParse('{');

            ParseRoot(true);

            if (isObject)
                Parse('}', "Expected '}' to end object");

            if (!IsEndOfFile)
                throw SyntaxError(Peek(), "Expected string or 'if'");

            if (_unexpectedEof)
                throw SyntaxError(Peek(), "Unexpected <EOF>");
        }

        void ParseRoot(bool cond)
        {
            while (_index < _tokens.Count)
                if (!TryParseKeyValues(cond) &&
                    !TryParseIfElse(cond))
                    break;
        }

        bool TryParseKeyValues(bool cond)
        {
            for (; ; )
            {
                Token token;
                if (!TryParse(TokenType.String, out token))
                    return false;

                var key = token.String;
                Parse(':', "Expected ':' after key");

                var value = ParseValue();
                if (!TryParseSameLineIf() || ParseExpression())
                    this[key] = value;

                // Newline, comma or right curly brace
                if (!TryParse(',') && Peek().Punctuation != '}')
                    ParseEndOfLine("Expected newline or ',' to end key/value");
            }
        }

        bool TryParseIfElse(bool parentCond)
        {
            Token token;
            if (!TryParse(TokenType.If, out token))
                return false;

            var cond = ParseExpression();
            Parse('{', "Expected '{' after if EXPRESSION");
            ParseRoot(parentCond && cond || _vars == null);
            Parse('}', "Expected '}' to end if block");

            if (TryParse(TokenType.Else, out token))
            {
                if (TryParseIfElse(parentCond && !cond))
                    return true;

                Parse('{', "Expected '{' after else");
                ParseRoot(parentCond && !cond || _vars == null);
                Parse('}', "Expected '}' to end else block");
            }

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
                    if (!IsIdentifier(token.String))
                        throw SyntaxError(token, "Expected identifier");

                    return _vars == null || _vars.Contains(token.String.ToUpper());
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

        static bool IsIdentifier(string s)
        {
            if (string.IsNullOrEmpty(s) || char.IsNumber(s[0]))
                return false;

            foreach (var c in s)
                if (!char.IsLetterOrDigit(c) && c != '_')
                    return false;

            return true;
        }

        bool TryParseSameLineIf()
        {
            Token token;
            return !IsEndOfFile &&
                _tokens[_index].LineNumber == _tokens[_index - 1].LineNumber &&
                TryParse(TokenType.If, out token);
        }

        void ParseEndOfLine(string error)
        {
            if (!IsEndOfFile && _tokens[_index].LineNumber <= _tokens[_index - 1].LineNumber)
                throw SyntaxError(_tokens[_index], error);
        }

        bool IsEndOfFile
        {
            get { return _index >= _tokens.Count; }
        }

        Token Peek()
        {
            return _index < _tokens.Count
                ? _tokens[_index]
                : Read();
        }

        Token Read()
        {
            if (_index < _tokens.Count)
                return _tokens[_index++];

            return new Token(_index > 0 ? _tokens[_index - 1].LineNumber + 1 : 1, 1)
            {
                Type = 0,
                String = "<EOF>",
                Punctuation = '\0'
            };
        }

        FormatException SyntaxError(Token token, string message)
        {
            return new FormatException(_filename.Relative() + "(" + token.LineNumber + "." + token.LinePosition + "): " + message + " (" + token + ")");
        }
    }
}
