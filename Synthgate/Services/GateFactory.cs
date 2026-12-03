namespace Synthgate
{
    // Pārvērš tipa nosaukumu par Gate objektu. Jaunu vārtu tipu pietiek pievienot šeit.
    public static class GateFactory
    {
        // null, ja tips nav atpazīts. Reģistrs nav svarīgs.
        public static Gate? Create(string typeName)
        {
            return typeName.ToLower() switch
            {
                "and"  => new AndGate(),
                "or"   => new OrGate(),
                "not"  => new NotGate(),
                "nand" => new NandGate(),
                "nor"  => new NorGate(),
                "xor"  => new XorGate(),
                "xnor" => new XnorGate(),
                _      => null  // nezināms tips: izsaucošais kods pārbauda null
            };
        }

        // Visi derīgie tipi (validācijai)
        public static string[] GetValidTypes()
            => new[] { "and", "or", "not", "nand", "nor", "xor", "xnor" };
    }
}
