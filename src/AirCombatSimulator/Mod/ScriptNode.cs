using System.Globalization;
using System.Text;

namespace AirCombatSimulator.Mod
{
    /// <summary>
    /// One entry of a Paradox script file: <c>key = value</c>, <c>key = { ... }</c>, or a bare
    /// word inside a list such as <c>limit = { air_superiority interception }</c>.
    /// </summary>
    public sealed class ScriptNode
    {
        public ScriptNode(string key, string? value, List<ScriptNode>? children)
        {
            Key = key;
            Value = value;
            Children = children ?? [];
        }

        public string Key { get; }
        public string? Value { get; }
        public List<ScriptNode> Children { get; }

        public IEnumerable<ScriptNode> All(string key) =>
            Children.Where(child => string.Equals(child.Key, key, StringComparison.OrdinalIgnoreCase));

        public ScriptNode? First(string key) => All(key).FirstOrDefault();

        public string? ValueOf(string key) => First(key)?.Value;

        public double? NumberOf(string key) =>
            double.TryParse(ValueOf(key), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;

        /// <summary>Parses a whole file. Unbalanced braces end the block they are in, as the game does.</summary>
        public static ScriptNode Parse(string text)
        {
            var tokens = Tokenize(text);
            int position = 0;
            return new ScriptNode("", null, ParseBlock(tokens, ref position));
        }

        private static List<ScriptNode> ParseBlock(List<string> tokens, ref int position)
        {
            var nodes = new List<ScriptNode>();
            while (position < tokens.Count)
            {
                var token = tokens[position++];
                if (token == "}") break;
                if (token == "{")
                {
                    nodes.Add(new ScriptNode("", null, ParseBlock(tokens, ref position)));
                    continue;
                }
                if (position < tokens.Count && IsOperator(tokens[position]))
                {
                    position++;
                    if (position < tokens.Count && tokens[position] == "{")
                    {
                        position++;
                        nodes.Add(new ScriptNode(token, null, ParseBlock(tokens, ref position)));
                    }
                    else if (position < tokens.Count)
                    {
                        nodes.Add(new ScriptNode(token, tokens[position++], null));
                    }
                    continue;
                }
                nodes.Add(new ScriptNode(token, null, null));
            }
            return nodes;
        }

        private static bool IsOperator(string token) => token is "=" or "<" or ">" or "<=" or ">=" or "!=";

        private static List<string> Tokenize(string text)
        {
            var tokens = new List<string>();
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (char.IsWhiteSpace(c) || c == '\uFEFF') { i++; continue; }
                if (c == '#')
                {
                    while (i < text.Length && text[i] != '\n') i++;
                    continue;
                }
                if (c is '{' or '}') { tokens.Add(c.ToString()); i++; continue; }
                if (c is '=' or '<' or '>' or '!')
                {
                    bool withEquals = i + 1 < text.Length && text[i + 1] == '=' && c != '=';
                    tokens.Add(withEquals ? text.Substring(i, 2) : c.ToString());
                    i += withEquals ? 2 : 1;
                    continue;
                }
                if (c == '"')
                {
                    var quoted = new StringBuilder();
                    i++;
                    while (i < text.Length && text[i] != '"')
                    {
                        if (text[i] == '\\' && i + 1 < text.Length) i++;
                        quoted.Append(text[i++]);
                    }
                    i++;
                    tokens.Add(quoted.ToString());
                    continue;
                }
                int start = i;
                while (i < text.Length && !char.IsWhiteSpace(text[i]) && text[i] is not ('{' or '}' or '=' or '<' or '>' or '!' or '#' or '"'))
                {
                    i++;
                }
                tokens.Add(text[start..i]);
            }
            return tokens;
        }
    }
}
