using System;
using System.Collections.Generic;
using System.IO;

namespace Stuff.Format
{
    public class StuffFile : Dictionary<string, string>
    {
        public static readonly Dictionary<string, bool> Vars = new Dictionary<string, bool>
        {
            { "WINDOWS", PlatformDetection.IsWindows },
            { "WIN32", PlatformDetection.IsWindows },
            { "OSX", PlatformDetection.IsMac },
            { "DARWIN", PlatformDetection.IsMac },
            { "MAC", PlatformDetection.IsMac },
            { "LINUX", !PlatformDetection.IsWindows && !PlatformDetection.IsMac },
            { "UNIX", !PlatformDetection.IsWindows },
            { "X86", IntPtr.Size == 4 },
            { "X64", IntPtr.Size == 8 },
        };

        public static Dictionary<string, string> Load(string filename, bool print = false)
        {
            return Parse(filename, File.ReadAllText(filename), print);
        }

        public static Dictionary<string, string> Parse(string filename, string stuff, bool print = false)
        {
            var result = new StuffFile(filename, stuff);

            if (print)
                result.PrintTokens();

            result.Parse();

            if (print)
                result.PrintResult();

            return result;
        }

        readonly string _filename;
        readonly List<Token> _tokens;
        readonly bool _unexpectedEOF;
        int _index;

        StuffFile(string filename, string stuff)
        {
            _filename = filename;
            _tokens = Lexer.Tokenize(stuff, out _unexpectedEOF);
        }

        void PrintTokens()
        {
            foreach (var token in _tokens)
                Console.WriteLine(_filename + "(" + token.LineNumber + "." + token.LinePosition + ") <" + token.Type + "> " + token);
        }

        void PrintResult()
        {
            foreach (var item in this)
                Console.WriteLine(item.Key.CreateLiteral() + ": " + item.Value.CreateLiteral());
        }

        void Parse()
        {
            var isObject = TryParse('{');

            ParseRoot(true);

            if (isObject)
                Parse('}', "Expected '}' to end object");

            if (!IsEndOfFile)
                throw SyntaxError(Peek(), "Expected string or 'if'");

            if (_unexpectedEOF)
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
                if (cond) this[key] = value;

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

            if (!TryParse(TokenType.String, out token))
                throw SyntaxError(token, "Expected identifier after 'if'");

            var cond = Eval(token);
            while (TryParse(TokenType.BinaryOperator, out token))
            {
                if (!TryParse(TokenType.String, out token))
                    throw SyntaxError(token, "Expected identifier after '&&'");

                cond = Eval(token) && cond;
            }

            Parse('{', "Expected '{' after if expression");
            ParseRoot(parentCond && cond);
            Parse('}', "Expected '}' to end if block");

            if (TryParse(TokenType.Else, out token))
            {
                Parse('{', "Expected '{' after else");
                ParseRoot(parentCond && !cond);
                Parse('}', "Expected '}' to end else block");
            }

            return true;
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

        bool Eval(Token token)
        {
            bool result;
            if (token.String == null || !Vars.TryGetValue(token.String, out result))
                throw SyntaxError(token, token.String.Quote() + " is not a valid constant");

            return result;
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

            return new Token(_tokens[_index - 1].LineNumber + 1, 1)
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
