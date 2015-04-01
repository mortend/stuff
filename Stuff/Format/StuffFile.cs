using System;
using System.IO;
using System.Collections.Generic;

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

        public static Dictionary<string, string> Load(string filename)
        {
            return Parse(filename, File.ReadAllText(filename));
        }

        public static Dictionary<string, string> Parse(string filename, string stuff)
        {
            var result = new StuffFile(filename, stuff);
            result.Parse();
            return result;
        }

        readonly string _filename;
        readonly List<StuffToken> _tokens;
        int _index;

        StuffFile(string filename, string stuff)
        {
            _filename = filename;
            _tokens = StuffLexer.Tokenize(stuff);
        }

        void Parse()
        {
            ParseRoot(true);

            if (!IsEndOfFile)
                throw SyntaxError(Peek(), "Expected 'if' or string");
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
            for (var retval = false; ; retval = true)
            {
                StuffToken token;
                if (!TryParse(StuffTokenType.String, out token))
                    return retval;

                var key = token.String;
                Parse(':', "Expected ':' after key");

                var value = ParseValue();
                if (cond) this[key] = value;

                // Newline or comma
                if (!TryParse(','))
                    ParseEndOfLine("Expected newline or ',' after key/value");
            }
        }

        bool TryParseIfElse(bool parentCond)
        {
            StuffToken token;
            if (!TryParse(StuffTokenType.If, out token))
                return false;

            Parse(StuffTokenType.String, out token, "Expected constant identifier after 'if'");
            var cond = Eval(token);

            Parse('{', "Expected '{' after if expression");
            ParseRoot(parentCond && cond);
            Parse('}', "Expected '}' to terminate if block");

            if (TryParse(StuffTokenType.Else, out token))
            {
                Parse('{', "Expected '{' after else");
                ParseRoot(parentCond && !cond);
                Parse('}', "Expected '}' to terminate else block");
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
            StuffToken token;
            if (TryParse(StuffTokenType.String, out token))
            {
                result = token.String;
                return true;
            }
            else if (TryParse(StuffTokenType.Null, out token))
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

                Parse(']', "Expected ']' to terminate array");
                result = string.Join(Path.PathSeparator.ToString(), items);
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
            if (token.Type != StuffTokenType.Punctuation || token.Punctuation != p)
                return false;

            _index++;
            return true;
        }

        void Parse(StuffTokenType type, out StuffToken token, string error)
        {
            if (!TryParse(type, out token))
                throw SyntaxError(token, error);
        }

        bool TryParse(StuffTokenType type, out StuffToken token)
        {
            token = Peek();
            if (token.Type != type)
                return false;

            _index++;
            return true;
        }

        bool Eval(StuffToken x)
        {
            bool result;
            if (x.String == null || !Vars.TryGetValue(x.String, out result))
                throw SyntaxError(x, "'" + x.String + "' is not a valid constant");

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

        StuffToken Peek()
        {
            if (_index < _tokens.Count)
                return _tokens[_index];

            return new StuffToken(_tokens[_index - 1].LineNumber + 1, 1)
            {
                Type = 0,
                String = "EOF",
                Punctuation = '\0'
            };
        }

        StuffToken Read()
        {
            if (_index < _tokens.Count)
                return _tokens[_index++];

            return new StuffToken(_tokens[_index - 1].LineNumber + 1, 1)
            {
                Type = 0,
                String = "EOF",
                Punctuation = '\0'
            };
        }

        FormatException SyntaxError(StuffToken token, string message)
        {
            return new FormatException(_filename + "(" + token.LineNumber + "." + token.LinePosition + "): " + message + " (" + token + ")");
        }
    }
}
