using System.Collections.Generic;

namespace Synthgate
{
    // Vads no OutputPort uz InputPort. Vērtību vads neglabā, vienmēr ņem no StartPort.
    public class Wire
    {
        private static int _idCounter = 1;

        public int Id { get; private set; }

        // No kurienes nāk signāls
        public OutputPort StartPort { get; private set; }

        // Uz kurieni iet
        public InputPort EndPort { get; private set; }

        public bool Data => StartPort?.Data ?? false;

        // Zaļš = 1, tumšs = 0
        public string Color => Data ? "#00CC44" : "#444444";

        // Lūzuma punkti, lai vadi nekrustotos
        public List<(double X, double Y)> Waypoints { get; set; } = new List<(double, double)>();

        public double StartX { get; set; }
        public double StartY { get; set; }

        public double EndX { get; set; }
        public double EndY { get; set; }

        public Wire(OutputPort start, InputPort end)
        {
            Id        = _idCounter++;
            StartPort = start;
            EndPort   = end;
        }

        // Pārsūta signālu uz galamērķi. Izsauc WireService.
        public void Propagate()
        {
            if (EndPort != null)
                EndPort.Data = Data;
        }
    }
}
