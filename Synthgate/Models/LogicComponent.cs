using System.Collections.Generic;

namespace Synthgate
{
    // Bāzes klase visiem shēmas komponentiem. Pagaidām no tās manto tikai Gate.
    public abstract class LogicComponent
    {
        private static int _idCounter = 1;

        public int Id { get; private set; }

        // Piemēram "AND", "XOR"
        public string Name { get; protected set; }

        public List<InputPort> Inputs { get; set; }

        // Rezultāts pēc Process()
        public OutputPort Output { get; set; }

        // Pozīcija uz canvas
        public double CanvasX { get; set; }
        public double CanvasY { get; set; }

        protected LogicComponent()
        {
            Id     = _idCounter++;
            Inputs = new List<InputPort>();
            Output = new OutputPort();
        }

        // Aprēķina izeju no ieejām un ieraksta Output.Data
        public abstract void Process();
    }
}
