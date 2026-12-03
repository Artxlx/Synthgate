using System;
using System.Collections.Generic;
using System.Linq;

namespace Synthgate
{
    // Koka mezgls: vai nu operators (Gate), vai mainīgais (A, B, C...)
    public class ParseNode
    {
        public string   VarName  { get; set; } = ""; // ja mainīgais
        public bool     IsVar    { get; set; } = false;
        public Gate?    Gate     { get; set; }        // ja operators
        public List<ParseNode> Children { get; set; } = new();
    }

    public static class FormulaParser
    {
        // Atgriež koka sakni vai null, ja formula nav pareiza
        public static ParseNode? ParseTree(string formula)
        {
            try
            {
                var tokens = Tokenize(formula);
                int pos    = 0;
                return ParseExpr(tokens, ref pos);
            }
            catch { return null; }
        }

        // Vecā metode, atstāta saderībai
        public static Gate? Parse(string formula, GateService service)
        {
            var root = ParseTree(formula);
            if (root == null) return null;
            var gate = root.IsVar ? null : root.Gate;
            if (gate != null) service.AddGate(gate);
            return gate;
        }

        // Tokenizācija
        private static List<string> Tokenize(string input)
        {
            var tokens = new List<string>();
            int i = 0;
            while (i < input.Length)
            {
                if (char.IsWhiteSpace(input[i])) { i++; continue; }
                if (input[i] == '(' || input[i] == ')')
                { tokens.Add(input[i].ToString()); i++; continue; }

                int start = i;
                while (i < input.Length && !char.IsWhiteSpace(input[i])
                       && input[i] != '(' && input[i] != ')') i++;
                tokens.Add(input.Substring(start, i - start).ToUpper());
            }
            return tokens;
        }

        // Rekursīvā nolaišanās
        private static ParseNode? ParseExpr(List<string> t, ref int pos)
            => ParseOr(t, ref pos);

        private static ParseNode? ParseOr(List<string> t, ref int pos)
        {
            var left = ParseAnd(t, ref pos);
            while (pos < t.Count && (t[pos] == "OR" || t[pos] == "NOR"))
            {
                string op    = t[pos++];
                var right    = ParseAnd(t, ref pos);
                Gate gate    = op == "OR" ? new OrGate() : new NorGate();
                var node     = new ParseNode { Gate = gate };
                if (left  != null) node.Children.Add(left);
                if (right != null) node.Children.Add(right);
                left = node;
            }
            return left;
        }

        private static ParseNode? ParseAnd(List<string> t, ref int pos)
        {
            var left = ParseXor(t, ref pos);
            while (pos < t.Count && (t[pos] == "AND" || t[pos] == "NAND"))
            {
                string op = t[pos++];
                var right  = ParseXor(t, ref pos);
                Gate gate  = op == "AND" ? new AndGate() : new NandGate();
                var node   = new ParseNode { Gate = gate };
                if (left  != null) node.Children.Add(left);
                if (right != null) node.Children.Add(right);
                left = node;
            }
            return left;
        }

        private static ParseNode? ParseXor(List<string> t, ref int pos)
        {
            var left = ParseNot(t, ref pos);
            while (pos < t.Count && (t[pos] == "XOR" || t[pos] == "XNOR"))
            {
                string op = t[pos++];
                var right  = ParseNot(t, ref pos);
                Gate gate  = op == "XOR" ? new XorGate() : new XnorGate();
                var node   = new ParseNode { Gate = gate };
                if (left  != null) node.Children.Add(left);
                if (right != null) node.Children.Add(right);
                left = node;
            }
            return left;
        }

        private static ParseNode? ParseNot(List<string> t, ref int pos)
        {
            if (pos < t.Count && t[pos] == "NOT")
            {
                pos++;
                var operand = ParsePrimary(t, ref pos);
                var gate    = new NotGate();
                var node    = new ParseNode { Gate = gate };
                if (operand != null) node.Children.Add(operand);
                return node;
            }
            return ParsePrimary(t, ref pos);
        }

        private static ParseNode? ParsePrimary(List<string> t, ref int pos)
        {
            if (pos >= t.Count) return null;
            if (t[pos] == "(")
            {
                pos++;
                var inner = ParseExpr(t, ref pos);
                if (pos < t.Count && t[pos] == ")") pos++;
                return inner;
            }
            // Mainīgais: A, B, C utt.
            string varName = t[pos++];
            return new ParseNode { IsVar = true, VarName = varName };
        }
    }
}
