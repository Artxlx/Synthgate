using System.Collections.Generic;
using System.Linq;

namespace Synthgate
{
    // Vārtu saraksta pārvaldība. Šeit nav UI koda, to dara CanvasController un MainWindow.
    public class GateService
    {
        private readonly List<Gate> _gates = new List<Gate>();

        public void AddGate(Gate gate)
        {
            _gates.Add(gate);
        }

        // Dzēš vārtus pēc ID. Atgriež true ja veiksmīgi.
        public bool RemoveGate(int id)
        {
            var gate = FindById(id);
            if (gate == null) return false;
            _gates.Remove(gate);
            return true;
        }

        public Gate? FindById(int id)
            => _gates.FirstOrDefault(gate => gate.Id == id);

        // Tikai lasīšanai
        public IReadOnlyList<Gate> GetAll()
            => _gates.AsReadOnly();

        // Izmanto, kad tīra canvas
        public void Clear()
            => _gates.Clear();

        // Atgriež false ja vārti nav atrasti vai NOT jau ir 1 ieeja.
        public bool AddPort(int gateId, bool portValue)
        {
            Gate? gate = FindById(gateId);
            if (gate == null) return false;

            // NOT vārtiem fizikāli ir tikai 1 ieeja
            if (gate.Type == GateType.Not && gate.Inputs.Count >= 1)
                return false;

            gate.Inputs.Add(new InputPort { Data = portValue });
            gate.Process();
            return true;
        }

        // Dzēš ieejas portu pēc kārtas numura (no 1, nevis 0).
        public bool DeletePort(int gateId, int portIndex)
        {
            Gate? gate = FindById(gateId);
            if (gate == null) return false;
            if (portIndex < 1 || portIndex > gate.Inputs.Count) return false;

            gate.Inputs.RemoveAt(portIndex - 1);
            gate.Process();
            return true;
        }

        // Maina porta vērtību un pārrēķina izeju.
        public bool ChangePortData(int gateId, int portIndex, bool newValue)
        {
            Gate? gate = FindById(gateId);
            if (gate == null) return false;
            if (portIndex < 1 || portIndex > gate.Inputs.Count) return false;

            gate.Inputs[portIndex - 1].Data = newValue;
            gate.Process();
            return true;
        }
    }
}
