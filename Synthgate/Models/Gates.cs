using System.Linq;

namespace Synthgate
{
    // Katrs vārts iestata Type un Name un uzraksta savu Calculate().

    public class AndGate : Gate
    {
        public AndGate()
        {
            Type = GateType.And;
            Name = "AND";
        }

        // Visas ieejas ir true
        protected override bool Calculate()
            => Inputs.All(port => port.Data);
    }

    public class OrGate : Gate
    {
        public OrGate()
        {
            Type = GateType.Or;
            Name = "OR";
        }

        // Vismaz viena ieeja ir true
        protected override bool Calculate()
            => Inputs.Any(port => port.Data);
    }

    public class NotGate : Gate
    {
        public NotGate()
        {
            Type = GateType.Not;
            Name = "NOT";
        }

        // Ja ieeju nav, atgriežam false
        protected override bool Calculate()
        {
            if (Inputs.Count == 0) return false;
            return !Inputs[0].Data;
        }
    }

    public class NandGate : Gate
    {
        public NandGate()
        {
            Type = GateType.Nand;
            Name = "NAND";
        }

        protected override bool Calculate()
            => !Inputs.All(port => port.Data);
    }

    public class NorGate : Gate
    {
        public NorGate()
        {
            Type = GateType.Nor;
            Name = "NOR";
        }

        protected override bool Calculate()
            => !Inputs.Any(port => port.Data);
    }

    public class XorGate : Gate
    {
        public XorGate()
        {
            Type = GateType.Xor;
            Name = "XOR";
        }

        // True, ja nepāra skaits ieeju ir true
        protected override bool Calculate()
            => Inputs.Count(port => port.Data) % 2 != 0;
    }

    public class XnorGate : Gate
    {
        public XnorGate()
        {
            Type = GateType.Xnor;
            Name = "XNOR";
        }

        protected override bool Calculate()
            => Inputs.Count(port => port.Data) % 2 == 0;
    }
}
