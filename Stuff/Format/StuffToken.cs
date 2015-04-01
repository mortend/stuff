namespace Stuff.Format
{
    public struct StuffToken
    {
        public int LineNumber;
        public int LinePosition;
        public StuffTokenType Type;
        public string String;
        public char Punctuation;

        public StuffToken(int line, int pos)
        {
            LineNumber = line;
            LinePosition = pos;
            Type = 0;
            String = null;
            Punctuation = '\0';
        }

        public override string ToString()
        {
            return String ?? Punctuation.ToString();
        }
    }
}
