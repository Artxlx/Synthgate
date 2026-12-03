using System.Collections.Generic;
using System.Linq;

namespace Synthgate
{
    // Vadu pārvaldība: izveide, signāla pārsūtīšana, dzēšana. Bez UI.
    public class WireService
    {
        private readonly List<Wire> _wires = new List<Wire>();

        // Atgriež Wire, lai CanvasController var to uzzīmēt
        public Wire Connect(OutputPort start, InputPort end)
        {
            var wire = new Wire(start, end);
            _wires.Add(wire);
            wire.Propagate(); // uzreiz pārsūta sākotnējo signālu
            return wire;
        }

        // Pirms dzēšanas galamērķa portu atiestata uz false
        public bool Disconnect(int wireId)
        {
            var wire = _wires.FirstOrDefault(w => w.Id == wireId);
            if (wire == null) return false;

            if (wire.EndPort != null)
                wire.EndPort.Data = false;

            _wires.Remove(wire);
            return true;
        }

        // Izsauc pēc katras izmaiņas shēmā
        public void PropagateAll()
        {
            foreach (var wire in _wires)
                wire.Propagate();
        }

        public IReadOnlyList<Wire> GetAll()
            => _wires.AsReadOnly();

        public void Clear()
        {
            // Atiestata visus galamērķa portus pirms tīrīšanas
            foreach (var wire in _wires)
                if (wire.EndPort != null)
                    wire.EndPort.Data = false;

            _wires.Clear();
        }

        public Wire? FindById(int wireId)
            => _wires.FirstOrDefault(w => w.Id == wireId);

        // Vajag, kad dzēš vārtus
        public IEnumerable<Wire> FindByStartPort(OutputPort port)
            => _wires.Where(w => w.StartPort == port);

        // Vienam InputPort var būt tikai viens vads
        public Wire? FindByEndPort(InputPort port)
            => _wires.FirstOrDefault(w => w.EndPort == port);
    }
}
